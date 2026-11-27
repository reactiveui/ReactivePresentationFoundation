// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Checks the layout of the OLE structures for the pointer sizes of x86, x64 and arm64.</summary>
public class OleStructuresTests
{
    /// <summary>The pointer size of x86.</summary>
    private const int X86Pointer = 4;

    /// <summary>The pointer size of x64 and arm64.</summary>
    private const int X64Pointer = 8;

    /// <summary>The size of a <c>FORMATETC</c> on x86.</summary>
    private const int X86FormatEtc = 20;

    /// <summary>The size of a <c>FORMATETC</c> on x64 and arm64.</summary>
    private const int X64FormatEtc = 32;

    /// <summary>The size of a <c>STGMEDIUM</c> on x86.</summary>
    private const int X86StgMedium = 12;

    /// <summary>The size of a <c>STGMEDIUM</c> on x64 and arm64.</summary>
    private const int X64StgMedium = 24;

    /// <summary>The size of a <c>POINTL</c>: two 32-bit coordinates.</summary>
    private const int PointLBytes = 2 * sizeof(int);

    /// <summary>The storage kinds that the content request asks for.</summary>
    private const uint ContentMedia = OleConstants.MediumGlobal | OleConstants.MediumStream;

    /// <summary>A value that is found in the bytes of a structure to locate the field that holds it.</summary>
    private const uint DeviceMarker = 0x55667788;

    /// <summary>Another value that is found in the bytes of a structure.</summary>
    private const uint AspectMarker = 0x11223344;

    /// <summary>The device pointer sits after the 16-bit format, aligned to the pointer size.</summary>
    /// <param name="pointerSize">The pointer size in bytes.</param>
    /// <param name="deviceOffset">The expected offset of the device pointer.</param>
    /// <param name="aspectOffset">The expected offset of the aspect.</param>
    /// <param name="size">The expected size of the structure.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments(X86Pointer, X86Pointer, 2 * X86Pointer, X86FormatEtc)]
    [Arguments(X64Pointer, X64Pointer, 2 * X64Pointer, X64FormatEtc)]
    public async Task FormatEtcLayoutFollowsThePointerSize(int pointerSize, int deviceOffset, int aspectOffset, int size)
    {
        await Assert.That(OleLayout.FormatEtcDeviceOffset(pointerSize)).IsEqualTo(deviceOffset);
        await Assert.That(OleLayout.FormatEtcAspectOffset(pointerSize)).IsEqualTo(aspectOffset);
        await Assert.That(OleLayout.FormatEtcSize(pointerSize)).IsEqualTo(size);
    }

    /// <summary>The storage kind is followed by the pointer-aligned handle and owner.</summary>
    /// <param name="pointerSize">The pointer size in bytes.</param>
    /// <param name="handleOffset">The expected offset of the handle.</param>
    /// <param name="size">The expected size of the structure.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments(X86Pointer, X86Pointer, X86StgMedium)]
    [Arguments(X64Pointer, X64Pointer, X64StgMedium)]
    public async Task StgMediumLayoutFollowsThePointerSize(int pointerSize, int handleOffset, int size)
    {
        await Assert.That(OleLayout.StgMediumHandleOffset(pointerSize)).IsEqualTo(handleOffset);
        await Assert.That(OleLayout.StgMediumSize(pointerSize)).IsEqualTo(size);
    }

    /// <summary>The managed structures have the size and offsets that the layout calculator gives for the pointer size of this process.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ManagedStructuresMatchTheCalculatedLayout()
    {
        var pointer = IntPtr.Size;
        await Assert.That(Unsafe.SizeOf<FormatEtc>()).IsEqualTo(OleLayout.FormatEtcSize(pointer));
        FormatEtc format = new() { Device = (nint)DeviceMarker, Aspect = AspectMarker };
        await Assert.That(FindOffset(format, DeviceMarker)).IsEqualTo(OleLayout.FormatEtcDeviceOffset(pointer));
        await Assert.That(FindOffset(format, AspectMarker)).IsEqualTo(OleLayout.FormatEtcAspectOffset(pointer));
        await Assert.That(Unsafe.SizeOf<StgMedium>()).IsEqualTo(OleLayout.StgMediumSize(pointer));
        StgMedium medium = new() { Medium = AspectMarker, Handle = (nint)DeviceMarker };
        await Assert.That(FindOffset(medium, DeviceMarker)).IsEqualTo(OleLayout.StgMediumHandleOffset(pointer));
        await Assert.That(Unsafe.SizeOf<PointL>()).IsEqualTo(PointLBytes);
    }

    /// <summary>A request for content asks for all parts of the content aspect.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ContentRequestUsesTheContentAspectAndAllParts()
    {
        var request = FormatEtc.ForContent(OleConstants.FormatUnicodeText, ContentMedia);
        await Assert.That(request.Format).IsEqualTo(OleConstants.FormatUnicodeText);
        await Assert.That(request.Aspect).IsEqualTo(1U);
        await Assert.That(request.Index).IsEqualTo(-1);
        await Assert.That(request.Medium).IsEqualTo(ContentMedia);
        await Assert.That(request.Device).IsEqualTo((nint)0);
    }

    /// <summary>Finds the offset of a 32-bit value in the bytes of a structure.</summary>
    /// <typeparam name="T">The structure type.</typeparam>
    /// <param name="value">The structure.</param>
    /// <param name="marker">The value to look for.</param>
    /// <returns>The offset, or minus one.</returns>
    private static int FindOffset<T>(T value, uint marker)
        where T : unmanaged =>
        MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref value, 1)).IndexOf(BitConverter.GetBytes(marker));
}
