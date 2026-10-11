// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace System.Windows.Media.Media3D;

/// <summary>Renders the hosted visual of a surface into a cached image and renders it again only after the visual or its layout changed.</summary>
internal sealed class VisualTextureSource
{
    /// <summary>Defines the largest texture side in pixels.</summary>
    internal const int MaximumDimension = 2048;

    /// <summary>Defines the device independent resolution.</summary>
    private const double DeviceIndependentDpi = 96;

    /// <summary>Defines the bytes of one BGRA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>Maps each prepared host material to the source that paints it.</summary>
    private static readonly Runtime.CompilerServices.ConditionalWeakTable<Material, VisualTextureSource> Hosts = new();

    /// <summary>Stores the surface whose visual is rendered.</summary>
    private readonly WeakReference<Viewport2DVisual3D> _owner;

    /// <summary>Stores the stable identity of the texture.</summary>
    private readonly ulong _id = SceneResourceIdentity.Next();

    /// <summary>Stores the image of the last render.</summary>
    private ViewportTextureResource? _texture;

    /// <summary>Stores the revision of the last render.</summary>
    private ulong _revision;

    /// <summary>Stores whether the visual changed since the last render.</summary>
    private bool _dirty = true;

    /// <summary>Initializes a new instance of the <see cref="VisualTextureSource"/> class.</summary>
    /// <param name="owner">The surface whose visual is rendered.</param>
    internal VisualTextureSource(Viewport2DVisual3D owner) => _owner = new(owner);

    /// <summary>Gets the version that changes whenever the image has to be prepared again.</summary>
    internal ulong Version { get; private set; } = 1;

    /// <summary>Finds the source that paints a prepared host material.</summary>
    /// <param name="material">The material that was prepared by the surface.</param>
    /// <returns>The source, or null for an ordinary material.</returns>
    internal static VisualTextureSource? Find(Material material) => Hosts.TryGetValue(material, out var source) ? source : null;

    /// <summary>Makes a prepared host material paint with a source.</summary>
    /// <param name="material">The host material of the surface.</param>
    /// <param name="source">The source that renders the hosted visual.</param>
    internal static void Register(Material material, VisualTextureSource source) => Hosts.AddOrUpdate(material, source);

    /// <summary>Records that the visual changed so that the next preparation renders it again.</summary>
    internal void Invalidate()
    {
        _dirty = true;
        Version = checked(Version + 1);
    }

    /// <summary>Gets the image of the hosted visual, rendering it first when it changed.</summary>
    /// <returns>The image, or null while there is no visual, no rasterizer or nothing to draw.</returns>
    internal ViewportTextureResource? GetTexture()
    {
        if (!_dirty)
        {
            return _texture;
        }

        _dirty = false;
        _texture = _owner.TryGetTarget(out var owner) ? Render(owner) : null;
        return _texture;
    }

    /// <summary>Renders the hosted visual of a surface at its own size.</summary>
    /// <param name="owner">The surface.</param>
    /// <returns>The new image, or null when nothing can be drawn.</returns>
    private ViewportTextureResource? Render(Viewport2DVisual3D owner)
    {
        if (owner.Visual is not { } visual || ImageServices.VisualRasterizer is not { } rasterizer)
        {
            return null;
        }

        var bounds = owner.GetHostedBounds();
        if (bounds.IsEmpty || !double.IsFinite(bounds.Width) || !double.IsFinite(bounds.Height) || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return null;
        }

        var width = Math.Clamp((int)Math.Ceiling(bounds.Width), 1, MaximumDimension);
        var height = Math.Clamp((int)Math.Ceiling(bounds.Height), 1, MaximumDimension);
        var pixels = new byte[checked(width * height * BytesPerPixel)];
        rasterizer.Rasterize(visual, pixels, width, height, DeviceIndependentDpi * width / bounds.Width, DeviceIndependentDpi * height / bounds.Height);
        _revision = checked(_revision + 1);
        return new(_id, _revision, width, height, pixels);
    }
}
