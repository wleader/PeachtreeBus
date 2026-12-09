using System.Threading.Tasks;

namespace PeachtreeBus.DatabaseTesting.Fixtures;

[TestClass]
public class ValueTaskExtensionsFixture
{
    [TestMethod]
    public void Given_ValueTaskIsComplete_When_Wait_Then_Returns()
    {
        ValueTask.CompletedTask.Wait();
    }

    [TestMethod]
    public void Given_ValueTaskIsNotComplete_When_Wait_Then_Awaits()
    {
        var task = new ValueTask(Task.Delay(5));
        task.Wait();
    }
}