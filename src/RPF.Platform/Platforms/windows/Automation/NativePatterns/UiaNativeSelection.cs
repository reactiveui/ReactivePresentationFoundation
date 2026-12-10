// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>A managed <see cref="ISelectionProvider"/> over a native <c>ISelectionProvider</c>.</summary>
/// <param name="pattern">The native pattern.</param>
internal sealed class UiaNativeSelection(UiaNativePattern pattern) : ISelectionProvider
{
    /// <summary>The slot of <c>ISelectionProvider::GetSelection</c>.</summary>
    private const int SelectionSlot = 3;

    /// <summary>The slot of <c>ISelectionProvider::get_CanSelectMultiple</c>.</summary>
    private const int MultipleSlot = 4;

    /// <summary>The slot of <c>ISelectionProvider::get_IsSelectionRequired</c>.</summary>
    private const int RequiredSlot = 5;

    /// <inheritdoc/>
    public bool CanSelectMultiple => pattern.GetBool(MultipleSlot);

    /// <inheritdoc/>
    public bool IsSelectionRequired => pattern.GetBool(RequiredSlot);

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetSelection() => pattern.GetProviders(SelectionSlot)!;
}
