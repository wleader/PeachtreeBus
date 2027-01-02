using System;
using System.Data.Common;
using Npgsql;
using PeachtreeBus.DatabaseTesting.TestDatabase;

namespace PeachtreeBus.DatabaseTesting.PostgreSql;

public static class PostgreSqlConnectionExtensions
{
    private static NpgsqlConnection AsNpgsqlConnection(this DbConnection connection) =>
        connection as NpgsqlConnection 
        ?? throw new ArgumentException("Connection must be an NpgsqlConnection", nameof(connection));
    
    public static void ExecuteNonQuery(this DbConnection connection, string batch) => 
        new NpgsqlCommand(batch, connection.OpenIfNeeded().AsNpgsqlConnection()).ExecuteNonQuery();

    public static T? ExecuteScalar<T>(this DbConnection connection, string batch) =>
        (T?)new NpgsqlCommand(batch, connection.OpenIfNeeded().AsNpgsqlConnection()).ExecuteScalar();
}