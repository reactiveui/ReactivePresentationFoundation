// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Owns ordered, independently revised material layers.</summary>
public sealed class ViewportMaterialResource
{
    /// <summary>The immutable ordered response layers.</summary>
    private readonly ViewportMaterialLayer[] _layers;

    /// <summary>Initializes a new instance of the <see cref="ViewportMaterialResource"/> class.</summary>
    /// <param name="id">The stable material resource identity.</param>
    /// <param name="revision">The independent material revision.</param>
    /// <param name="layers">The immutable ordered material responses.</param>
    internal ViewportMaterialResource(ulong id, ulong revision, ViewportMaterialLayer[] layers)
    {
        Id = id;
        Revision = revision;
        _layers = layers;
    }

    /// <summary>Gets the stable managed material identity.</summary>
    public ulong Id { get; }

    /// <summary>Gets the independent material revision.</summary>
    public ulong Revision { get; }

    /// <summary>Gets the ordered immutable material responses.</summary>
    public ReadOnlyMemory<ViewportMaterialLayer> Layers => _layers;
}
