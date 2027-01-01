using System;

namespace PeachtreeBus;

public abstract class Result<T>
{
    internal Result() { }
    public abstract bool IsSuccess { get; }
    public virtual bool IsFailure => !IsSuccess;
    public abstract T Value { get; }
    public abstract Failure Failure { get; }
    public static implicit operator Result<T>(T value) => new Succeed<T>(value);
    public static implicit operator Result<T>(Exception ex) => new Fail<T>(ex);
    public static implicit operator Result<T>(Failure reason) => new Fail<T>(reason);
    public static implicit operator Result<T>(string message) => new Fail<T>(message);
}

public class Succeed<T>(T value) : Result<T>
{
    public override bool IsSuccess => true;
    public override T Value => value;
    public override Failure Failure => throw new InvalidOperationException("Result was not a failure.");
}

public class Fail<T>(Failure reason) : Result<T>
{
    public override bool IsSuccess => false;
    public override T Value => throw new InvalidOperationException("Result was not successful.");
    public override Failure Failure => reason;
}

public class NoResult<T> : Result<T>
{
    public override bool IsSuccess => false;
    public override bool IsFailure => false;
    public override T Value => throw new InvalidOperationException("Result was not a successful.");
    public override Failure Failure => throw new InvalidOperationException("Result was not a failure.");
}

public class UnusableResult<T>(Failure reason, T value) : Fail<T>(reason)
{
    public override T Value => value;
}
