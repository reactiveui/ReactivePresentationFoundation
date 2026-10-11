// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Rust.Tests;

/// <summary>NativeWindowTests verifies native rendering behavior.</summary>
public sealed class NativeWindowTests
{
    /// <summary>Rejects invalid dimensions before creating any native resources.</summary>
    /// <param name = "width">The requested width.</param>
    /// <param name = "height">The requested height.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0U, 1U)]
    [Arguments(1U, 0U)]
    [Arguments(8193U, 1U)]
    [Arguments(8192U, 8192U)]
    public async Task InvalidDimensionsRejectCreation(uint width, uint height)
    {
        byte[] title = "test"u8.ToArray();
        await Assert.That(NativeMethods.Create(title, (uint)title.Length, width, height)).IsEqualTo(0UL);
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
    public async Task NullFramebufferIsRejected() => await Assert.That(NativeMethods.Present(ulong.MaxValue, 0, 1, 1, 1)).IsEqualTo(-1);
}
