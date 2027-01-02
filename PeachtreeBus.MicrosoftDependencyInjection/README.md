# PeachtreeBus.MicrosoftDependencyInjection

## About
PeachtreeBus is library for creating applications that utilize a message bus architecture.
PeachtreeBus.MicrosoftDependencyInjection contains code that makes it easy to integrate with projects
that use MicrosoftDependencyInjection.

## Getting Started
The short version is to call the .AddPeachtreeBus extension method on your host builder's IServiceCollection to register
all there required classes with the container. You will need to provide a Bus Configuration and an IRegisterBusDataAccess. If you want your application to receive and process messages, then you can add a hosted service. The gist is:
```csharp
var builder = Host.CreateApplicationBuilder();
builder.Services.AddPeachtreeBus(busConfiguration, useDatabase);
buidler.builder.HostPeachtreeBus();
using var host = builder.Build();
await host.RunAsync();
```

## Project Website
https://github.com/wleader/PeachtreeBus

See the example code in our repo at:
https://github.com/wleader/PeachtreeBus/tree/master/Examples