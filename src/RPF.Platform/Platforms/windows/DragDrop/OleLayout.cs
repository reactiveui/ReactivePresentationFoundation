// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Computes the layout of the OLE structures for a pointer size, so that the layout of every platform can be checked on one.</summary>
internal static class OleLayout
{
    /// <summary>The number of 32-bit fields after the device pointer of a <c>FORMATETC</c>: aspect, index and storage kinds.</summary>
    private const int FieldsAfterDevice = 3;

    /// <summary>The number of pointers after the storage kind of a <c>STGMEDIUM</c>: the handle and the owner.</summary>
    private const int PointersAfterKind = 2;

    /// <summary>Gets the offset of the device pointer in a <c>FORMATETC</c>.</summary>
    /// <param name="pointerSize">The pointer size in bytes.</param>
    /// <returns>The offset.</returns>
    internal static int FormatEtcDeviceOffset(int pointerSize) => Align(sizeof(ushort), pointerSize);

    /// <summary>Gets the offset of the aspect in a <c>FORMATETC</c>.</summary>
    /// <param name="pointerSize">The pointer size in bytes.</param>
    /// <returns>The offset.</returns>
    internal static int FormatEtcAspectOffset(int pointerSize) => FormatEtcDeviceOffset(pointerSize) + pointerSize;

    /// <summary>Gets the size of a <c>FORMATETC</c>.</summary>
    /// <param name="pointerSize">The pointer size in bytes.</param>
    /// <returns>The size in bytes.</returns>
    internal static int FormatEtcSize(int pointerSize) =>
        Align(FormatEtcAspectOffset(pointerSize) + (FieldsAfterDevice * sizeof(int)), pointerSize);

    /// <summary>Gets the offset of the handle in a <c>STGMEDIUM</c>.</summary>
    /// <param name="pointerSize">The pointer size in bytes.</param>
    /// <returns>The offset.</returns>
    internal static int StgMediumHandleOffset(int pointerSize) => Align(sizeof(uint), pointerSize);

    /// <summary>Gets the size of a <c>STGMEDIUM</c>.</summary>
    /// <param name="pointerSize">The pointer size in bytes.</param>
    /// <returns>The size in bytes.</returns>
    internal static int StgMediumSize(int pointerSize) => StgMediumHandleOffset(pointerSize) + (PointersAfterKind * pointerSize);

    /// <summary>Rounds a size up to a multiple of an alignment.</summary>
    /// <param name="value">The size.</param>
    /// <param name="alignment">The alignment, a power of two.</param>
    /// <returns>The aligned size.</returns>
    private static int Align(int value, int alignment) => (value + alignment - 1) & ~(alignment - 1);
}
