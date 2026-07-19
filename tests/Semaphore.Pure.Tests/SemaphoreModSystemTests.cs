using Vintagestory.API.Common;
using Xunit;

namespace Semaphore.Pure.Tests;

public class SemaphoreModSystemTests
{
    private readonly SemaphoreModSystem _system = new();

    [Fact]
    public void ShouldLoad_Should_BeTrue_When_ServerSide()
    {
        Assert.True(_system.ShouldLoad(EnumAppSide.Server));
    }

    [Fact]
    public void ShouldLoad_Should_BeFalse_When_ClientSide()
    {
        Assert.False(_system.ShouldLoad(EnumAppSide.Client));
    }

    [Fact]
    public void ExecuteOrder_Should_RunAfterManifold()
    {
        const double manifoldExecuteOrder = 0.05;
        Assert.True(_system.ExecuteOrder() > manifoldExecuteOrder);
    }
}
