// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls;

namespace SelectorCompositionSample;

/// <summary>Provides a reusable TabControl view that inherits its workspace data context.</summary>
public partial class TabSelectionView : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="TabSelectionView"/> class.</summary>
    public TabSelectionView() => InitializeComponent();

    /// <summary>Gets the selector sharing data and selection with the other views.</summary>
    public TabControl Selection => DataSelector;

    /// <summary>Gets the independent explicit-container probe.</summary>
    public TabControl Containers => ContainerSelector;

    /// <summary>Gets whether the first explicitly selected container is selected by its owner.</summary>
    public bool InitialContainerSelected => FirstContainer.IsSelected && ReferenceEquals(ContainerSelector.SelectedItem, FirstContainer);

    /// <summary>Gets whether the last explicit container is selected by its owner.</summary>
    public bool LastContainerSelected => LastContainer.IsSelected && ReferenceEquals(ContainerSelector.SelectedItem, LastContainer);
}
