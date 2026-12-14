using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Extensions.Logging;
using PeachtreeBus.DatabaseSharing;
using PeachtreeBus.Errors;
using PeachtreeBus.Queues;
using PeachtreeBus.Sagas;
using PeachtreeBus.Subscriptions;
using PeachtreeBus.Telemetry;

namespace PeachtreeBus.Data;

public class PostgreSqlBusDataAccess(
    ILogger<PostgreSqlBusDataAccess> log,
    IDapperMethods dapper,
    IBusConfiguration configuration,
    ISharedDatabase database,
    ICircuitBreakerProvider breakerProvider)
    : IBusDataAccess
{
    private ICircuitBreaker Breaker => field ??= breakerProvider.GetBreaker(breakerProvider.BusDataConnectionKey);
    
    public void BeginTransaction()
    {
        using var _ = StartActivity();
        database.BeginTransaction();
    }

    public void CommitTransaction()
    {
        using var _ = StartActivity();
        database.CommitTransaction();
    }

    public void RollbackTransaction()
    {
        using var _ = StartActivity();
        database.RollbackTransaction();
    }

    public void CreateSavepoint(string name)
    {
        using var _ = StartActivity();
        database.CreateSavepoint(name);
    }

    public void RollbackToSavepoint(string name)
    {
        using var _ = StartActivity();
        database.RollbackToSavepoint(name);
    }

    public void Reconnect()
    {
        using var _ = StartActivity();
        Breaker.Guard(database.Reconnect);
    }

    public async Task<QueueData?> GetPendingQueued(QueueName queueName)
    {
        // FOR UPDATE SKIP LOCKED - skips rows locked by other connections.
        // NotBefore so we don't get messages that are scheduled for the future.
        // Order by priority to get the highest priority messages first.
        const string getOnePendingMessageStatement =
            """
            SELECT id, message_id, priority, not_before, enqueued, completed, failed, retries, headers, body
            FROM {0}.{1}_pending
            WHERE not_before < NOW()
            ORDER BY priority DESC
            LIMIT 1
            FOR UPDATE SKIP LOCKED;
            """;
        using var _ = StartActivity();
        var query = string.Format(getOnePendingMessageStatement, configuration.Schema, queueName);
        return await LogIfError(dapper.QueryFirstOrDefault<QueueData>(query));
    }

    public async Task<long> EstimateQueuePending(QueueName queueName)
    {
        // Gets the max and min IDs and does a diff on them.
        // It doesn't check that all the rows between those values
        // have a not-before less than now.
        // If there are rows in between the max and the min where the 
        // not-before is in the future, this will over-estimate.
        // It is ok to over-estimate.
        const string estimateQueuedStatement =
            """
            SELECT MAX(id)-MIN(id)+1 as count
            FROM {0}.{1}_Pending
            WHERE not_before < NOW()
            """;

        using var _ = StartActivity();

        var query = string.Format(estimateQueuedStatement, configuration.Schema, queueName);

        return await LogIfError(dapper.ExecuteScalar<long>(query));
    }

    public async Task<Identity> AddMessage(QueueData message, QueueName queueName)
    {
        const string enqueueMessageStatement =
            """
            INSERT INTO {0}.{1}_Pending
            (message_id, priority, not_before, enqueued, completed, failed, retries, headers, body)
            VALUES
            (@MessageId, @Priority, @NotBefore, NOW(), NULL, NULL, 0, @Headers, @Body)
            RETURNING id;
            """;

        ArgumentNullException.ThrowIfNull(message);

        using var _ = StartActivity();

        string statement = string.Format(enqueueMessageStatement, configuration.Schema, queueName);

        var p = new DynamicParameters();
        p.Add("@MessageId", message.MessageId);
        p.Add("@Priority", message.Priority);
        p.Add("@NotBefore", message.NotBefore);
        p.Add("@Headers", message.Headers);
        p.Add("@Body", message.Body);

        return await LogIfError(dapper.QueryFirst<Identity>(statement, p));
    }

    public async Task CompleteMessage(QueueData message, QueueName queueName)
    {
        const string completeMessageStatement =
            """
            WITH deleted_rows AS (
                DELETE FROM {0}.{1}_pending
                WHERE id = @Id
                RETURNING id, message_id, priority, not_before, enqueued, retries, headers, body
            )
            INSERT INTO {0}.{1}_completed 
            (id, message_id, priority, not_before, enqueued, completed, failed, retries, headers, body)
            SELECT id, message_id, priority, not_before, enqueued, NOW(), NULL,  retries, headers, body
            FROM deleted_rows;
            """;

        ArgumentNullException.ThrowIfNull(message);

        using var _ = StartActivity();

        string statement = string.Format(completeMessageStatement, configuration.Schema, queueName);

        var p = new DynamicParameters();
        p.Add("@Id", message.Id);

        await LogIfError(dapper.Execute(statement, p));
    }

    public async Task FailMessage(QueueData message, QueueName queueName)
    {
        const string completeMessageStatement =
            """
            WITH deleted_rows AS (
                DELETE FROM {0}.{1}_pending
                WHERE id = @Id
                RETURNING id, message_id, priority, not_before, enqueued, retries, headers, body
            )
            INSERT INTO {0}.{1}_failed 
            (id, message_id, priority, not_before, enqueued, completed, failed, retries, headers, body)
            SELECT id, message_id, priority, not_before, enqueued, NULL, NOW(),  retries, @Headers, body
            FROM deleted_rows;
            """;

        ArgumentNullException.ThrowIfNull(message);

        using var _ = StartActivity();

        string statement = string.Format(completeMessageStatement, configuration.Schema, queueName);

        var p = new DynamicParameters();
        p.Add("@Id", message.Id);
        p.Add("@Headers", message.Headers);

        await LogIfError(dapper.Execute(statement, p));
    }

    public async Task UpdateMessage(QueueData message, QueueName queueName)
    {
        const string updateMessageStatement =
            """
            UPDATE {0}.{1}_pending SET
            not_before = @NotBefore,
            retries = @Retries,
            headers = @Headers
            WHERE id = @Id
            """;

        using var _ = StartActivity();

        ArgumentNullException.ThrowIfNull(message);

        var statement = string.Format(updateMessageStatement, configuration.Schema, queueName);

        var p = new DynamicParameters();
        p.Add("@Id", message.Id);
        p.Add("@NotBefore", message.NotBefore);
        p.Add("@Retries", message.Retries);
        p.Add("@Headers", message.Headers);

        await LogIfError(dapper.Execute(statement, p));
    }

    public async Task<Identity> InsertSagaData(SagaData data, SagaName sagaName)
    {
        const string insertSagaStatement =
            """
            INSERT INTO {0}.{1}_sagadata
            (saga_id, key, data, meta_data)
            VALUES
            (@SagaId, @Key, @Data, @MetaData)
            RETURNING id;
            """;
        using var _ = StartActivity();
        ArgumentNullException.ThrowIfNull(data);
        string statement = string.Format(insertSagaStatement, configuration.Schema, sagaName);
        var p = new DynamicParameters();
        p.Add("@SagaId", data.SagaId);
        p.Add("@Key", data.Key);
        p.Add("@Data", data.Data);
        p.Add("@MetaData", data.MetaData);
        return await LogIfError(dapper.QueryFirst<Identity>(statement, p));
    }

    public async Task UpdateSagaData(SagaData data, SagaName sagaName)
    {
        const string updateSagaStatement =
            """
            UPDATE {0}.{1}_sagadata SET
            data = @Data,
            meta_data = @MetaData
            WHERE id = @Id
            """;

        using var _ = StartActivity();

        ArgumentNullException.ThrowIfNull(data);

        var statement = string.Format(updateSagaStatement, configuration.Schema, sagaName);

        var p = new DynamicParameters();
        p.Add("@Id", data.Id);
        p.Add("@Data", data.Data);
        p.Add("@MetaData", data.MetaData);

        await LogIfError(dapper.Execute(statement, p));
    }

    public async Task<SagaData?> GetSagaData(SagaName sagaName, SagaKey key)
    {
        // The result is a union of two table expressions.
        // The first expression 
        //      If locked selects no row.
        //      If not locked gets the row and locks it.
        // The second expression gets no matter what.
        // Next we select a union of these two expressions.
        // We either get the freshly locked row from the first expression,
        // or the already locked row from the second expression.
        // the resulting row's blocked column tells the application
        // if the row already exists and is locked.
        
        const string getSagaDataStatement =
            """
            WITH not_blocked as
            (
                SELECT id, saga_id, key, data, meta_data, FALSE as blocked 
                FROM {0}.{1}_sagadata
                WHERE key = @Key
                FOR UPDATE SKIP LOCKED
            ), fallback_blocked as
            (
                SELECT id, saga_id, key, data, meta_data, TRUE as blocked 
                FROM {0}.{1}_sagadata
                WHERE key = @Key
            )
            SELECT id, saga_id, key, data, meta_data, blocked FROM not_blocked
            UNION ALL
            SELECT id, saga_id, key, data, meta_data, blocked FROM fallback_blocked
            WHERE NOT EXISTS (SELECT * FROM not_blocked)
            """;

        using var _ = StartActivity();

        var query = string.Format(getSagaDataStatement, configuration.Schema, sagaName);

        var p = new DynamicParameters();
        p.Add("@Key", key);

        return await LogIfError(dapper.QueryFirstOrDefault<SagaData>(query, p));
    }

    public async Task DeleteSagaData(SagaName sagaName, SagaKey key)
    {
        const string deleteSagaStatement =
            """
            DELETE FROM {0}.{1}_sagadata
            WHERE key = @Key
            """;

        using var _ = StartActivity();

        string statement = string.Format(deleteSagaStatement, configuration.Schema, sagaName);
        var p = new DynamicParameters();
        p.Add("@Key", key);

        await LogIfError(dapper.Execute(statement, p));
    }

    public async Task<long> ExpireSubscriptions(int maxCount)
    {
        const string expireSubscriptionsStatement =
            """
            WITH deleted_rows AS (
                DELETE FROM  {0}.subscriptions
                WHERE id IN (
                    SELECT id FROM {0}.subscriptions
                    WHERE valid_until < NOW()
                    LIMIT @MaxCount
                    FOR UPDATE SKIP LOCKED
                )
                RETURNING id
            )
            SELECT COUNT(*) FROM deleted_rows;
            """;

        using var _ = StartActivity();

        string statement = string.Format(expireSubscriptionsStatement, configuration.Schema);

        var p = new DynamicParameters();
        p.Add("@MaxCount", maxCount);

        return await LogIfError(dapper.QueryFirst<long>(statement, p));
    }

    public async Task Subscribe(SubscriberId subscriberId, Topic topic, UtcDateTime until)
    {
        const string subscribeStatement =
            """
            INSERT INTO {0}.subscriptions (subscriber_id, topic, valid_until)
            VALUES (@SubscriberId, @Topic, @ValidUntil)
            ON CONFLICT (subscriber_id, topic)
            DO UPDATE SET valid_until = @ValidUntil;
            """;

        using var _ = StartActivity();

        string statement = string.Format(subscribeStatement, configuration.Schema);

        var p = new DynamicParameters();
        p.Add("@SubscriberId", subscriberId);
        p.Add("@Topic", topic);
        p.Add("@ValidUntil", until);

        await LogIfError(dapper.Execute(statement, p));
    }

    /// <summary>
    /// Removes a subscription.
    /// </summary>
    /// <param name="subscriberId">Which subscriber is unsubscribing.</param>
    /// <param name="topic">What topic the subscriber no longer wants messages for.</param>
    /// <returns></returns>
    public async Task Unsubscribe(SubscriberId subscriberId, Topic topic)
    {
        const string unsubscribeStatement =
            """
            DELETE FROM {0}.Subscriptions
            WHERE subscriber_id = @SubscriberId
            AND topic = @Topic
            """;

        using var _ = StartActivity();

        string statement = string.Format(unsubscribeStatement, configuration.Schema);

        var p = new DynamicParameters();
        p.Add("@SubscriberId", subscriberId);
        p.Add("@Topic", topic);

        await LogIfError(dapper.Execute(statement, p));
    }

    public async Task<SubscribedData?> GetPendingSubscribed(IEnumerable<SubscriberId> subscribers)
    {
        // FOR UPDATE SKIP LOCKED
        // makes this row unavailable to other connections and transactions.
        // skip any rows that are locked by other connections and transactions.
        // not_before so we don't get messages that are scheduled for the future.
        const string statement =
            """
            SELECT id, subscriber_id, topic, valid_until, message_id, priority, not_before, enqueued, 
                   completed, failed, retries, headers, body
                FROM {0}.Subscribed_Pending
                WHERE not_before < NOW()
                AND subscriber_id = ANY(@Subscribers)
                ORDER BY priority DESC
                LIMIT 1
                FOR UPDATE SKIP LOCKED;
            """;

        using var _ = StartActivity();

        var query = string.Format(statement, configuration.Schema);

        var p = new DynamicParameters();
        p.Add("@Subscribers", subscribers.Select(x => x.RequireValid().Value).ToList());

        return await LogIfError(dapper.QueryFirstOrDefault<SubscribedData>(query, p));
    }

    public async Task<long> EstimateSubscribedPending(IEnumerable<SubscriberId> subscribers)
    {
        const string estimateQueuedStatement =
            """
            SELECT COUNT(*)
            FROM {0}.subscribed_pending
            WHERE subscriber_id = ANY(@Subscribers)
            AND not_before < NOW()
            """;

        using var _ = StartActivity();

        var query = string.Format(estimateQueuedStatement, configuration.Schema);

        var p = new DynamicParameters();
        p.Add("@Subscribers", subscribers.Select(x => x.RequireValid().Value).ToList());

        return await LogIfError(dapper.ExecuteScalar<long>(query, p));
    }

    public async Task<long> Publish(SubscribedData message, Topic topic)
    {
        const string publishStatement =
            """
            WITH inserted_rows AS (
                INSERT INTO {0}.subscribed_pending
                ( subscriber_id, topic, valid_until, message_id, priority, not_before, enqueued, completed,
                  failed, retries, headers, body)
                SELECT subscriber_id, @Topic, @ValidUntil, gen_random_uuid(), @Priority, @NotBefore, NOW(), NULL, NULL, 0, @Headers, @Body
                FROM {0}.subscriptions
                WHERE topic = @Topic
                AND valid_until > NOW()
                RETURNING id
            )
            SELECT COUNT(*) FROM inserted_rows;
            """;

        using var _ = StartActivity();

        ArgumentNullException.ThrowIfNull(message);

        string statement = string.Format(publishStatement, configuration.Schema);

        var p = new DynamicParameters();
        p.Add("@Priority", message.Priority);
        p.Add("@ValidUntil", message.ValidUntil);
        p.Add("@NotBefore", message.NotBefore);
        p.Add("@Headers", message.Headers);
        p.Add("@Body", message.Body);
        p.Add("@Topic", topic);

        return await LogIfError(dapper.QueryFirst<long>(statement, p));
    }

    public async Task CompleteMessage(SubscribedData message)
    {
        const string completeMessageStatement =
            """
            WITH deleted_rows AS (
                DELETE FROM {0}.subscribed_pending
                WHERE id = @Id
                RETURNING id, subscriber_id, topic, valid_until, message_id, priority, not_before, enqueued, retries, headers, body
            )
            INSERT INTO {0}.subscribed_completed 
            (id, subscriber_id, topic, valid_until, message_id, priority, not_before, enqueued, completed, failed, retries, headers, body)
            SELECT id, subscriber_id, topic, valid_until, message_id, priority, not_before, enqueued, NOW(), NULL,  retries, headers, body
            FROM deleted_rows;
            """;

        ArgumentNullException.ThrowIfNull(message);

        using var _ = StartActivity();

        string statement = string.Format(completeMessageStatement, configuration.Schema);

        var p = new DynamicParameters();
        p.Add("@Id", message.Id);

        await LogIfError(dapper.Execute(statement, p));
    }

    public async Task FailMessage(SubscribedData message)
    {
        const string completeMessageStatement =
            """
            WITH deleted_rows AS (
                DELETE FROM {0}.subscribed_pending
                WHERE id = @Id
                RETURNING id, subscriber_id, topic, valid_until, message_id, priority, not_before, enqueued, retries, headers, body
            )
            INSERT INTO {0}.subscribed_failed 
            (id, subscriber_id, topic, valid_until, message_id, priority, not_before, enqueued, completed, failed, retries, headers, body)
            SELECT id, subscriber_id, topic, valid_until, message_id, priority, not_before, enqueued, NULL, NOW(), retries, headers, body
            FROM deleted_rows;
            """;

        ArgumentNullException.ThrowIfNull(message);

        using var _ = StartActivity();

        string statement = string.Format(completeMessageStatement, configuration.Schema);

        var p = new DynamicParameters();
        p.Add("@Id", message.Id);

        await LogIfError(dapper.Execute(statement, p));
    }

    public async Task UpdateMessage(SubscribedData message)
    {
        const string updateMessageStatement =
            """
            UPDATE {0}.Subscribed_Pending
            SET not_before = @NotBefore,
                retries = @Retries,
                headers = @Headers
            WHERE id = @Id
            """;

        using var _ = StartActivity();

        ArgumentNullException.ThrowIfNull(message);

        var statement = string.Format(updateMessageStatement, configuration.Schema);

        var p = new DynamicParameters();
        p.Add("@Id", message.Id);
        p.Add("@NotBefore", message.NotBefore);
        p.Add("@Retries", message.Retries);
        p.Add("@Headers", message.Headers);

        await LogIfError(dapper.Execute(statement, p));
    }

    public async Task<long> ExpireSubscriptionMessages(int maxCount)
    {
        // move to failed based on ValidUntil.

        const string expireStatement =
            """
            WITH deleted_rows AS (
                DELETE FROM {0}.subscribed_pending
                WHERE id in (
                    SELECT id FROM {0}.subscribed_pending
                    WHERE valid_until < NOW()
                    LIMIT @MaxCount
                )
                RETURNING id, subscriber_id, topic, valid_until, message_id, priority, not_before, enqueued, retries, headers, body
            ),
            inserted_rows AS
            (
                INSERT INTO {0}.subscribed_failed
                (id, subscriber_id, topic, valid_until, message_id, priority, not_before, enqueued, completed, failed, retries, headers, body)
                SELECT id, subscriber_id, topic, valid_until, message_id, priority, not_before, enqueued, NULL, NOW(), retries, headers, body
                FROM deleted_rows
                RETURNING 1
            )
            SELECT COUNT(*) FROM inserted_rows;
            """;

        using var _ = StartActivity();

        var statement = string.Format(expireStatement, configuration.Schema);

        var p = new DynamicParameters();
        p.Add("@MaxCount", maxCount);

        return await LogIfError(dapper.QueryFirst<long>(statement, p));
    }

    public async Task<long> CleanQueueFailed(QueueName queueName, UtcDateTime olderThan, int maxCount)
    {
        const string statementTemplate =
            """
            WITH expired_rows AS (
                SELECT id FROM {0}.{1}_failed
                WHERE failed < @OlderThan
                LIMIT @MaxCount
                FOR UPDATE SKIP LOCKED
            )
            , deleted_rows AS (
                DELETE FROM {0}.{1}_failed d
                USING expired_rows e
                WHERE d.id = e.id
                RETURNING d.id
            )
            SELECT COUNT(*) FROM deleted_rows;
            """;

        using var _ = StartActivity();

        string statement = string.Format(statementTemplate, configuration.Schema, queueName);

        var p = new DynamicParameters();
        p.Add("@MaxCount", maxCount);
        p.Add("@OlderThan", olderThan);

        return await LogIfError(dapper.QueryFirst<long>(statement, p));
    }

    public async Task<long> CleanQueueCompleted(QueueName queueName, UtcDateTime olderThan, int maxCount)
    {
        const string statementTemplate =
            """
            WITH expired_rows AS (
                SELECT id FROM {0}.{1}_completed
                WHERE completed < @OlderThan
                LIMIT @MaxCount
                FOR UPDATE SKIP LOCKED
            )
            , deleted_rows AS (
                DELETE FROM {0}.{1}_completed d
                USING  expired_rows e
                WHERE d.id = e.id
                RETURNING d.id
            )
            SELECT COUNT(*) FROM deleted_rows;
            """;

        using var _ = StartActivity();

        string statement = string.Format(statementTemplate, configuration.Schema, queueName);

        var p = new DynamicParameters();
        p.Add("@MaxCount", maxCount);
        p.Add("@OlderThan", olderThan);

        return await LogIfError(dapper.QueryFirst<long>(statement, p));
    }

    public async Task<long> CleanSubscribedCompleted(UtcDateTime olderThan, int maxCount)
    {
        const string statementTemplate =
            """
            WITH expired_rows AS (
                SELECT id FROM {0}.subscribed_completed
                WHERE completed < @OlderThan
                LIMIT @MaxCount
                FOR UPDATE SKIP LOCKED
            )
            , deleted_rows AS (
                DELETE FROM {0}.subscribed_completed d
                USING expired_rows e
                WHERE d.id = e.id
                RETURNING d.id
            )
            SELECT COUNT(*) FROM deleted_rows;
            """;

        using var _ = StartActivity();

        string statement = string.Format(statementTemplate, configuration.Schema);

        var p = new DynamicParameters();
        p.Add("@MaxCount", maxCount);
        p.Add("@OlderThan", olderThan);

        return await LogIfError(dapper.QueryFirst<long>(statement, p));
    }

    public async Task<long> CleanSubscribedFailed(UtcDateTime olderThan, int maxCount)
    {
        const string statementTemplate =
            """
            WITH expired_rows as (
                SELECT id FROM {0}.subscribed_failed
                WHERE failed < @OlderThan
                LIMIT @MaxCount
                FOR UPDATE SKIP LOCKED
            )
            , deleted_rows AS (
                DELETE FROM {0}.subscribed_failed d
                USING expired_rows e
                WHERE d.id = e.id
                RETURNING d.id
            )
            SELECT COUNT(*) FROM deleted_rows;
            """;

        using var _ = StartActivity();

        string statement = string.Format(statementTemplate, configuration.Schema);

        var p = new DynamicParameters();
        p.Add("@MaxCount", maxCount);
        p.Add("@OlderThan", olderThan);

        return await LogIfError(dapper.QueryFirst<long>(statement, p));
    }

    private async Task<T> LogIfError<T>(Task<T> task,
        [CallerMemberName] string caller = "Unnamed")
    {
        try
        {
            return await task;
        }
        catch (Exception ex)
        {
            log.DataAccessError(caller, ex);
            throw;
        }
    }

    private static Activity? StartActivity(
        [CallerMemberName] string caller = "Unnamed")
    {
        return ActivitySources.DataAccess.StartActivity(
            "peachtreebus.dataaccess " + caller)
            ?.AddTag("DatabaseType", "PostgreSql");
    }
}