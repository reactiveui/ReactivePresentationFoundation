// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>A managed <see cref="IScrollItemProvider"/> over a native <c>IScrollItemProvider</c>.</summary>
/// <param name="pattern">The native pattern.</param>
internal sealed class UiaNativeScrollItem(UiaNativePattern pattern) : IScrollItemProvider
{
    /// <summary>The slot of <c>IScrollItemProvider::ScrollIntoView</c>.</summary>
    private const int ScrollSlot = 3;

    /// <inheritdoc/>
    public void ScrollIntoView() => pattern.Call(ScrollSlot);
}
