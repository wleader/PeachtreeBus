using PeachtreeBus.ClassNames;
using System;
using System.Text.Json.Serialization;

namespace PeachtreeBus;

/// <summary>
/// Headers stored with the message.
/// </summary>
public class Headers
{
    [JsonIgnore]
    public bool WasDeserialized { get; internal init; } = true;

    [JsonIgnore]
    public Exception? DeserializationException { get; internal init; }

    /// <summary>
    /// the type the message was serialized from and to deserialize it to.
    /// </summary>
    public ClassName MessageClass { get; set; } = ClassName.Default;

    /// <summary>
    /// Any exception details from a previous attempt to process the message.
    /// </summary>
    public string? ExceptionDetails { get; set; }

    /// <summary>
    /// A place for user code to store additional values along with the message.
    /// </summary>
    public UserHeaders UserHeaders { get; set; } = [];

    public Diagnostics Diagnostics { get; set; }
}

public readonly record struct Diagnostics(
    string? TraceParent = null,
    bool StartNewTraceOnReceive = false);
