using System;

namespace PeachtreeBus.Subscriptions;

public readonly record struct Subscription(
    SubscriberId SubscriberId, 
    Topic Topic);