// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Wpf.Skia;

/// <summary>Tracks weak sources observed within one root render, with explicit nested restoration.</summary>
/// <param name="root">The root that owns this scope and reuses it for its next render once it completes.</param>
internal sealed class ViewportRenderScope(ViewportRenderRoot root)
{
    /// <summary>Gets the renderer owning this scope.</summary>
    internal SkiaVisualRenderer? Renderer { get; private set; }

    /// <summary>Gets the weak root lifetime state.</summary>
    internal ViewportRenderRoot Root { get; } = root;

    /// <summary>Gets the root render generation.</summary>
    internal ulong Revision { get; private set; }

    /// <summary>Gets the previous thread's nested render scope.</summary>
    internal ViewportRenderScope? Parent { get; private set; }

    /// <summary>Gets source identities without holding a visual/source tree alive, or null when the render painted no source.</summary>
    internal Dictionary<ulong, WeakReference<ViewportSceneSource>>? Sources { get; private set; }

    /// <summary>Starts a render with this scope.</summary>
    /// <param name="renderer">The renderer.</param>
    /// <param name="revision">The root render generation.</param>
    /// <param name="parent">The previous thread's nested render scope.</param>
    internal void Begin(SkiaVisualRenderer renderer, ulong revision, ViewportRenderScope? parent)
    {
        Renderer = renderer;
        Revision = revision;
        Parent = parent;
    }

    /// <summary>Records a painted source.</summary>
    /// <param name="id">The source identity.</param>
    /// <param name="source">The weak source.</param>
    internal void Add(ulong id, WeakReference<ViewportSceneSource> source) => _ = (Sources ??= []).TryAdd(id, source);

    /// <summary>Ends the render, leaving the sources, which the root has taken or copied, to the root.</summary>
    internal void End()
    {
        Renderer = null;
        Parent = null;
        Sources = null;
    }
}
