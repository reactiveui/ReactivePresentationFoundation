// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Renders a visual tree into a host visual, so the content can be presented inside another visual tree.</summary>
public class VisualTarget : CompositionTarget
{
    /// <summary>The host visual that presents this target's content.</summary>
    private readonly HostVisual _hostVisual;

    /// <summary>Initializes a new instance of the <see cref="VisualTarget"/> class that presents its content in a host visual.</summary>
    /// <param name="hostVisual">The host visual that presents the content.</param>
    public VisualTarget(HostVisual hostVisual)
    {
        ArgumentNullException.ThrowIfNull(hostVisual);
        _hostVisual = hostVisual;
    }

    /// <summary>Gets the host visual that presents this target's content.</summary>
    internal HostVisual Host => _hostVisual;

    /// <summary>Releases the target and detaches its root visual.</summary>
    public override void Dispose()
    {
        RootVisual = null;
        base.Dispose();
        GC.SuppressFinalize(this);
    }
}
