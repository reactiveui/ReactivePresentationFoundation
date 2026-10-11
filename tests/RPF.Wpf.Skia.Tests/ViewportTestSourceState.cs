// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Owns one current test image without holding its source or visual tree alive.</summary>
/// <param name="released">The released.</param>
/// <param name="retired">The retired.</param>
internal sealed class ViewportTestSourceState(Action released, Action retired) : IDisposable
{
    /// <summary>Stores current for the retained viewport.</summary>
    private ViewportTestLease? _current;

    /// <inheritdoc/>
    public void Dispose()
    {
        _current?.Dispose();
        _current = null;
    }

    /// <summary>Returns an independently retained current image.</summary>
    /// <param name="snapshot">The snapshot.</param>
    /// <returns>An independent image wrapper.</returns>
    internal IViewportFrameLease Acquire(ViewportSceneSnapshot snapshot)
    {
        _current ??= new(new(snapshot.PixelWidth, snapshot.PixelHeight, released));
        return _current.Retain();
    }

    /// <summary>Releases the actual pinned current image after source retirement.</summary>
    /// <param name="sender">The retiring source.</param>
    /// <param name="args">The source target identity.</param>
    internal void OnTargetRetired(object? sender, ViewportSceneSource.TargetRetiredEventArgs args)
    {
        Dispose();
        retired();
    }
}
