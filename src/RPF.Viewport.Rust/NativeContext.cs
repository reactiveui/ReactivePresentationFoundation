// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Viewport.Rust;

/// <summary>Mirrors the version-one Context record with exact native field order.</summary>
[SuppressMessage("Performance", "PSH1005", Justification = "This fixed-layout native transfer packet is never compared or hashed; value equality does not describe native resource ownership.")]
[SuppressMessage(
    "Style",
    "SST1420",
    Justification = "Explicit backing fields preserve the audited native ABI field names and sequential order; readonly getters avoid defensive packet copies when read through an in reference.")]
[StructLayout(LayoutKind.Sequential, Pack = NativeAbi.Alignment)]
internal struct NativeContext
{
    /// <summary>Stores the native Header field.</summary>
    private NativeHeader _header;

    /// <summary>Stores the native BackendMask field.</summary>
    private uint _backendMask;

    /// <summary>Stores the native ForceFallbackAdapter field.</summary>
    private uint _forceFallbackAdapter;

    /// <summary>Stores the native MaxResidentBytes field.</summary>
    private ulong _maxResidentBytes;

    /// <summary>Stores the native MaxMeshes field.</summary>
    private uint _maxMeshes;

    /// <summary>Stores the native MaxMaterials field.</summary>
    private uint _maxMaterials;

    /// <summary>Stores the native MaxTextures field.</summary>
    private uint _maxTextures;

    /// <summary>Stores the native MaxInstances field.</summary>
    private uint _maxInstances;

    /// <summary>Stores the native MaxLights field.</summary>
    private uint _maxLights;

    /// <summary>Stores the native MaxViewports field.</summary>
    private uint _maxViewports;

    /// <summary>Stores the native MaxVerticesPerMesh field.</summary>
    private uint _maxVerticesPerMesh;

    /// <summary>Stores the native MaxIndicesPerMesh field.</summary>
    private uint _maxIndicesPerMesh;

    /// <summary>Stores the native MaxTextureDimension field.</summary>
    private uint _maxTextureDimension;

    /// <summary>Stores the native MaxViewportDimension field.</summary>
    private uint _maxViewportDimension;

    /// <summary>Stores the native ReadbackSlotsPerViewport field.</summary>
    private uint _readbackSlotsPerViewport;

    /// <summary>Stores the native MaxWaitMilliseconds field.</summary>
    private uint _maxWaitMilliseconds;

    /// <summary>Stores the native Reserved0 field.</summary>
    private uint _reserved0;

    /// <summary>Stores the native Reserved1 field.</summary>
    private uint _reserved1;

    /// <summary>Gets or sets the native Header value.</summary>
    internal NativeHeader Header
    {
        readonly get => _header;
        set => _header = value;
    }

    /// <summary>Gets or sets the native BackendMask value.</summary>
    internal uint BackendMask
    {
        readonly get => _backendMask;
        set => _backendMask = value;
    }

    /// <summary>Gets or sets the native ForceFallbackAdapter value.</summary>
    internal uint ForceFallbackAdapter
    {
        readonly get => _forceFallbackAdapter;
        set => _forceFallbackAdapter = value;
    }

    /// <summary>Gets or sets the native MaxResidentBytes value.</summary>
    internal ulong MaxResidentBytes
    {
        readonly get => _maxResidentBytes;
        set => _maxResidentBytes = value;
    }

    /// <summary>Gets or sets the native MaxMeshes value.</summary>
    internal uint MaxMeshes
    {
        readonly get => _maxMeshes;
        set => _maxMeshes = value;
    }

    /// <summary>Gets or sets the native MaxMaterials value.</summary>
    internal uint MaxMaterials
    {
        readonly get => _maxMaterials;
        set => _maxMaterials = value;
    }

    /// <summary>Gets or sets the native MaxTextures value.</summary>
    internal uint MaxTextures
    {
        readonly get => _maxTextures;
        set => _maxTextures = value;
    }

    /// <summary>Gets or sets the native MaxInstances value.</summary>
    internal uint MaxInstances
    {
        readonly get => _maxInstances;
        set => _maxInstances = value;
    }

    /// <summary>Gets or sets the native MaxLights value.</summary>
    internal uint MaxLights
    {
        readonly get => _maxLights;
        set => _maxLights = value;
    }

    /// <summary>Gets or sets the native MaxViewports value.</summary>
    internal uint MaxViewports
    {
        readonly get => _maxViewports;
        set => _maxViewports = value;
    }

    /// <summary>Gets or sets the native MaxVerticesPerMesh value.</summary>
    internal uint MaxVerticesPerMesh
    {
        readonly get => _maxVerticesPerMesh;
        set => _maxVerticesPerMesh = value;
    }

    /// <summary>Gets or sets the native MaxIndicesPerMesh value.</summary>
    internal uint MaxIndicesPerMesh
    {
        readonly get => _maxIndicesPerMesh;
        set => _maxIndicesPerMesh = value;
    }

    /// <summary>Gets or sets the native MaxTextureDimension value.</summary>
    internal uint MaxTextureDimension
    {
        readonly get => _maxTextureDimension;
        set => _maxTextureDimension = value;
    }

    /// <summary>Gets or sets the native MaxViewportDimension value.</summary>
    internal uint MaxViewportDimension
    {
        readonly get => _maxViewportDimension;
        set => _maxViewportDimension = value;
    }

    /// <summary>Gets or sets the native ReadbackSlotsPerViewport value.</summary>
    internal uint ReadbackSlotsPerViewport
    {
        readonly get => _readbackSlotsPerViewport;
        set => _readbackSlotsPerViewport = value;
    }

    /// <summary>Gets or sets the native MaxWaitMilliseconds value.</summary>
    internal uint MaxWaitMilliseconds
    {
        readonly get => _maxWaitMilliseconds;
        set => _maxWaitMilliseconds = value;
    }

    /// <summary>Gets or sets the native Reserved0 value.</summary>
    internal uint Reserved0
    {
        readonly get => _reserved0;
        set => _reserved0 = value;
    }

    /// <summary>Gets or sets the native Reserved1 value.</summary>
    internal uint Reserved1
    {
        readonly get => _reserved1;
        set => _reserved1 = value;
    }
}
