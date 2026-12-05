using System;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace PeachtreeBus.DatabaseSharing.Tests;

[TestClass]
public class BaseDisposableFixture
{
    // Moq requires this to be public
    // ReSharper disable once MemberCanBePrivate.Global
    public interface IResource : IDisposable, IAsyncDisposable;

    private class TestableDisposable(IResource resource) : BaseDisposable<IResource>(resource);

    private readonly Mock<IResource> _resource = new();
    private TestableDisposable _disposable = null!;
    
    [TestInitialize]
    public void Initialize()
    {
        _resource.Reset();
        _disposable = new(_resource.Object);
    }
    
    [TestMethod]
    public void When_DisposeTwice_Then_ResourceDisposedOnce()
    {
        _disposable.Dispose();
        _disposable.Dispose();
        _resource.Verify(x => x.Dispose(), Times.Once);
        _resource.Verify(x => x.DisposeAsync(), Times.Never);
    }
    
    [TestMethod]
    public async Task When_DisposeAsyncTwice_Then_ResourceDisposedOnce()
    {
        await _disposable.DisposeAsync();
        await _disposable.DisposeAsync();
        _resource.Verify(x => x.Dispose(), Times.Never);
        _resource.Verify(x => x.DisposeAsync(), Times.Once);
    }
    
    [TestMethod]
    public async Task When_Dispose_And_DisposeAsync_Then_ResourceDisposedOnce()
    {
        // ReSharper disable once MethodHasAsyncOverload
        _disposable.Dispose();
        await _disposable.DisposeAsync();
        _resource.Verify(x => x.Dispose(), Times.Once);
        _resource.Verify(x => x.DisposeAsync(), Times.Never);
    }
    
    [TestMethod]
    public async Task When_DisposeAsync_And_Dispose_Then_ResourceDisposedOnce()
    {
        await _disposable.DisposeAsync();
        // ReSharper disable once MethodHasAsyncOverload
        _disposable.Dispose();
        _resource.Verify(x => x.Dispose(), Times.Never);
        _resource.Verify(x => x.DisposeAsync(), Times.Once);
    }
}