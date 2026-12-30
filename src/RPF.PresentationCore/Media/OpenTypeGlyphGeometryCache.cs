// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace System.Windows.Media;

/// <summary>Keeps the frozen outline geometry of the glyphs of one face that were drawn recently, so that drawing a glyph again does not decode it again.</summary>
/// <remarks>
/// The cache belongs to the <see cref="OpenTypeFontData"/> of the face and lives as long as it does; a face that is read again from a
/// changed file gets new data and an empty cache. The geometries are frozen and immutable, so they are shared between threads. The
/// entries are kept in two generations of at most <see cref="GenerationCapacity"/> entries each: a lookup that finds an entry of the
/// older generation moves it to the current one, and a full current generation replaces the older one, whose storage is reused. The cache
/// therefore holds at most twice the capacity and keeps the glyphs that were used since the last replacement. All members are thread safe.
/// </remarks>
internal sealed class OpenTypeGlyphGeometryCache
{
    /// <summary>The number of geometries of one generation.</summary>
    internal const int GenerationCapacity = 512;

    /// <summary>The lock that protects both generations.</summary>
    private readonly Lock _gate = new();

    /// <summary>The geometries that were used since the last replacement of the generations, created on the first use.</summary>
    private Dictionary<Key, StreamGeometry>? _current;

    /// <summary>The geometries of the generation before, or null before the first replacement.</summary>
    private Dictionary<Key, StreamGeometry>? _previous;

    /// <summary>Gets the number of retained geometries.</summary>
    internal int Count
    {
        get
        {
            lock (_gate)
            {
                return (_current?.Count ?? 0) + (_previous?.Count ?? 0);
            }
        }
    }

    /// <summary>Finds the geometry of a glyph at a size.</summary>
    /// <param name="glyphId">The glyph index.</param>
    /// <param name="renderingEmSize">The single-precision rendering size.</param>
    /// <param name="italicSimulation">Whether the outline is sheared.</param>
    /// <param name="rounded">Whether an installed instance uses integer design coordinates.</param>
    /// <param name="geometry">The frozen geometry, when it is retained.</param>
    /// <returns><see langword="true"/> when the geometry was found.</returns>
    internal bool TryGet(int glyphId, float renderingEmSize, bool italicSimulation, [NotNullWhen(true)] out StreamGeometry? geometry, bool rounded = false)
    {
        var key = new Key(glyphId, BitConverter.SingleToInt32Bits(renderingEmSize), italicSimulation, rounded);
        lock (_gate)
        {
            if (_current is { } current && current.TryGetValue(key, out geometry))
            {
                return true;
            }

            if (_previous is { } previous && previous.Remove(key, out geometry))
            {
                Store(key, geometry);
                return true;
            }
        }

        geometry = null;
        return false;
    }

    /// <summary>Retains the geometry of a glyph at a size.</summary>
    /// <param name="glyphId">The glyph index.</param>
    /// <param name="renderingEmSize">The single-precision rendering size.</param>
    /// <param name="italicSimulation">Whether the outline is sheared.</param>
    /// <param name="rounded">Whether an installed instance uses integer design coordinates.</param>
    /// <param name="geometry">The frozen geometry.</param>
    /// <returns>The geometry to use: one that another thread retained for the same glyph first, or <paramref name="geometry"/>.</returns>
    internal StreamGeometry Add(int glyphId, float renderingEmSize, bool italicSimulation, StreamGeometry geometry, bool rounded = false)
    {
        ArgumentNullException.ThrowIfNull(geometry);
        var key = new Key(glyphId, BitConverter.SingleToInt32Bits(renderingEmSize), italicSimulation, rounded);
        lock (_gate)
        {
            if (_current is { } current && current.TryGetValue(key, out var existing))
            {
                return existing;
            }

            if (_previous is { } previous && previous.Remove(key, out existing))
            {
                Store(key, existing);
                return existing;
            }

            Store(key, geometry);
            return geometry;
        }
    }

    /// <summary>Adds an entry to the current generation while the caller holds the lock, replacing the older generation when it is full.</summary>
    /// <param name="key">The key, which the current generation does not hold.</param>
    /// <param name="geometry">The geometry.</param>
    private void Store(Key key, StreamGeometry geometry)
    {
        var current = _current ??= [];
        if (current.Count >= GenerationCapacity)
        {
            // The older generation is dropped and its storage becomes the new current generation.
            var reused = _previous;
            _previous = current;
            if (reused is null)
            {
                current = [with(GenerationCapacity)];
            }
            else
            {
                reused.Clear();
                current = reused;
            }

            _current = current;
        }

        current.Add(key, geometry);
    }

    /// <summary>The identity of a geometry: the glyph, the bits of the single-precision size and the simulation.</summary>
    /// <param name="GlyphId">The glyph index.</param>
    /// <param name="SizeBits">The bits of the single-precision rendering size.</param>
    /// <param name="ItalicSimulation">Whether the outline is sheared.</param>
    /// <param name="Rounded">Whether the instanced outline uses integer design coordinates.</param>
    private readonly record struct Key(int GlyphId, int SizeBits, bool ItalicSimulation, bool Rounded);
}
