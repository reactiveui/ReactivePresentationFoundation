// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>A managed <see cref="IDockProvider"/> over a native <c>IDockProvider</c>.</summary>
/// <param name="pattern">The native pattern.</param>
internal sealed class UiaNativeDock(UiaNativePattern pattern) : IDockProvider
{
    /// <summary>The slot of <c>IDockProvider::SetDockPosition</c>.</summary>
    private const int SetSlot = 3;

    /// <summary>The slot of <c>IDockProvider::get_DockPosition</c>.</summary>
    private const int PositionSlot = 4;

    /// <inheritdoc/>
    public DockPosition DockPosition => (DockPosition)pattern.GetInt(PositionSlot);

    /// <inheritdoc/>
    public void SetDockPosition(DockPosition dockPosition) => pattern.CallInt(SetSlot, (int)dockPosition);
}
