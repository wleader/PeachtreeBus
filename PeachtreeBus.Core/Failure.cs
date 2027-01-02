using System;
using System.Text;

namespace PeachtreeBus;

public abstract class Failure(Failure? innerFailure)
{
    public abstract string Message { get; }
    public Failure? InnerFailure => innerFailure;

    public override string ToString()
    {
        var builder = new StringBuilder();
        Append(builder);
        return builder.ToString();
    }

    private void Append(StringBuilder builder)
    {
        builder.Append(Message);
        if (InnerFailure != null)
        {
            builder.AppendLine();
            builder.Append("Inner failure: ");
            InnerFailure.Append(builder);
        }
    }

    public static implicit operator Failure(string message) => new MessageFailure(message);
    public static implicit operator Failure(Exception ex) => new ExceptionFailure(ex);
}

public class ExceptionFailure(Exception ex, Failure? innerFailure = null) : Failure(innerFailure)
{
    public override string Message => ex.Message;
    public Exception Exception => ex;
}

public class MessageFailure(string message, Failure? innerFailure = null) : Failure(innerFailure)
{
    public override string Message => message;
}

public static class FailureExtensions
{
    public static Exception? GetException(this Failure f) =>
        f is ExceptionFailure efr ? efr.Exception : f.InnerFailure?.GetException();
}