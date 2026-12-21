// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace RPF.Wpf.Skia;

/// <summary>Keeps the rendering contours and native paths of geometries between frames.</summary>
public sealed partial class SkiaVisualRenderer
{
    /// <summary>The kept paths of each drawn geometry whose changes can be observed, for the lifetime of the geometry.</summary>
    private static readonly ConditionalWeakTable<Geometry, GeometryPathCache> GeometryPathCaches = [];

    /// <summary>Gets the kept rendering paths of a geometry, building them on the first use and after a change.</summary>
    /// <param name="geometry">The drawn geometry.</param>
    /// <returns>The kept paths, or null when the geometry can change without notice and is rebuilt for each drawing.</returns>
    /// <remarks>
    /// A frozen geometry cannot change, and an unfrozen path, line, rectangle or ellipse raises <see cref="Freezable.Changed"/> for every change.
    /// The contents of an unfrozen stream geometry, alone or inside a group, change without that notification, so those are not kept.
    /// </remarks>
    private static GeometryPaths? GetKeptGeometryPaths(Geometry geometry) =>
        geometry.IsFrozen || geometry is PathGeometry or LineGeometry or RectangleGeometry or EllipseGeometry
            ? GeometryPathCaches.GetValue(geometry, static source => new(source)).Get()
            : null;

    /// <summary>The kept paths of one geometry, replaced when an unfrozen geometry changes.</summary>
    private sealed class GeometryPathCache
    {
        /// <summary>The geometry whose paths are kept.</summary>
        private readonly Geometry _geometry;

        /// <summary>The current paths, or null when they are to be built.</summary>
        private GeometryPaths? _current;

        /// <summary>Initializes a new instance of the <see cref="GeometryPathCache"/> class.</summary>
        /// <param name="geometry">The geometry whose paths are kept.</param>
        internal GeometryPathCache(Geometry geometry)
        {
            _geometry = geometry;
            if (!geometry.IsFrozen)
            {
                geometry.Changed += OnGeometryChanged;
            }
        }

        /// <summary>Gets the current paths, building them when the geometry changed or became frozen since they were built.</summary>
        /// <returns>The current paths.</returns>
        internal GeometryPaths Get()
        {
            var current = Volatile.Read(ref _current);
            var frozen = _geometry.IsFrozen;
            if (current is not null && current.IsFrozen == frozen)
            {
                return current;
            }

            // Paths built while the geometry was mutable may hold contours owned by its thread, so a frozen geometry, which other
            // threads draw, is given new paths without disposing the old ones.
            var built = new GeometryPaths(_geometry, frozen);
            var published = Interlocked.CompareExchange(ref _current, built, current);
            if (ReferenceEquals(published, current))
            {
                return built;
            }

            built.Dispose();
            return published!;
        }

        /// <summary>Drops the paths of a changed geometry.</summary>
        /// <param name="sender">The changed graph.</param>
        /// <param name="args">The event data.</param>
        private void OnGeometryChanged(object? sender, EventArgs args)
        {
            var previous = Interlocked.Exchange(ref _current, null);

            // A mutable geometry is drawn only on its own thread, which is raising this change, so its old paths are no longer read.
            // The paths of a geometry that has just been frozen may already be read by another thread; they are released when collected.
            if (!_geometry.IsFrozen)
            {
                previous?.Dispose();
            }
        }
    }

    /// <summary>The rendering contours of one geometry state, with its fill and stroke paths built on first use.</summary>
    private sealed class GeometryPaths : IDisposable
    {
        /// <summary>The fill path, or null until it is first used.</summary>
        private SKPath? _fill;

        /// <summary>The stroke path, or null until it is first used.</summary>
        private SKPath? _stroke;

        /// <summary>Initializes a new instance of the <see cref="GeometryPaths"/> class.</summary>
        /// <param name="geometry">The geometry.</param>
        /// <param name="frozen">Whether the geometry is frozen, so that its contours are frozen for readers on other threads.</param>
        internal GeometryPaths(Geometry geometry, bool frozen)
        {
            var path = GetRenderingPathGeometry(geometry);
            if (frozen && !path.IsFrozen)
            {
                path.Freeze();
            }

            Path = path;
            Bounds = path.Bounds;
            IsFrozen = frozen;
        }

        /// <summary>Gets the rendering contours.</summary>
        internal PathGeometry Path { get; }

        /// <summary>Gets the bounds of the rendering contours.</summary>
        internal Rect Bounds { get; }

        /// <summary>Gets a value indicating whether the geometry was frozen when these paths were built.</summary>
        internal bool IsFrozen { get; }

        /// <summary>Gets the path of the filled figures.</summary>
        internal SKPath Fill => Volatile.Read(ref _fill) ?? Publish(ref _fill, CreateGeometryPath(Path, filledFiguresOnly: true));

        /// <summary>Gets the path of every figure, as stroked.</summary>
        internal SKPath Stroke => Volatile.Read(ref _stroke) ?? Publish(ref _stroke, CreateGeometryPath(Path, filledFiguresOnly: false));

        /// <inheritdoc/>
        public void Dispose()
        {
            Interlocked.Exchange(ref _fill, null)?.Dispose();
            Interlocked.Exchange(ref _stroke, null)?.Dispose();
        }

        /// <summary>Publishes a built path unless another thread published one first.</summary>
        /// <param name="slot">The path slot.</param>
        /// <param name="built">The built path.</param>
        /// <returns>The published path.</returns>
        private static SKPath Publish(ref SKPath? slot, SKPath built)
        {
            if (Interlocked.CompareExchange(ref slot, built, null) is not { } published)
            {
                return built;
            }

            built.Dispose();
            return published;
        }
    }
}
