using Microsoft.EntityFrameworkCore;
using PeachtreeBus.DatabaseSharing;
using PeachtreeBus.DatabaseTesting.EfCore;

namespace PeachtreeBus.MsSql.EfCore.Tests;

public class MsSqlTestableContext(
    ISharedDatabase sharedDatabase) 
    : MsSqlSharedDatabaseDbContext(sharedDatabase)
    , ITestableDbContext
{ 
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditLog>(auditLog =>
        {
            auditLog.ToTable("AuditLog", "ExampleApp");
            auditLog.HasKey(a => a.Id);
        });
    }
}
