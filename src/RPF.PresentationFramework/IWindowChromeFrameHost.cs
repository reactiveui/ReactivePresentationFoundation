// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Tells the framework how thick the frame of the system is that a host keeps on the edges of <c>WindowChrome.NonClientFrameEdges</c>. This interface is an RPF addition to WPF.</summary>
public interface IWindowChromeFrameHost
{
    /// <summary>
    /// Gets the thickness of the sizing border of the system that the host keeps on the edges named by <c>NonClientFrameEdges</c>, in device-independent units. The root element of the template
    /// moves outwards by it on each flagged edge.
    /// </summary>
    /// <returns>The thickness; empty when the host keeps no border.</returns>
    Thickness GetNonClientFrameBorder();
}
