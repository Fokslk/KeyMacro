using KeyMacro.Infrastructure;

namespace KeyMacro.Core.Tests;

public sealed class SingleInstanceGuardTests
{
    [Fact]
    public void SecondGuardSignalsFirst()
    {
        var name = "KeyMacro.Tests." + Guid.NewGuid().ToString("N");
        using var first = new SingleInstanceGuard(name);
        using var signaled = new ManualResetEventSlim();

        first.ShowRequested += (_, _) => signaled.Set();
        using var second = new SingleInstanceGuard(name);

        Assert.True(first.IsFirstInstance);
        Assert.False(second.IsFirstInstance);
        Assert.True(signaled.Wait(TimeSpan.FromSeconds(2)));
    }

    [Fact]
    public void DisposeReleasesMutex()
    {
        var name = "KeyMacro.Tests." + Guid.NewGuid().ToString("N");
        var first = new SingleInstanceGuard(name);
        Assert.True(first.IsFirstInstance);

        first.Dispose();

        using var second = new SingleInstanceGuard(name);
        Assert.True(second.IsFirstInstance);
    }
}
