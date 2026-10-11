namespace RPF.Platform.Rust.Tests;

/// <summary>Checks native rejection across the real C ABI without creating desktop windows.</summary>
public sealed class NativeWindowTests
{
    /// <summary>Rejects invalid dimensions before creating any native resources.</summary>
    /// <param name="width">The requested width.</param>
    /// <param name="height">The requested height.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0u, 1u)]
    [Arguments(1u, 0u)]
    [Arguments(8193u, 1u)]
    [Arguments(8192u, 8192u)]
    public async Task InvalidDimensionsRejectCreation(uint width, uint height)
    {
        byte[] title = "test"u8.ToArray();
        await Assert.That(NativeMethods.Create(title, (uint)title.Length, width, height)).IsEqualTo(0ul);
    }

    /// <summary>Foreign handles are rejected by polling, event draining and lifecycle operations.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ForeignHandlesDoNotResolve()
    {
        await Assert.That(NativeMethods.Poll(ulong.MaxValue, out _)).IsEqualTo(-1);
        await Assert.That(NativeMethods.NextPointer(ulong.MaxValue, out _)).IsEqualTo(-1);
        await Assert.That(NativeMethods.SetTopmost(ulong.MaxValue, 1)).IsEqualTo(-1);
        await Assert.That(NativeMethods.Close(ulong.MaxValue)).IsEqualTo(-1);
    }

    /// <summary>Null framebuffer addresses are rejected without dereferencing native memory.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NullFramebufferIsRejected() =>
        await Assert.That(NativeMethods.Present(ulong.MaxValue, 0, 1, 1, 1)).IsEqualTo(-1);
}
