// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Rust.Tests;

/// <summary>NativeWindowTests verifies native rendering behavior.</summary>
public sealed class NativeWindowTests
{
    /// <summary>Checks packet layout and rejects incompatible wheel ABI requests.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WheelAbiRejectsIncompatibleRequests()
    {
        const uint Version = 1;
        const uint UnsupportedVersion = 2;
        const uint PacketSize = 24;
        const int IncompatiblePacket = -2;
        var size = checked((uint)Unsafe.SizeOf<NativeWheelEvent>());
        await Assert.That(size).IsEqualTo(PacketSize);
        await Assert.That(NativeMethods.NextWheel(ulong.MaxValue, Version, size, out _)).IsEqualTo(-1);
        await Assert.That(NativeMethods.NextWheel(ulong.MaxValue, UnsupportedVersion, size, out _)).IsEqualTo(IncompatiblePacket);
        await Assert.That(NativeMethods.NextWheel(ulong.MaxValue, Version, size - 1, out _)).IsEqualTo(IncompatiblePacket);
    }

    /// <summary>Rejects an icon request for a window that does not exist.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task MissingWindowRejectsIconPath()
    {
        byte[] path = [(byte)'a'];
        await Assert.That(NativeMethods.SetIconPath(0, path, checked((uint)path.Length))).IsEqualTo(-1);
    }

    /// <summary>Preserves hardware and character packets while filling missing physical scan codes.</summary>
    /// <param name="message">The keyboard message.</param>
    /// <param name="virtualKey">The virtual key.</param>
    /// <param name="flags">The original transition flags.</param>
    /// <param name="mappedScanCode">The mapped scan code.</param>
    /// <param name="expected">The expected normalized flags.</param>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    [Arguments(0x100U, 0x41U, 1L, 0x1EU, 0x001E0001L)]
    [Arguments(0x101U, 0x41U, 0xC0000001L, 0x1EU, 0xC01E0001L)]
    [Arguments(0x104U, 0x41U, 0x60000003L, 0x1EU, 0x601E0003L)]
    [Arguments(0x105U, 0x41U, 0xE1000002L, 0x1EU, 0xE11E0002L)]
    [Arguments(0x100U, 0xA3U, 1L, 0xE01DU, 0x011D0001L)]
    [Arguments(0x100U, 0x13U, 1L, 0xE145U, 0x00450001L)]
    [Arguments(0x101U, 0x41U, 0xC11D0001L, 0x1EU, 0xC11D0001L)]
    [Arguments(0x100U, 0x41U, 1L, 0U, 1L)]
    [Arguments(0x100U, 0xE7U, 1L, 0x1EU, 1L)]
    [Arguments(0x100U, 0U, 1L, 0x1EU, 1L)]
    [Arguments(0x100U, 0xFFU, 1L, 0x1EU, 1L)]
    [Arguments(0x102U, 0x41U, 1L, 0x1EU, 1L)]
    [Arguments(0x103U, 0x41U, 1L, 0x1EU, 1L)]
    [Arguments(0x106U, 0x41U, 1L, 0x1EU, 1L)]
    [Arguments(0x109U, 0x41U, 1L, 0x1EU, 1L)]
    [Arguments(0x200U, 0x41U, 1L, 0x1EU, 1L)]
    public async Task KeyboardScanCodeNormalizationPreservesMessageSemantics(uint message, uint virtualKey, long flags, uint mappedScanCode, long expected)
        => await Assert.That(NativeMethods.NormalizeKeyMessage(message, virtualKey, flags, mappedScanCode)).IsEqualTo(expected);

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
