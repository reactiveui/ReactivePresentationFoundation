// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>A managed <see cref="ISelectionItemProvider"/> over a native <c>ISelectionItemProvider</c>.</summary>
/// <param name="pattern">The native pattern.</param>
internal sealed class UiaNativeSelectionItem(UiaNativePattern pattern) : ISelectionItemProvider
{
    /// <summary>The slot of <c>ISelectionItemProvider::Select</c>.</summary>
    private const int SelectSlot = 3;

    /// <summary>The slot of <c>ISelectionItemProvider::AddToSelection</c>.</summary>
    private const int AddSlot = 4;

    /// <summary>The slot of <c>ISelectionItemProvider::RemoveFromSelection</c>.</summary>
    private const int RemoveSlot = 5;

    /// <summary>The slot of <c>ISelectionItemProvider::get_IsSelected</c>.</summary>
    private const int SelectedSlot = 6;

    /// <summary>The slot of <c>ISelectionItemProvider::get_SelectionContainer</c>.</summary>
    private const int ContainerSlot = 7;

    /// <inheritdoc/>
    public bool IsSelected => pattern.GetBool(SelectedSlot);

    /// <inheritdoc/>
    public IRawElementProviderSimple SelectionContainer
    {
        get
        {
            var container = pattern.GetPointer(ContainerSlot);
            return container == 0 ? null! : UiaNativeProvider.Wrap(pattern.Services, container);
        }
    }

    /// <inheritdoc/>
    public void Select() => pattern.Call(SelectSlot);

    /// <inheritdoc/>
    public void AddToSelection() => pattern.Call(AddSlot);

    /// <inheritdoc/>
    public void RemoveFromSelection() => pattern.Call(RemoveSlot);
}
