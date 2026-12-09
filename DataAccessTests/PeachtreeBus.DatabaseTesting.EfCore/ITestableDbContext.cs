using Microsoft.EntityFrameworkCore;

namespace PeachtreeBus.DatabaseTesting.EfCore;

public interface ITestableDbContext
{
    DbSet<AuditLog> AuditLogs { get; }
}