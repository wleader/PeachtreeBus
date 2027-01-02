using Dapper;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PeachtreeBus.Core.Tests.Fakes;
using PeachtreeBus.Data;
using PeachtreeBus.DatabaseSharing;
using PeachtreeBus.Errors;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PeachtreeBus.Core.Tests.Data;

public abstract class MsSqlBusDataAccessFixtureBase
{
    protected MsSqlBusDataAccess _dataAccess = default!;
    private readonly Mock<IBusConfiguration> _busConfiguration = new();
    private readonly Mock<IDapperMethods> _dapperMethods = new();
    protected readonly Mock<ISharedDatabase> _sharedDb = new();
    protected readonly FakeBreakerProvider _breakerProvider = new();

    private BreakerKey _breakerKey;

    [TestInitialize]
    public void Initialize()
    {
        _busConfiguration.Reset();
        _dapperMethods.Reset();
        _sharedDb.Reset();

        _busConfiguration.SetupGet(c => c.Schema)
            .Returns(new SchemaName("PBus"));
        _busConfiguration.SetupGet(c => c.ConnectionString)
            .Returns("CONNECTIONSTRING");

        _breakerKey = new(BreakerType.DatabaseConnection, "CONNECTIONSTRING");

        _dataAccess = new(
            _sharedDb.Object,
            _busConfiguration.Object,
            FakeLog.Create<MsSqlBusDataAccess>(),
            _dapperMethods.Object,
            _breakerProvider);
    }

    protected void AssertStatementContains(string expected)
    {
        Assert.AreEqual(1, _dapperMethods.Invocations.Count);
        var statement = (string)_dapperMethods.Invocations[0].Arguments[0];
        Assert.IsTrue(statement.Contains(expected),
            $"The SQL Statement did not contain the expected fragment \"{expected}\".\r\nStatement:\r\n{statement}");
    }

    protected void AssertParameterSet<T>(string parameterName, T expected)
    {
        Assert.AreEqual(1, _dapperMethods.Invocations.Count);
        var parameters = (DynamicParameters?)_dapperMethods.Invocations[0].Arguments[1];
        Assert.IsNotNull(parameters);
        var actual = parameters.Get<T>(parameterName);
        Assert.AreEqual(expected, actual);
    }

    protected void AssertEnumerableParameterSet<T>(string parameterName, IEnumerable<T> expected)
    {
        Assert.AreEqual(1, _dapperMethods.Invocations.Count);
        var parameters = (DynamicParameters?)_dapperMethods.Invocations[0].Arguments[1];
        Assert.IsNotNull(parameters);
        var actual = parameters.Get<IEnumerable<T>>(parameterName);
        Assert.IsNotNull(actual);
        Assert.IsTrue(expected.SequenceEqual(actual));
    }

    protected class TestException : Exception;
}
