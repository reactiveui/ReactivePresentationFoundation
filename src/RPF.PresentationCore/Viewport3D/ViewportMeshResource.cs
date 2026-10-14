// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Owns immutable native-ready vertex/index data shared across camera-only snapshots.</summary>
public sealed class ViewportMeshResource
{
    /// <summary>The immutable native-ready vertex buffer.</summary>
    private readonly ViewportVertex[] _vertices;

    /// <summary>The immutable checked triangle-index buffer.</summary>
    private readonly uint[] _indices;

    /// <summary>Initializes a new instance of the <see cref="ViewportMeshResource"/> class.</summary>
    /// <param name="id">The stable mesh resource identity.</param>
    /// <param name="revision">The independent mesh revision.</param>
    /// <param name="vertices">The immutable prepared vertex buffer.</param>
    /// <param name="indices">The immutable checked triangle-index buffer.</param>
    /// <param name="normalMode">Zero for provided normals or one for native flat normals.</param>
    internal ViewportMeshResource(ulong id, ulong revision, ViewportVertex[] vertices, uint[] indices, uint normalMode)
    {
        Id = id;
        Revision = revision;
        _vertices = vertices;
        _indices = indices;
        NormalMode = normalMode;
    }

    /// <summary>Gets the stable managed resource identity.</summary>
    public ulong Id { get; }

    /// <summary>Gets the independent mesh revision.</summary>
    public ulong Revision { get; }

    /// <summary>Gets the immutable float32 position/normal/UV data.</summary>
    public ReadOnlyMemory<ViewportVertex> Vertices => _vertices;

    /// <summary>Gets the immutable checked triangle indices.</summary>
    public ReadOnlyMemory<uint> Indices => _indices;

    /// <summary>Gets zero for provided normals or one for native flat normals.</summary>
    public uint NormalMode { get; }
}
