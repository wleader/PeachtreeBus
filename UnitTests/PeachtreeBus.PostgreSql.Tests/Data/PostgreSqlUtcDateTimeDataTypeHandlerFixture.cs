using System;
using System.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Core.Tests.Data;
using PeachtreeBus.Data;

namespace PeachtreeBus.PostgreSql.Tests.Data;

[TestClass]
public class PostgreSqlUtcDateTimeDataTypeHandlerFixture : TypeHandlerFixtureBase<UtcDateTime, PostgreSqlUtcDateTimeHandler>
{
    private DateTime StringToUtc(string value) => DateTime.SpecifyKind(DateTime.Parse(value), DateTimeKind.Utc);

    [TestMethod]
    [DataRow("2025-06-20 21:37:38.4778237")]
    public void Given_Value_When_SetValue_Then_ParameterIsSetup(string value)
    {
        var dateTime = StringToUtc(value);
        VerifySetValue(dateTime, null, dateTime);
    }

    [TestMethod]
    [DataRow("2025-06-20 21:37:38.4778237")]
    public void Given_Value_When_Parse_Then_Result(string value)
    {
        VerifyParse(StringToUtc(value), StringToUtc(value));
    }
}
