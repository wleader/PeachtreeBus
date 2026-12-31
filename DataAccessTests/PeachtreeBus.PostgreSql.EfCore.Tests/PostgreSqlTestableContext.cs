using Microsoft.EntityFrameworkCore;
using PeachtreeBus.DatabaseSharing;
using PeachtreeBus.DatabaseTesting.EfCore;

namespace PeachtreeBus.PostgreSql.EfCore.Tests;

public class PostgreSqlTestableContext(
    ISharedDatabase sharedDatabase) 
    : PostgreSqlSharedDatabaseDbContext(sharedDatabase)
    , ITestableDbContext
{
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditLog>(auditLog =>
        {
            auditLog.ToTable("audit_log", "example_app");
            auditLog.HasKey(a => a.Id);
            
            // In a real project it is probably easier to use EFCore.NamingConventions
            // to make EF Automatically generate PostgreSQL style names from C# style names.
            // https://www.npgsql.org/efcore/modeling/tables.html
            // Since this is just small test code, that dependency can be avoided by
            // manually specifying column names.
            auditLog.Property(a => a.Id).HasColumnName("id");
            auditLog.Property(a => a.Occurred).HasColumnName("occurred");
            auditLog.Property(a => a.Message).HasColumnName("message");
        });
    }
}
