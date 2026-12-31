using PeachtreeBus.Exceptions;
using PeachtreeBus.Serialization;
using System;
using System.Text.Json.Serialization;

namespace PeachtreeBus.Subscriptions;

[JsonConverter(typeof(SubscriberIdJsonConverter))]
public readonly record struct SubscriberId
{
    public const int MaxLength = 64;

    public string Value => field
        ?? throw new SubscriberIdException("SubscriberId is not initialized.");

    public SubscriberId(string value) : this(value, true) { }

    private SubscriberId(string? value, bool validate)
    {
        if (validate)
            SubscriberIdException.ThrowIfInvalid(value!);
        Value = value!;
    }

    public override string ToString() => Value;

    public static SubscriberId New() => new(Guid.NewGuid().ToString("N"));

    public static SubscriberId Invalid { get; } = new("", false);

    public class SubscriberIdJsonConverter()
        : PeachtreeBusJsonConverter<SubscriberId, string>(v => new(v!), v => v.Value);
}

public class SubscriberIdException(string message) : PeachtreeBusException(message)
{
    public static void ThrowIfInvalid(string? value)
    {
        if (string.IsNullOrEmpty(value))
            throw new SubscriberIdException(
                "A SubscriberId cannot be null or empty.");

        if (value.Length > SubscriberId.MaxLength)
            throw new SubscriberIdException(
                $"A SubscriberId has a max length of {SubscriberId.MaxLength} characters.");
    }
}

public static class SubscriberIdExtensions
{
    public static SubscriberId RequireValid(this SubscriberId subscriberId)
    {
        SubscriberIdException.ThrowIfInvalid(subscriberId.Value);
        return subscriberId;
    }
}

