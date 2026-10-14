// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Viewport.Rust;

/// <summary>Mirrors the version-one SceneDelta record with exact native field order.</summary>
[SuppressMessage("Performance", "PSH1005", Justification = "This fixed-layout native transfer packet is never compared or hashed; value equality does not describe native resource ownership.")]
[SuppressMessage(
    "Style",
    "SST1420",
    Justification = "Explicit backing fields preserve the audited native ABI field names and sequential order; readonly getters avoid defensive packet copies when read through an in reference.")]
[StructLayout(LayoutKind.Sequential, Pack = NativeAbi.Alignment)]
internal struct NativeSceneDelta
{
    /// <summary>Stores the native Header field.</summary>
    private NativeHeader _header;

    /// <summary>Stores the native Viewport field.</summary>
    private ulong _viewport;

    /// <summary>Stores the native Revision field.</summary>
    private ulong _revision;

    /// <summary>Stores the native Upserts field.</summary>
    private ulong _upserts;

    /// <summary>Stores the native Removals field.</summary>
    private ulong _removals;

    /// <summary>Stores the native UpsertCount field.</summary>
    private uint _upsertCount;

    /// <summary>Stores the native UpsertStride field.</summary>
    private uint _upsertStride;

    /// <summary>Stores the native RemovalCount field.</summary>
    private uint _removalCount;

    /// <summary>Stores the native RemovalStride field.</summary>
    private uint _removalStride;

    /// <summary>Gets or sets the native Header value.</summary>
    internal NativeHeader Header
    {
        readonly get => _header;
        set => _header = value;
    }

    /// <summary>Gets or sets the native Viewport value.</summary>
    internal ulong Viewport
    {
        readonly get => _viewport;
        set => _viewport = value;
    }

    /// <summary>Gets or sets the native Revision value.</summary>
    internal ulong Revision
    {
        readonly get => _revision;
        set => _revision = value;
    }

    /// <summary>Gets or sets the native Upserts value.</summary>
    internal ulong Upserts
    {
        readonly get => _upserts;
        set => _upserts = value;
    }

    /// <summary>Gets or sets the native Removals value.</summary>
    internal ulong Removals
    {
        readonly get => _removals;
        set => _removals = value;
    }

    /// <summary>Gets or sets the native UpsertCount value.</summary>
    internal uint UpsertCount
    {
        readonly get => _upsertCount;
        set => _upsertCount = value;
    }

    /// <summary>Gets or sets the native UpsertStride value.</summary>
    internal uint UpsertStride
    {
        readonly get => _upsertStride;
        set => _upsertStride = value;
    }

    /// <summary>Gets or sets the native RemovalCount value.</summary>
    internal uint RemovalCount
    {
        readonly get => _removalCount;
        set => _removalCount = value;
    }

    /// <summary>Gets or sets the native RemovalStride value.</summary>
    internal uint RemovalStride
    {
        readonly get => _removalStride;
        set => _removalStride = value;
    }
}
