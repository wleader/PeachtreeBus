using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace PeachtreeBus.DatabaseSharing.Tests;

public class MockConnectionFactory: IDbConnectionFactory
{
    private List<MockConnection> _connections = [];
    public IReadOnlyList<MockConnection> Connections => _connections;

    private Exception? _getConnectionException;
    
    public IDbConnection GetConnection()
    {
        if (_getConnectionException is not null)
            throw _getConnectionException;
        
        var c = new MockConnection();
        _connections.Add(c);
        //c.Object.Open();
        return c.Object;
    }

    public void Reset()
    {
        _getConnectionException = null;
        _connections = [];
    }

    public Exception Given_GetConnectionThrows(Exception? exception = null) => 
        _getConnectionException = exception ?? new Exception("GetConnectionThrows");

    public void Then_ConnectionsOpened(int count) => 
        Assert.AreEqual(count, _connections.Count);
}