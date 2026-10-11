// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/WindowChromeWorker.cs (_FixupTemplateIssues).
namespace System.Windows.Shell;

/// <summary>Works out how far the root element of the template of a window with a <see cref="WindowChrome"/> moves, so that layout coordinates stay window coordinates.</summary>
internal static class WindowChromeTemplateFixup
{
    /// <summary>Gets the margin of the root element: the border that the host keeps on a flagged edge, as a negative margin that moves the element over it.</summary>
    /// <param name="edges">The edges of the chrome that keep the frame of the system.</param>
    /// <param name="border">The thickness of the frame that the host keeps on a flagged edge.</param>
    /// <returns>The margin; empty when no edge is flagged.</returns>
    internal static Thickness Margin(NonClientFrameEdges edges, Thickness border)
    {
        var left = (edges & NonClientFrameEdges.Left) != 0 ? -border.Left : 0;
        var top = (edges & NonClientFrameEdges.Top) != 0 ? -border.Top : 0;
        var right = (edges & NonClientFrameEdges.Right) != 0 ? -border.Right : 0;
        var bottom = (edges & NonClientFrameEdges.Bottom) != 0 ? -border.Bottom : 0;
        return new(left, top, right, bottom);
    }
}
