// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>A paint for a brush that is either owned by the lease or shared with the tile cache.</summary>
/// <param name="Paint">The paint; a shared paint must only be read, so a caller that changes the paint asks for an owned one.</param>
/// <param name="Owned">Whether disposing the lease disposes the paint.</param>
internal readonly record struct SkiaBrushPaintLease(SKPaint Paint, bool Owned) : IDisposable
{
    /// <summary>Disposes the paint when the lease owns it, and does nothing for a shared paint.</summary>
    public void Dispose()
    {
        if (Owned)
        {
            Paint.Dispose();
        }
    }
}
