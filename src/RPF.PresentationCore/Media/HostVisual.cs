// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Hosts content that a visual target renders. The content is rendered outside this visual tree, so hit tests do not reach it.</summary>
public class HostVisual : ContainerVisual
{
    /// <summary>Hit tests a geometry against the host. The host's content is rendered elsewhere, so the host never reports a hit.</summary>
    /// <param name="hitTestParameters">The geometry parameters.</param>
    /// <returns>Always null.</returns>
#nullable disable annotations
    protected override GeometryHitTestResult HitTestCore(GeometryHitTestParameters hitTestParameters)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(hitTestParameters);
        return null;
    }

    /// <summary>Hit tests a point against the host. The host's content is rendered elsewhere, so the host never reports a hit.</summary>
    /// <param name="hitTestParameters">The point parameters.</param>
    /// <returns>Always null.</returns>
#nullable disable annotations
    protected override HitTestResult HitTestCore(PointHitTestParameters hitTestParameters)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(hitTestParameters);
        return null;
    }
}
