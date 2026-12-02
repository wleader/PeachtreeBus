using PeachtreeBus.Serialization;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace PeachtreeBus.Data;

/// <summary>
/// A DateTime class that is always in UTC.
/// Removes Ambiguity, and Allows for automatic conversion to and from the database.
/// </summary>
[JsonConverter(typeof(UtcDateTimeJsonConverter))]
public readonly record struct UtcDateTime
{
    private static readonly DateTime _uninitialized = new DateTime(0, DateTimeKind.Utc);

    private readonly DateTime _value;

    // the only way _value.Kind can be Unspecified is if the value was not initialized.
    // this can happen during deserialization. If we detect this instead of returning
    // default of DateTime.MinValue (which is unspecified), we return our own 
    // uninitialized value of DateTime.MinValue (0 ticks) but with a kind of UTC.
    public DateTime Value => _value.Kind == DateTimeKind.Unspecified ? _uninitialized : _value;

    public UtcDateTime(DateTime value)
    {
        if (value.Kind == DateTimeKind.Unspecified)
            throw new ArgumentException($"The Kind property of value cannot be unspecified.", nameof(value));
        _value = value.ToUniversalTime();
    }

    public override string ToString() => Value.ToString();
    public string ToString(string? format) => Value.ToString(format);

    public static implicit operator DateTime(UtcDateTime utcDateTime) => utcDateTime.Value;
    public static implicit operator UtcDateTime(DateTime dateTime) => new(dateTime);

    [ExcludeFromCodeCoverage(Justification = "Minimal Implementation")]
    internal class UtcDateTimeJsonConverter()
    : PeachtreeBusJsonConverter<UtcDateTime, DateTime>
    (u => new(u), u => u.Value);
}

public static class UtcDateTimeExtensions
{
    public static UtcDateTime AddMinutes(this UtcDateTime utcDateTime, double value) => new(utcDateTime.Value.AddMinutes(value));
    public static UtcDateTime AddHours(this UtcDateTime utcDateTime, double value) => new(utcDateTime.Value.AddHours(value));
    public static UtcDateTime AddMilliseconds(this UtcDateTime utcDateTime, double value) => new(utcDateTime.Value.AddMilliseconds(value));
    public static UtcDateTime AddDays(this UtcDateTime utcDateTime, double value) => new(utcDateTime.Value.AddDays(value));
}
