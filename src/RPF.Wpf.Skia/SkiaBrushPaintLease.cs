// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>A paint for a brush that is owned by the lease, rented from a renderer's pool, or shared with the tile cache.</summary>
/// <param name="Paint">The paint; a shared paint must only be read, so a caller that changes the paint asks for an owned or rented one.</param>
/// <param name="Owned">Whether disposing the lease disposes the paint.</param>
internal readonly record struct SkiaBrushPaintLease(SKPaint Paint, bool Owned) : IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="SkiaBrushPaintLease"/> struct for a paint rented from a pool.</summary>
    /// <param name="paint">The rented paint, which the caller may change until the lease is disposed.</param>
    /// <param name="pool">The pool that takes the paint back.</param>
    internal SkiaBrushPaintLease(SKPaint paint, SkiaPaintPool pool)
        : this(paint, false) => Pool = pool;

    /// <summary>Gets the pool that takes a rented paint back, or null for an owned or shared paint.</summary>
    internal SkiaPaintPool? Pool { get; }

    /// <summary>Returns a rented paint to its pool, disposes an owned paint, and does nothing for a shared paint.</summary>
    public void Dispose()
    {
        if (Pool is { } pool)
        {
            pool.Return(Paint);
        }
        else if (Owned)
        {
            Paint.Dispose();
        }
    }
}
