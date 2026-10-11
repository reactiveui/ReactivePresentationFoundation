// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Retains the rasterized subtree of one visual that has a <see cref="BitmapCache"/>.</summary>
internal sealed class SkiaBitmapCacheEntry
{
    /// <summary>The device scale difference below which a cached image is reused.</summary>
    private const double ScaleTolerance = 1E-6;

    /// <summary>Guards the entry state.</summary>
    private readonly Lock _gate = new();

    /// <summary>The cached image, or null when none is valid.</summary>
    private SKImage? _image;

    /// <summary>The pixel grid the image was rendered for.</summary>
    private Grid _grid;

    /// <summary>Whether the visual was invalidated since the image was rendered.</summary>
    private bool _dirty = true;

    /// <summary>Initializes a new instance of the <see cref="SkiaBitmapCacheEntry"/> class and watches the visual.</summary>
    /// <param name="visual">The cached visual.</param>
    internal SkiaBitmapCacheEntry(Visual visual) => visual.Invalidated += OnInvalidated;

    /// <summary>Tries to take the image when it is still valid for a device scale.</summary>
    /// <param name="scaleX">The horizontal pixels per local unit.</param>
    /// <param name="scaleY">The vertical pixels per local unit.</param>
    /// <param name="grid">The grid the image covers.</param>
    /// <returns>The image, or null when the subtree must be rendered again.</returns>
    internal SKImage? GetValid(double scaleX, double scaleY, out Grid grid)
    {
        lock (_gate)
        {
            grid = _grid;
            return !_dirty && _image is not null && Math.Abs(_grid.ScaleX - scaleX) < ScaleTolerance && Math.Abs(_grid.ScaleY - scaleY) < ScaleTolerance ? _image : null;
        }
    }

    /// <summary>Marks the entry as being rendered so invalidations during rendering are noticed.</summary>
    internal void BeginRender()
    {
        lock (_gate)
        {
            _dirty = false;
        }
    }

    /// <summary>Stores a freshly rendered image.</summary>
    /// <param name="image">The image, owned by the entry afterwards.</param>
    /// <param name="grid">The grid it covers.</param>
    /// <param name="cacheable">Whether the content may be reused; false keeps the entry dirty.</param>
    internal void Store(SKImage image, in Grid grid, bool cacheable)
    {
        lock (_gate)
        {
            _image?.Dispose();
            _image = image;
            _grid = grid;
            _dirty |= !cacheable;
        }
    }

    /// <summary>Marks the cached image stale.</summary>
    /// <param name="sender">The invalidated visual.</param>
    /// <param name="e">The event data.</param>
    private void OnInvalidated(object? sender, EventArgs e)
    {
        lock (_gate)
        {
            _dirty = true;
        }
    }

    /// <summary>Describes the pixel grid of a cached image.</summary>
    /// <param name="Left">The first pixel column in cache space.</param>
    /// <param name="Top">The first pixel row in cache space.</param>
    /// <param name="Width">The width in pixels.</param>
    /// <param name="Height">The height in pixels.</param>
    /// <param name="ScaleX">The horizontal pixels per local unit.</param>
    /// <param name="ScaleY">The vertical pixels per local unit.</param>
    internal readonly record struct Grid(int Left, int Top, int Width, int Height, double ScaleX, double ScaleY);
}
