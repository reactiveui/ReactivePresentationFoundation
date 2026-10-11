// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Wpf.Skia;

/// <summary>Tracks weak sources observed within one root render, with explicit nested restoration.</summary>
/// <param name="renderer">The renderer.</param>
/// <param name="root">The root.</param>
/// <param name="revision">The revision.</param>
/// <param name="parent">The parent.</param>
internal sealed class ViewportRenderScope(SkiaVisualRenderer renderer, ViewportRenderRoot root, ulong revision, ViewportRenderScope? parent)
{
    /// <summary>Gets the renderer owning this scope.</summary>
    internal SkiaVisualRenderer Renderer { get; } = renderer;

    /// <summary>Gets the weak root lifetime state.</summary>
    internal ViewportRenderRoot Root { get; } = root;

    /// <summary>Gets the root render generation.</summary>
    internal ulong Revision { get; } = revision;

    /// <summary>Gets the previous thread's nested render scope.</summary>
    internal ViewportRenderScope? Parent { get; } = parent;

    /// <summary>Gets source identities without holding a visual/source tree alive.</summary>
    internal Dictionary<ulong, WeakReference<ViewportSceneSource>> Sources { get; } = [];
}
