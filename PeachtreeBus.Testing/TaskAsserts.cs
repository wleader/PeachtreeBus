using System;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace PeachtreeBus.Testing;

public static class TaskAsserts
{
    public static async Task AssertIsBlocked(this Task t, int timeoutMs = 50)
    {
        var blocked = false;
        try
        {
            await t.WaitAsync(TimeSpan.FromMilliseconds(timeoutMs));
        }
        catch (TimeoutException)
        {
            blocked = true;
        }
        Assert.IsTrue(blocked);
    }
}