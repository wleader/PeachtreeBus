# PeachtreeBus.MsSql.EfCore

## About
PeachtreeBus is library for creating applications that utilize a message bus architecture.
PeachtreeBus.PostgreSql.EfCore contains the code for integrating PeachtreeBus with PostgreSQL and
Entity Framework Core

## Getting Started
The short version is that you make sure that your Entity Framework Core DbContext inherits from PostgreSqlSharedDatabaseDbContext. The gist is:

```csharp
public class MyContext(INpgSqlSharedDatabase sharedDatabase) : PostgreSqlSharedDatabaseDbContext(sharedDatabase)
{
    // Your DbContext code here
}
```
When this context is created from Dependency Injection, it will use the message-scoped database connection and transaction that PeachtreeBus uses.

## Project Website
https://github.com/wleader/PeachtreeBus

See the example code in our repo at:
https://github.com/wleader/PeachtreeBus/tree/master/Examples