using System;
using System.Data.Common;
using Microsoft.Data.SqlClient;
using PeachtreeBus.DatabaseTesting.TestDatabase;

namespace PeachtreeBus.DatabaseTesting.MsSql;

public static class MsSqlConnectionExtensions
{
    private static SqlConnection AsSqlConnection(this DbConnection connection) =>
        connection as SqlConnection 
        ?? throw new ArgumentException("Connection must be an SqlConnection", nameof(connection));
    
    public static void ExecuteNonQuery(this DbConnection connection, string batch) => 
        new SqlCommand(batch, connection.OpenIfNeeded().AsSqlConnection()).ExecuteNonQuery();
    
    public static T? ExecuteScalar<T>(this DbConnection connection, string batch) =>
        (T?)new SqlCommand(batch, connection.OpenIfNeeded().AsSqlConnection()).ExecuteScalar();
}