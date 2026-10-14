// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using RPF.Presentation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Records real source retirement and actual pinned image disposal without a native renderer.</summary>
internal sealed class ViewportTestProvider : IViewportFrameProvider
{
    /// <summary>Stores states for the retained viewport.</summary>
    private readonly ConditionalWeakTable<ViewportSceneSource, ViewportTestSourceState> _states = new();

    /// <summary>Stores released for the retained viewport.</summary>
    private int _released;

    /// <summary>Stores retired for the retained viewport.</summary>
    private int _retired;

    /// <summary>Gets actually freed independent image allocations.</summary>
    internal int Released => Volatile.Read(ref _released);

    /// <summary>Gets delivered source retirement notifications.</summary>
    internal int Retired => Volatile.Read(ref _retired);

    /// <inheritdoc/>
    public IViewportFrameLease? AcquireFrame(ViewportSceneSource source, double dpiScaleX, double dpiScaleY)
    {
        var snapshot = source.Prepare(dpiScaleX, dpiScaleY);
        return snapshot is null ? null : _states.GetValue(source, Register).Acquire(snapshot);
    }

    /// <summary>Creates a weak source state and observes actual target retirement.</summary>
    /// <param name="source">The source.</param>
    /// <returns>The operation result.</returns>
    private ViewportTestSourceState Register(ViewportSceneSource source)
    {
        var state = new ViewportTestSourceState(() => Interlocked.Increment(ref _released), () => Interlocked.Increment(ref _retired));
        source.TargetRetired += state.OnTargetRetired;
        return state;
    }
}
