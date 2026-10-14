// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Viewport.Rust;

/// <summary>Mirrors the version-one Instance record with exact native field order.</summary>
[SuppressMessage("Performance", "PSH1005", Justification = "This fixed-layout native transfer packet is never compared or hashed; value equality does not describe native resource ownership.")]
[SuppressMessage(
    "Style",
    "SST1420",
    Justification = "Explicit backing fields preserve the audited native ABI field names and sequential order; readonly getters avoid defensive packet copies when read through an in reference.")]
[StructLayout(LayoutKind.Sequential, Pack = NativeAbi.Alignment)]
internal struct NativeInstance
{
    /// <summary>Stores the native Id field.</summary>
    private ulong _id;

    /// <summary>Stores the native Revision field.</summary>
    private ulong _revision;

    /// <summary>Stores the native Mesh field.</summary>
    private ulong _mesh;

    /// <summary>Stores the native FrontMaterial field.</summary>
    private ulong _frontMaterial;

    /// <summary>Stores the native BackMaterial field.</summary>
    private ulong _backMaterial;

    /// <summary>Stores the native Flags field.</summary>
    private uint _flags;

    /// <summary>Stores the native FrontFacePolicy field.</summary>
    private uint _frontFacePolicy;

    /// <summary>Stores the native World field.</summary>
    private NativeMatrix _world;

    /// <summary>Gets or sets the native Id value.</summary>
    internal ulong Id
    {
        readonly get => _id;
        set => _id = value;
    }

    /// <summary>Gets or sets the native Revision value.</summary>
    internal ulong Revision
    {
        readonly get => _revision;
        set => _revision = value;
    }

    /// <summary>Gets or sets the native Mesh value.</summary>
    internal ulong Mesh
    {
        readonly get => _mesh;
        set => _mesh = value;
    }

    /// <summary>Gets or sets the native FrontMaterial value.</summary>
    internal ulong FrontMaterial
    {
        readonly get => _frontMaterial;
        set => _frontMaterial = value;
    }

    /// <summary>Gets or sets the native BackMaterial value.</summary>
    internal ulong BackMaterial
    {
        readonly get => _backMaterial;
        set => _backMaterial = value;
    }

    /// <summary>Gets or sets the native Flags value.</summary>
    internal uint Flags
    {
        readonly get => _flags;
        set => _flags = value;
    }

    /// <summary>Gets or sets the native FrontFacePolicy value.</summary>
    internal uint FrontFacePolicy
    {
        readonly get => _frontFacePolicy;
        set => _frontFacePolicy = value;
    }

    /// <summary>Gets or sets the native World value.</summary>
    internal NativeMatrix World
    {
        readonly get => _world;
        set => _world = value;
    }
}
