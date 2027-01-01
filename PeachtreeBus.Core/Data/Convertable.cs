using System;

namespace PeachtreeBus.Data;

/// <summary>
/// Wraps a class that can be converted to or from a serialized format.
/// </summary>
public abstract class Convertable<T> : Result<T>
{
    internal Convertable() { }
    public static implicit operator Convertable<T>(T value) => new Serializable<T>(value);
    public static implicit operator Convertable<T>(Exception ex) => new DeserializationFailed<T>(ex);
    public static implicit operator Convertable<T>(string message) => new DeserializationFailed<T>(message);
}

/// <summary>
/// When an object is assigned new, or successfully deserializes,
/// It gets wrapped in Serializable making it clear it can be Serialized. 
/// </summary>
public sealed class Serializable<T>(T value) : Convertable<T>
{
    public override bool IsSuccess => true;
    public override T Value => value;
    public override Failure Failure => throw new InvalidOperationException("Conversion did not fail.");
}

/// <summary>
/// When an object fails to deserialize a DeserializationFailed is
/// returned. This object can not be re-serialized and indicates the problem
/// to other code.
/// </summary>
public sealed class DeserializationFailed<T>(Failure failure) : Convertable<T>
{
    public override bool IsSuccess => false;
    public override T Value => throw new InvalidOperationException("Deserialization was not successful.");
    public override Failure Failure => failure;
}
