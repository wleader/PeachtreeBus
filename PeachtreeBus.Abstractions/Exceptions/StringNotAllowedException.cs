using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;

namespace PeachtreeBus.Exceptions;

public class StringNotAllowedException : PeachtreeBusException
{
    private StringNotAllowedException(string message) : base(message) { }

    private readonly struct CharComparer(CompareOptions options) : IEqualityComparer<char>
    {
        public bool Equals(char x, char y) => CultureInfo.InvariantCulture.CompareInfo
            .Compare(new ReadOnlySpan<char>(in x), new ReadOnlySpan<char>(in y), options) == 0;

        [ExcludeFromCodeCoverage]
        public int GetHashCode(char obj) => obj.GetHashCode();
    }

    private static bool ContainsOnly<T>(ReadOnlySpan<T> value, ReadOnlySpan<T> allowed, IEqualityComparer<T> comparer)
    {
        foreach(var item in value)
        {
            if (allowed.IndexOf(item, comparer) == -1)
                return false;
        }
        return true;
    }

    public static string ThrowIfNotAllowed(
        string? value,
        string typeName,
        string allowedCharacters,
        CompareOptions options)
    {
        if (string.IsNullOrEmpty(value))
            throw new StringNotAllowedException($"A {typeName} cannot be null, an empty string");

        return ContainsOnly(value, allowedCharacters, new CharComparer(options))
            ? value
            : throw new StringNotAllowedException($"A {typeName} can only contain the characters '{allowedCharacters}'.");
    }
}
