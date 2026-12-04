// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Tests;

/// <summary>An <see cref="IActiveXControlOwner"/> that keeps the state the site reports to a host.</summary>
internal sealed class FakeActiveXOwner : IActiveXControlOwner
{
    /// <summary>Gets or sets the position of the control.</summary>
    public ActiveXBounds Bounds { get; set; }

    /// <summary>Gets or sets the state of the activation.</summary>
    public ActiveXHostState State { get; set; }

    /// <summary>Gets or sets the parent window.</summary>
    internal nint Parent { get; set; }

    /// <summary>Gets or sets the window of the control.</summary>
    internal nint Window { get; set; }

    /// <summary>Gets the windows that were attached, in order.</summary>
    internal List<nint> Attached { get; } = [];

    /// <inheritdoc/>
    nint IActiveXControlOwner.ParentHandle => Parent;

    /// <inheritdoc/>
    nint IActiveXControlOwner.ControlHandle => Window;

    /// <inheritdoc/>
    public void AttachWindow(nint window)
    {
        Window = window;
        Attached.Add(window);
    }
}
