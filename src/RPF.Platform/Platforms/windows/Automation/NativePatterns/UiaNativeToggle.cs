// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>A managed <see cref="IToggleProvider"/> over a native <c>IToggleProvider</c>.</summary>
/// <param name="pattern">The native pattern.</param>
internal sealed class UiaNativeToggle(UiaNativePattern pattern) : IToggleProvider
{
    /// <summary>The slot of <c>IToggleProvider::Toggle</c>.</summary>
    private const int ToggleSlot = 3;

    /// <summary>The slot of <c>IToggleProvider::get_ToggleState</c>.</summary>
    private const int StateSlot = 4;

    /// <inheritdoc/>
    public ToggleState ToggleState => (ToggleState)pattern.GetInt(StateSlot);

    /// <inheritdoc/>
    public void Toggle() => pattern.Call(ToggleSlot);
}
