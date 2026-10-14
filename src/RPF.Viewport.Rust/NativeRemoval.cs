// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Viewport.Rust;

/// <summary>Mirrors the version-one Removal record with exact native field order.</summary>
[SuppressMessage("Performance", "PSH1005", Justification = "This fixed-layout native transfer packet is never compared or hashed; value equality does not describe native resource ownership.")]
[SuppressMessage(
    "Style",
    "SST1420",
    Justification = "Explicit backing fields preserve the audited native ABI field names and sequential order; readonly getters avoid defensive packet copies when read through an in reference.")]
[StructLayout(LayoutKind.Sequential, Pack = NativeAbi.Alignment)]
internal struct NativeRemoval
{
    /// <summary>Stores the native Id field.</summary>
    private ulong _id;

    /// <summary>Stores the native Revision field.</summary>
    private ulong _revision;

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
}
