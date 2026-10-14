// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Viewport.Rust;

/// <summary>Mirrors the version-one Mesh record with exact native field order.</summary>
[SuppressMessage("Performance", "PSH1005", Justification = "This fixed-layout native transfer packet is never compared or hashed; value equality does not describe native resource ownership.")]
[SuppressMessage(
    "Style",
    "SST1420",
    Justification = "Explicit backing fields preserve the audited native ABI field names and sequential order; readonly getters avoid defensive packet copies when read through an in reference.")]
[StructLayout(LayoutKind.Sequential, Pack = NativeAbi.Alignment)]
internal struct NativeMesh
{
    /// <summary>Stores the native Header field.</summary>
    private NativeHeader _header;

    /// <summary>Stores the native Handle field.</summary>
    private ulong _handle;

    /// <summary>Stores the native Revision field.</summary>
    private ulong _revision;

    /// <summary>Stores the native Vertices field.</summary>
    private ulong _vertices;

    /// <summary>Stores the native Indices field.</summary>
    private ulong _indices;

    /// <summary>Stores the native VertexCount field.</summary>
    private uint _vertexCount;

    /// <summary>Stores the native IndexCount field.</summary>
    private uint _indexCount;

    /// <summary>Stores the native VertexStride field.</summary>
    private uint _vertexStride;

    /// <summary>Stores the native NormalMode field.</summary>
    private uint _normalMode;

    /// <summary>Gets or sets the native Header value.</summary>
    internal NativeHeader Header
    {
        readonly get => _header;
        set => _header = value;
    }

    /// <summary>Gets or sets the native Handle value.</summary>
    internal ulong Handle
    {
        readonly get => _handle;
        set => _handle = value;
    }

    /// <summary>Gets or sets the native Revision value.</summary>
    internal ulong Revision
    {
        readonly get => _revision;
        set => _revision = value;
    }

    /// <summary>Gets or sets the native Vertices value.</summary>
    internal ulong Vertices
    {
        readonly get => _vertices;
        set => _vertices = value;
    }

    /// <summary>Gets or sets the native Indices value.</summary>
    internal ulong Indices
    {
        readonly get => _indices;
        set => _indices = value;
    }

    /// <summary>Gets or sets the native VertexCount value.</summary>
    internal uint VertexCount
    {
        readonly get => _vertexCount;
        set => _vertexCount = value;
    }

    /// <summary>Gets or sets the native IndexCount value.</summary>
    internal uint IndexCount
    {
        readonly get => _indexCount;
        set => _indexCount = value;
    }

    /// <summary>Gets or sets the native VertexStride value.</summary>
    internal uint VertexStride
    {
        readonly get => _vertexStride;
        set => _vertexStride = value;
    }

    /// <summary>Gets or sets the native NormalMode value.</summary>
    internal uint NormalMode
    {
        readonly get => _normalMode;
        set => _normalMode = value;
    }
}
