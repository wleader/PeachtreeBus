using System.Globalization;
using PeachtreeBus.Exceptions;

namespace PeachtreeBus.Data;

public readonly record struct TableName
{
    public const string AllowedCharacters = "abcdefghijklmnopqrstuvwxyz0123456789_";

    public string Value => field
                           ?? throw new NotInitializedException(typeof(TableName));

    public TableName(string value)
    {
        Value = StringNotAllowedException.ThrowIfNotAllowed(
            value, nameof(TableName), AllowedCharacters, CompareOptions.OrdinalIgnoreCase);
    }

    public override string ToString() => Value;
}
