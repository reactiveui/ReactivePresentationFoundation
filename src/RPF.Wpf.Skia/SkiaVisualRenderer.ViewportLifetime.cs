// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows.Threading;
using RPF.Presentation;

namespace RPF.Wpf.Skia;

/// <summary>Tracks root render closures independently, including nested rendering of other windows.</summary>
public sealed partial class SkiaVisualRenderer
{
    /// <summary>Keeps each weak-reference wrapper alive while its weak source key lives, independently of collected render roots.</summary>
    private static readonly ConditionalWeakTable<ViewportSceneSource, WeakReference<ViewportSceneSource>> SourceReferences = new();

    /// <summary>Stores viewport scope for the retained viewport.</summary>
    [ThreadStatic]
    private static ViewportRenderScope? _viewportScope;

    /// <summary>Stores viewport roots for the retained viewport.</summary>
    private readonly ConditionalWeakTable<Visual, ViewportRenderRoot> _viewportRoots = new();

    /// <summary>Restores the parent scope before retiring omitted root sources.</summary>
    /// <param name="scope">The scope.</param>
    private static void CompleteViewportRender(ViewportRenderScope scope)
    {
        _viewportScope = scope.Parent;
        try
        {
            scope.Root.Complete(scope);
        }
        finally
        {
            scope.Root.Release(scope);
        }
    }

    /// <summary>Pushes an independent weak root lifetime scope for this renderer.</summary>
    /// <param name="root">The root.</param>
    /// <returns>The operation result.</returns>
    private ViewportRenderScope BeginViewportRender(Visual root)
    {
        var state = _viewportRoots.GetValue(root, static _ => new(Dispatcher.CurrentDispatcher));
        var scope = state.Begin(this, _viewportScope);
        _viewportScope = scope;
        return scope;
    }

    /// <summary>Records a painted source weakly in the active root scope.</summary>
    /// <param name="source">The source.</param>
    private void ObserveViewportSource(ViewportSceneSource source)
    {
        if (_viewportScope is not { } scope || !ReferenceEquals(scope.Renderer, this))
        {
            return;
        }

        scope.Add(source.SourceId, SourceReferences.GetValue(source, static target => new(target)));
    }
}
