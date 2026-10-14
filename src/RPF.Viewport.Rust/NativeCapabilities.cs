// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Viewport.Rust;

/// <summary>Mirrors the version-one Capabilities record with exact native field order.</summary>
[SuppressMessage("Performance", "PSH1005", Justification = "This fixed-layout native transfer packet is never compared or hashed; value equality does not describe native resource ownership.")]
[SuppressMessage(
    "Style",
    "SST1420",
    Justification = "Explicit backing fields preserve the audited native ABI field names and sequential order; readonly getters avoid defensive packet copies when read through an in reference.")]
[StructLayout(LayoutKind.Sequential, Pack = NativeAbi.Alignment)]
internal struct NativeCapabilities
{
    /// <summary>Stores the native Header field.</summary>
    private NativeHeader _header;

    /// <summary>Stores the native Backend field.</summary>
    private uint _backend;

    /// <summary>Stores the native DeviceKind field.</summary>
    private uint _deviceKind;

    /// <summary>Stores the native Flags field.</summary>
    private ulong _flags;

    /// <summary>Stores the native DeviceGeneration field.</summary>
    private ulong _deviceGeneration;

    /// <summary>Stores the native Vendor field.</summary>
    private uint _vendor;

    /// <summary>Stores the native Device field.</summary>
    private uint _device;

    /// <summary>Stores the native MaxTextureDimension field.</summary>
    private uint _maxTextureDimension;

    /// <summary>Stores the native MaxBufferBytes field.</summary>
    private uint _maxBufferBytes;

    /// <summary>Stores the native ResidentBytes field.</summary>
    private ulong _residentBytes;

    /// <summary>Stores the native SubmittedFrames field.</summary>
    private ulong _submittedFrames;

    /// <summary>Stores the native MeshUploadBytes field.</summary>
    private ulong _meshUploadBytes;

    /// <summary>Stores the native TextureUploadBytes field.</summary>
    private ulong _textureUploadBytes;

    /// <summary>Stores the native RenderedFrames field.</summary>
    private ulong _renderedFrames;

    /// <summary>Stores the native DrawCalls field.</summary>
    private ulong _drawCalls;

    /// <summary>Stores the native DeviceState field.</summary>
    private uint _deviceState;

    /// <summary>Stores the native Reserved field.</summary>
    private uint _reserved;

    /// <summary>Stores the native AdapterName field.</summary>
    [SuppressMessage(
        "Style",
        "SST1424",
        Justification = "C# fixed buffers cannot be readonly; native capabilities output writes this fixed-capacity ABI storage.")]
    [SuppressMessage(
        "Style",
        "SST1440",
        Justification = "Native capabilities output writes this opaque 128-byte adapter-name tail; its storage is required by the ABI even though managed code does not read it.")]
    private unsafe fixed byte _adapterName[NativeAbi.AdapterNameBytes];

    /// <summary>Gets or sets the native Header value.</summary>
    internal NativeHeader Header
    {
        readonly get => _header;
        set => _header = value;
    }

    /// <summary>Gets or sets the native Backend value.</summary>
    internal uint Backend
    {
        readonly get => _backend;
        set => _backend = value;
    }

    /// <summary>Gets or sets the native DeviceKind value.</summary>
    internal uint DeviceKind
    {
        readonly get => _deviceKind;
        set => _deviceKind = value;
    }

    /// <summary>Gets or sets the native Flags value.</summary>
    internal ulong Flags
    {
        readonly get => _flags;
        set => _flags = value;
    }

    /// <summary>Gets or sets the native DeviceGeneration value.</summary>
    internal ulong DeviceGeneration
    {
        readonly get => _deviceGeneration;
        set => _deviceGeneration = value;
    }

    /// <summary>Gets or sets the native Vendor value.</summary>
    internal uint Vendor
    {
        readonly get => _vendor;
        set => _vendor = value;
    }

    /// <summary>Gets or sets the native Device value.</summary>
    internal uint Device
    {
        readonly get => _device;
        set => _device = value;
    }

    /// <summary>Gets or sets the native MaxTextureDimension value.</summary>
    internal uint MaxTextureDimension
    {
        readonly get => _maxTextureDimension;
        set => _maxTextureDimension = value;
    }

    /// <summary>Gets or sets the native MaxBufferBytes value.</summary>
    internal uint MaxBufferBytes
    {
        readonly get => _maxBufferBytes;
        set => _maxBufferBytes = value;
    }

    /// <summary>Gets or sets the native ResidentBytes value.</summary>
    internal ulong ResidentBytes
    {
        readonly get => _residentBytes;
        set => _residentBytes = value;
    }

    /// <summary>Gets or sets the native SubmittedFrames value.</summary>
    internal ulong SubmittedFrames
    {
        readonly get => _submittedFrames;
        set => _submittedFrames = value;
    }

    /// <summary>Gets or sets the native MeshUploadBytes value.</summary>
    internal ulong MeshUploadBytes
    {
        readonly get => _meshUploadBytes;
        set => _meshUploadBytes = value;
    }

    /// <summary>Gets or sets the native TextureUploadBytes value.</summary>
    internal ulong TextureUploadBytes
    {
        readonly get => _textureUploadBytes;
        set => _textureUploadBytes = value;
    }

    /// <summary>Gets or sets the native RenderedFrames value.</summary>
    internal ulong RenderedFrames
    {
        readonly get => _renderedFrames;
        set => _renderedFrames = value;
    }

    /// <summary>Gets or sets the native DrawCalls value.</summary>
    internal ulong DrawCalls
    {
        readonly get => _drawCalls;
        set => _drawCalls = value;
    }

    /// <summary>Gets or sets the native DeviceState value.</summary>
    internal uint DeviceState
    {
        readonly get => _deviceState;
        set => _deviceState = value;
    }

    /// <summary>Gets or sets the native Reserved value.</summary>
    internal uint Reserved
    {
        readonly get => _reserved;
        set => _reserved = value;
    }
}
