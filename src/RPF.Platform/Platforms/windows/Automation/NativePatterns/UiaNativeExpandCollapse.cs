// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>A managed <see cref="IExpandCollapseProvider"/> over a native <c>IExpandCollapseProvider</c>.</summary>
/// <param name="pattern">The native pattern.</param>
internal sealed class UiaNativeExpandCollapse(UiaNativePattern pattern) : IExpandCollapseProvider
{
    /// <summary>The slot of <c>IExpandCollapseProvider::Expand</c>.</summary>
    private const int ExpandSlot = 3;

    /// <summary>The slot of <c>IExpandCollapseProvider::Collapse</c>.</summary>
    private const int CollapseSlot = 4;

    /// <summary>The slot of <c>IExpandCollapseProvider::get_ExpandCollapseState</c>.</summary>
    private const int StateSlot = 5;

    /// <inheritdoc/>
    public ExpandCollapseState ExpandCollapseState => (ExpandCollapseState)pattern.GetInt(StateSlot);

    /// <inheritdoc/>
    public void Expand() => pattern.Call(ExpandSlot);

    /// <inheritdoc/>
    public void Collapse() => pattern.Call(CollapseSlot);
}
