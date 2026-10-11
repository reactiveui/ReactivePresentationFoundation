// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Keeps a few reset paints of one renderer for solid fills and strokes, so that a steady-state frame creates no native paint per draw.</summary>
/// <remarks>
/// The pool owns the paints it keeps. A rented paint belongs to its lease until it is returned. It is reset on return, so a kept paint holds no
/// shader or other native reference, and a paint that finds no free slot is disposed.
/// </remarks>
internal sealed class SkiaPaintPool
{
    /// <summary>The number of paints kept; draws that hold more paints at once create and dispose the extra ones.</summary>
    private const int Capacity = 8;

    /// <summary>The idle paints.</summary>
    private readonly SkiaSpareSlots<SKPaint> _paints = new(Capacity);

    /// <summary>Rents a paint that has the default settings.</summary>
    /// <returns>The paint, which the caller returns with <see cref="Return"/>.</returns>
    internal SKPaint Rent() => _paints.Take() ?? new();

    /// <summary>Resets a rented paint and keeps it for the next draw, or disposes it when every slot is taken.</summary>
    /// <param name="paint">The paint returned by <see cref="Rent"/>.</param>
    internal void Return(SKPaint paint)
    {
        paint.Reset();
        if (!_paints.Keep(paint))
        {
            paint.Dispose();
        }
    }
}
