// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Windows.Media.Media3D;

namespace RPF.Platform.Rust;

/// <summary>Retires retained viewport targets when a native host closes while its managed window remains alive.</summary>
internal static class ViewportTargetRetirement
{
    /// <summary>Retires every actual three-dimensional viewport in the closing visual tree.</summary>
    /// <param name="root">The root.</param>
    internal static void Retire(DependencyObject root)
    {
        root.VerifyAccess();
        var pending = new Stack<DependencyObject>();
        var viewports = new List<Viewport3DVisual>();
        pending.Push(root);
        while (pending.Count != 0)
        {
            var visual = pending.Pop();
            if (visual is Viewport3DVisual viewport)
            {
                viewports.Add(viewport);
                continue;
            }

            for (var index = VisualTreeHelper.GetChildrenCount(visual) - 1; index >= 0; index--)
            {
                pending.Push(VisualTreeHelper.GetChild(visual, index));
            }
        }

        ExceptionDispatchInfo? failure = null;
        foreach (var viewport in viewports)
        {
            try
            {
                ViewportRendering.RetireTarget(viewport);
            }
            catch (Exception error)
            {
                failure ??= ExceptionDispatchInfo.Capture(error);
            }
        }

        failure?.Throw();
    }
}
