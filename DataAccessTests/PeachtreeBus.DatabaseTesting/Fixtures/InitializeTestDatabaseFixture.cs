using System;
using DotNet.Testcontainers.Containers;
using Moq;
using PeachtreeBus.DatabaseTesting.TestDatabase;

namespace PeachtreeBus.DatabaseTesting.Fixtures;

[TestClass]
public class InitializeTestDatabaseFixture
{
    private InitializeDatabaseService _initializer = null!;
    private readonly Mock<ITestSettings> _settings = new();
    private readonly Mock<IDatabaseContainerBuilder> _builder = new();
    private readonly Mock<IConfigureConnectionStrings> _configure = new();
    private readonly Mock<IPrepareTestDatabase> _prepare = new();
    private readonly Mock<IDatabaseContainer> _container = new();
    
    [TestInitialize]
    public void Initialize()
    {
        _builder.Reset();
        _container.Reset();
        _settings.Reset();
        Given_ReuseContainer(true);

        _builder.Setup(x => x.Build())
            .Returns(() => _container.Object);

        _initializer = new(
            _settings.Object,
            _builder.Object,
            _configure.Object,
            _prepare.Object);
    }

    [TestMethod]
    public void Given_ContainerStartThrows_When_Initialize_Then_Throws()
    {
        var ex = new Exception("Test Exception");
        _container.Setup(x => x.StartAsync())
            .ThrowsAsync(ex);
        
        var thrown = Assert.ThrowsExactly<ApplicationException>(() => _initializer.Initialize());
        Assert.AreSame(ex, thrown.InnerException);
    }

    [TestMethod]
    public void Given_ReuseContainerFalse_When_Cleanup_Then_ContainerDisposed()
    {
        Given_ReuseContainer(false);
        _initializer.Initialize();
        _initializer.Cleanup();
        _container.Verify(x => x.DisposeAsync(), Times.Once);
    }
    
    [TestMethod]
    public void Given_ReuseContainerTrue_When_Cleanup_Then_ContainerNotDisposed()
    {
        Given_ReuseContainer(true);
        _initializer.Initialize();
        _initializer.Cleanup();
        _container.Verify(x => x.DisposeAsync(), Times.Never);
    }

    private void Given_ReuseContainer(bool value)
    {
        _settings.SetupGet(x => x.ReuseContainer).Returns(value);
    }
}