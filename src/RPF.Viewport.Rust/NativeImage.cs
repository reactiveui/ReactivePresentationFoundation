// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Viewport.Rust;

/// <summary>Mirrors the version-one Image record with exact native field order.</summary>
[SuppressMessage("Performance", "PSH1005", Justification = "This fixed-layout native transfer packet is never compared or hashed; value equality does not describe native resource ownership.")]
[SuppressMessage(
    "Style",
    "SST1420",
    Justification = "Explicit backing fields preserve the audited native ABI field names and sequential order; readonly getters avoid defensive packet copies when read through an in reference.")]
[StructLayout(LayoutKind.Sequential, Pack = NativeAbi.Alignment)]
internal struct NativeImage
{
    /// <summary>Stores the native Header field.</summary>
    private NativeHeader _header;

    /// <summary>Stores the native Frame field.</summary>
    private ulong _frame;

    /// <summary>Stores the native Viewport field.</summary>
    private ulong _viewport;

    /// <summary>Stores the native SceneRevision field.</summary>
    private ulong _sceneRevision;

    /// <summary>Stores the native CameraRevision field.</summary>
    private ulong _cameraRevision;

    /// <summary>Stores the native LightRevision field.</summary>
    private ulong _lightRevision;

    /// <summary>Stores the native Pixels field.</summary>
    private ulong _pixels;

    /// <summary>Stores the native ByteLength field.</summary>
    private ulong _byteLength;

    /// <summary>Stores the native Width field.</summary>
    private uint _width;

    /// <summary>Stores the native Height field.</summary>
    private uint _height;

    /// <summary>Stores the native RowBytes field.</summary>
    private uint _rowBytes;

    /// <summary>Stores the native Reserved field.</summary>
    private uint _reserved;

    /// <summary>Gets or sets the native Header value.</summary>
    internal NativeHeader Header
    {
        readonly get => _header;
        set => _header = value;
    }

    /// <summary>Gets or sets the native Frame value.</summary>
    internal ulong Frame
    {
        readonly get => _frame;
        set => _frame = value;
    }

    /// <summary>Gets or sets the native Viewport value.</summary>
    internal ulong Viewport
    {
        readonly get => _viewport;
        set => _viewport = value;
    }

    /// <summary>Gets or sets the native SceneRevision value.</summary>
    internal ulong SceneRevision
    {
        readonly get => _sceneRevision;
        set => _sceneRevision = value;
    }

    /// <summary>Gets or sets the native CameraRevision value.</summary>
    internal ulong CameraRevision
    {
        readonly get => _cameraRevision;
        set => _cameraRevision = value;
    }

    /// <summary>Gets or sets the native LightRevision value.</summary>
    internal ulong LightRevision
    {
        readonly get => _lightRevision;
        set => _lightRevision = value;
    }

    /// <summary>Gets or sets the native Pixels value.</summary>
    internal ulong Pixels
    {
        readonly get => _pixels;
        set => _pixels = value;
    }

    /// <summary>Gets or sets the native ByteLength value.</summary>
    internal ulong ByteLength
    {
        readonly get => _byteLength;
        set => _byteLength = value;
    }

    /// <summary>Gets or sets the native Width value.</summary>
    internal uint Width
    {
        readonly get => _width;
        set => _width = value;
    }

    /// <summary>Gets or sets the native Height value.</summary>
    internal uint Height
    {
        readonly get => _height;
        set => _height = value;
    }

    /// <summary>Gets or sets the native RowBytes value.</summary>
    internal uint RowBytes
    {
        readonly get => _rowBytes;
        set => _rowBytes = value;
    }

    /// <summary>Gets or sets the native Reserved value.</summary>
    internal uint Reserved
    {
        readonly get => _reserved;
        set => _reserved = value;
    }
}
