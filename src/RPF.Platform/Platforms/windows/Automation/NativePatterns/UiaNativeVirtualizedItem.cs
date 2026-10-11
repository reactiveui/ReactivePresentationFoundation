// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>A managed <see cref="IVirtualizedItemProvider"/> over a native <c>IVirtualizedItemProvider</c>.</summary>
/// <param name="pattern">The native pattern.</param>
internal sealed class UiaNativeVirtualizedItem(UiaNativePattern pattern) : IVirtualizedItemProvider
{
    /// <summary>The slot of <c>IVirtualizedItemProvider::Realize</c>.</summary>
    private const int RealizeSlot = 3;

    /// <inheritdoc/>
    public void Realize() => pattern.Call(RealizeSlot);
}
