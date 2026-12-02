using PeachtreeBus.Exceptions;
using PeachtreeBus.Serialization;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace PeachtreeBus.ClassNames;

/// <summary>
/// Contains a string representation of a System.Type
/// </summary>
[JsonConverter(typeof(ClassNameJsonConverter))]
public readonly record struct ClassName
{
    private readonly string _value;

    public string Value => _value
        ?? throw new NotInitializedException(typeof(ClassName));

    public ClassName(string value) : this(value, false) { }

    private ClassName(string? value, bool skipNullCheck = false)
    {
        if (!skipNullCheck)
            ArgumentException.ThrowIfNullOrWhiteSpace(value, nameof(value));
        _value = value!;
    }

    public override string ToString() => Value;

    public static readonly ClassName Uninitialized = new(null, true);
    public static readonly ClassName Default = new("System.Object, System.Private.CoreLib");

    [ExcludeFromCodeCoverage(Justification = "Minimal Implementation")]
    public class ClassNameJsonConverter()
        : PeachtreeBusJsonConverter<ClassName, string>(
            s => new(s, true), s => s.Value);
}
