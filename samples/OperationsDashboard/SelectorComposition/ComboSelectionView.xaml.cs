// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls;

namespace SelectorCompositionSample;

/// <summary>Provides a reusable ComboBox view that inherits its workspace data context.</summary>
public partial class ComboSelectionView : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="ComboSelectionView"/> class.</summary>
    public ComboSelectionView() => InitializeComponent();

    /// <summary>Gets the selector sharing data and selection with the other views.</summary>
    public ComboBox Selection => DataSelector;

    /// <summary>Gets the independent explicit-container probe.</summary>
    public ComboBox Containers => ContainerSelector;

    /// <summary>Gets whether the first explicitly selected container is selected by its owner.</summary>
    public bool InitialContainerSelected => FirstContainer.IsSelected && ReferenceEquals(ContainerSelector.SelectedItem, FirstContainer);

    /// <summary>Gets whether the last explicit container is selected by its owner.</summary>
    public bool LastContainerSelected => LastContainer.IsSelected && ReferenceEquals(ContainerSelector.SelectedItem, LastContainer);

    /// <summary>Gets the independent duplicate-data occurrence probe.</summary>
    public ComboBox Duplicates => DuplicateSelector;
}
