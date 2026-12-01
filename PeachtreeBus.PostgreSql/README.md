# PeachtreeBus.PostgreSql

## About
PeachtreeBus is library for creating applications that utilize a message bus architecture.
PeachtreeBus.PostgreSql contains the code for integrating PeachtreeBus with PostgreSQL.

## Getting Started
If you are using PeachtreeBus.MicrosoftDependencyInjection all you have to do is use the IRegisterBusDataAccess
implementation UsePostgres when calling the .AddPeachtreeBus extension method. The gist is:
```csharp
var builder = Host.CreateApplicationBuilder();
builder.Services.AddPeachtreeBus(busConfiguration, UsePostgres());
buidler.builder.HostPeachtreeBus();
using var host = builder.Build();
await host.RunAsync();
```

## Project Website
https://github.com/wleader/PeachtreeBus

See the example code in our repo at:
https://github.com/wleader/PeachtreeBus/tree/master/Examples