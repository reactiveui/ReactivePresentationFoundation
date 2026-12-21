// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace RPF.Wpf.Skia;

/// <summary>Keeps the paints of frozen gradient brushes between frames.</summary>
internal static partial class SkiaBrushPaintFactory
{
    /// <summary>The kept paints of each frozen gradient brush, for the lifetime of the brush.</summary>
    private static readonly ConditionalWeakTable<GradientBrush, KeptGradient> KeptGradients = [];

    /// <summary>Gets the kept paint of a frozen gradient brush for the painted bounds, building it on the first use.</summary>
    /// <param name="brush">The frozen gradient brush.</param>
    /// <param name="bounds">The painted bounds.</param>
    /// <returns>The shared paint, which a caller must not change or dispose.</returns>
    private static SKPaint GetKeptGradientPaint(GradientBrush brush, Rect bounds)
    {
        // Bounds only place a gradient whose points or relative transform are relative to them.
        var key = brush.MappingMode == BrushMappingMode.RelativeToBoundingBox || brush.RelativeTransform?.Value.IsIdentity == false
            ? bounds
            : Rect.Empty;
        return KeptGradients.GetValue(brush, static _ => new()).GetPaint(brush, bounds, key, SkiaHintState.Antialias);
    }

    /// <summary>The paints of one frozen gradient brush for the few bounds it was drawn at most recently.</summary>
    /// <remarks>A paint dropped for a newer one is not disposed, since another thread may still be drawing with it; it is released when it is collected.</remarks>
    private sealed class KeptGradient
    {
        /// <summary>The number of paints one brush keeps.</summary>
        private const int Capacity = 4;

        /// <summary>The kept paints.</summary>
        private readonly Entry[] _entries = new Entry[Capacity];

        /// <summary>Guards the entries.</summary>
        private readonly Lock _gate = new();

        /// <summary>The index of the entry the next new paint replaces.</summary>
        private int _next;

        /// <summary>Gets the paint for a key, building it from the brush when it is not kept.</summary>
        /// <param name="brush">The frozen brush.</param>
        /// <param name="bounds">The painted bounds.</param>
        /// <param name="key">The bounds the paint depends on, or an empty rectangle when it does not depend on them.</param>
        /// <param name="antialias">Whether the paint smooths edges.</param>
        /// <returns>The shared paint.</returns>
        internal SKPaint GetPaint(GradientBrush brush, Rect bounds, Rect key, bool antialias)
        {
            lock (_gate)
            {
                for (var index = 0; index < _entries.Length; index++)
                {
                    if (_entries[index] is { } entry && entry.Antialias == antialias && entry.Key.Equals(key))
                    {
                        return entry.Paint;
                    }
                }
            }

            var paint = Create(brush, bounds);
            lock (_gate)
            {
                for (var index = 0; index < _entries.Length; index++)
                {
                    if (_entries[index] is { } entry && entry.Antialias == antialias && entry.Key.Equals(key))
                    {
                        paint.Dispose();
                        return entry.Paint;
                    }
                }

                _entries[_next] = new(key, antialias, paint);
                _next = (_next + 1) % Capacity;
                return paint;
            }
        }

        /// <summary>One kept paint and the values it was built for.</summary>
        /// <param name="Key">The bounds the paint depends on.</param>
        /// <param name="Antialias">Whether the paint smooths edges.</param>
        /// <param name="Paint">The shared paint.</param>
        private sealed record Entry(Rect Key, bool Antialias, SKPaint Paint);
    }
}
