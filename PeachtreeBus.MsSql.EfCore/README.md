# PeachtreeBus.MsSql.EfCore

## About
PeachtreeBus is library for creating applications that utilize a message bus architecture.
PeachtreeBus.MsSql.EfCore contains the code for integrating PeachtreeBus with Microsoft SQL Server and 
Entity Framework Core

## Getting Started
The short version is that you make sure that your Entity Framework Core DbContext inherits from MsSqlSharedDatabaseDbContext. The gist is:

```csharp
public class MyContext(IMsSqlSharedDatabase sharedDatabase) : MsSqlSharedDatabaseDbContext(sharedDatabase)
{
    // Your DbContext code here
}
```
When this context is created from Dependency Injection, it will use the message-scoped database connection and transaction that PeachtreeBus uses.

## Project Website
https://github.com/wleader/PeachtreeBus

See the example code in our repo at:
https://github.com/wleader/PeachtreeBus/tree/master/Examples