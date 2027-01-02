using System.Diagnostics.CodeAnalysis;

namespace PeachtreeBus.Subscriptions;

[ExcludeFromCodeCoverage(Justification = "Generated Code")]
public readonly record struct Subscription(
    SubscriberId SubscriberId, 
    Topic Topic);