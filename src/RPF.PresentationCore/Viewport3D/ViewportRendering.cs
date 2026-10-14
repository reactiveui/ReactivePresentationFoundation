// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace RPF.Presentation;

/// <summary>Provides concrete native-target lifetime hooks for desktop hosts.</summary>
public static class ViewportRendering
{
    /// <summary>Retires native scene/target leases when a viewport is hidden or its host shuts down.</summary>
    /// <param name="viewport">The viewport whose native target must be retired.</param>
    public static void RetireTarget(Viewport3DVisual viewport)
    {
        ArgumentNullException.ThrowIfNull(viewport);
        viewport.SceneSource.RetireTarget();
    }

    /// <summary>Retires a prepared source omitted from a completed root render without detaching visual ownership.</summary>
    /// <param name="source">The owner-thread source whose target is no longer painted.</param>
    public static void RetireTarget(ViewportSceneSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        source.RetireTarget();
    }
}
