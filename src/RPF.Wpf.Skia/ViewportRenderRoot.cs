// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Windows.Threading;
using RPF.Presentation;

namespace RPF.Wpf.Skia;

/// <summary>Retains only weak painted sources and retires omitted targets after each real root closure.</summary>
/// <param name="dispatcher">The dispatcher.</param>
internal sealed class ViewportRenderRoot(Dispatcher dispatcher)
{
    /// <summary>Stores pending for the retained viewport.</summary>
    private readonly Dictionary<ulong, WeakReference<ViewportSceneSource>> _pending = [];

    /// <summary>Stores sources for the retained viewport.</summary>
    private Dictionary<ulong, WeakReference<ViewportSceneSource>> _sources = [];

    /// <summary>Stores revision for the retained viewport.</summary>
    private ulong _revision;

    /// <summary>The completed scope that the next render of this root reuses, or null.</summary>
    private ViewportRenderScope? _spareScope;

    /// <summary>Finalizes an instance of the <see cref="ViewportRenderRoot"/> class.</summary>
    ~ViewportRenderRoot()
    {
        var sources = SnapshotSources();
        try
        {
            _ = dispatcher.BeginInvoke(() => RetireCollectedRoot(sources));
        }
        catch (InvalidOperationException)
        {
            // The native provider observes dispatcher shutdown and performs its own retirement.
        }
    }

    /// <summary>Begins one owner-thread root generation.</summary>
    /// <param name="renderer">The renderer.</param>
    /// <param name="parent">The previous thread's nested render scope.</param>
    /// <returns>The scope of the generation, reused from the last completed render when there is one.</returns>
    internal ViewportRenderScope Begin(SkiaVisualRenderer renderer, ViewportRenderScope? parent)
    {
        _revision = checked(_revision + 1);
        var scope = _spareScope ?? new(this);
        _spareScope = null;
        scope.Begin(renderer, _revision, parent);
        return scope;
    }

    /// <summary>Keeps a completed scope for the next render of this root.</summary>
    /// <param name="scope">The completed scope, which is no longer used.</param>
    internal void Release(ViewportRenderScope scope)
    {
        scope.End();
        _spareScope = scope;
    }

    /// <summary>Completes one root generation while preserving newer reentrant observations.</summary>
    /// <param name="scope">The scope.</param>
    internal void Complete(ViewportRenderScope scope)
    {
        if (scope.Revision != _revision)
        {
            if (scope.Sources is { } observed)
            {
                foreach (var source in observed)
                {
                    _ = _sources.TryAdd(source.Key, source.Value);
                }
            }

            return;
        }

        // A render that painted no source after renders that painted none has nothing to retire.
        if (scope.Sources is null && _sources.Count == 0 && _pending.Count == 0)
        {
            return;
        }

        RetireOmittedSources(scope, PrepareRetirement(scope));
    }

    /// <summary>Retires surviving weak sources on the original root-owner dispatcher.</summary>
    /// <param name="sources">The sources.</param>
    private static void RetireCollectedRoot(WeakReference<ViewportSceneSource>[] sources)
    {
        ExceptionDispatchInfo? failure = null;
        foreach (var weak in sources)
        {
            if (!weak.TryGetTarget(out var source))
            {
                continue;
            }

            try
            {
                ViewportRendering.RetireTarget(source);
            }
            catch (Exception error)
            {
                failure ??= ExceptionDispatchInfo.Capture(error);
            }
        }

        failure?.Throw();
    }

    /// <summary>Captures weak source references without keeping a collected render root alive.</summary>
    /// <returns>The current and deferred weak references.</returns>
    private WeakReference<ViewportSceneSource>[] SnapshotSources()
    {
        var sources = new WeakReference<ViewportSceneSource>[checked(_sources.Count + _pending.Count)];
        _sources.Values.CopyTo(sources, 0);
        _pending.Values.CopyTo(sources, _sources.Count);
        return sources;
    }

    /// <summary>Completes omitted-target retirement until a reentrant render publishes a newer root generation.</summary>
    /// <param name="scope">The completed root scope.</param>
    /// <param name="previous">The prior observations and deferred omissions.</param>
    private void RetireOmittedSources(ViewportRenderScope scope, Dictionary<ulong, WeakReference<ViewportSceneSource>> previous)
    {
        ExceptionDispatchInfo? failure = null;
        foreach (var source in previous)
        {
            if (scope.Revision != _revision)
            {
                break;
            }

            if (_sources.ContainsKey(source.Key) || !source.Value.TryGetTarget(out var target))
            {
                _ = _pending.Remove(source.Key);
                continue;
            }

            _ = _pending.Remove(source.Key);

            try
            {
                ViewportRendering.RetireTarget(target);
            }
            catch (Exception error)
            {
                failure ??= ExceptionDispatchInfo.Capture(error);
            }
        }

        failure?.Throw();
    }

    /// <summary>Publishes the new root observations before any reentrant retirement callback.</summary>
    /// <param name="scope">The scope.</param>
    /// <returns>The operation result.</returns>
    private Dictionary<ulong, WeakReference<ViewportSceneSource>> PrepareRetirement(ViewportRenderScope scope)
    {
        var previous = _sources;
        foreach (var pending in _pending)
        {
            _ = previous.TryAdd(pending.Key, pending.Value);
        }

        _pending.Clear();
        _sources = scope.Sources ?? [];
        foreach (var source in previous)
        {
            if (!_sources.ContainsKey(source.Key))
            {
                _pending.Add(source.Key, source.Value);
            }
        }

        return previous;
    }
}
