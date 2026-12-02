using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Exceptions;

namespace PeachtreeBus.Abstractions.Tests.Exceptions;

[TestClass]
public class StringNotAllowedExceptionFixture
{
    private const string AlphaLower = "abcdefghijklmnopqrstuvwxyz";

    [TestMethod]
    [DataRow(null, "", CompareOptions.OrdinalIgnoreCase, DisplayName = "Null Throws")]
    [DataRow("", "", CompareOptions.OrdinalIgnoreCase, DisplayName = "Empty Throws")]
    [DataRow("valid123", AlphaLower, CompareOptions.OrdinalIgnoreCase, DisplayName = "Unmatched Throws")]
    [DataRow("VALID", AlphaLower, CompareOptions.Ordinal, DisplayName = "Match Case Throws")]
    public void Given_Value_And_AllowedChars_And_Options_When_ThrowIfNotAllowed_Then_Throws(
        string? value, string allowedChars, CompareOptions options)
    {
        Assert.ThrowsExactly<StringNotAllowedException>(() => StringNotAllowedException.ThrowIfNotAllowed(value, "TestType", allowedChars, options));
    }

    [TestMethod]
    [DataRow("valid", AlphaLower, CompareOptions.Ordinal, DisplayName = "Match Case Passes")]
    [DataRow("VALID", AlphaLower, CompareOptions.OrdinalIgnoreCase, DisplayName = "Ignore Case Passes")]
    public void Given_Value_And_AllowedChars_And_Options_When_ThrowIfNotAllowed_Then_DoesNotThrow(
        string? value, string allowedChars, CompareOptions options)
    {
        _ = StringNotAllowedException.ThrowIfNotAllowed(value, "TestType", allowedChars, options);
    }
}
