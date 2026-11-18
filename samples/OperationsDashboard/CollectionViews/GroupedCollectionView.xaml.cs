// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Data;

namespace CollectionViewWorkspaceSample;

/// <summary>Composes two synchronized selectors and an independent default-view list.</summary>
public partial class GroupedCollectionView : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="GroupedCollectionView"/> class.</summary>
    public GroupedCollectionView() => InitializeComponent();

    /// <summary>Attaches the shared mutable source to this explicit resource view.</summary>
    /// <param name="model">The composed model.</param>
    /// <returns>The explicit grouped view.</returns>
    public ICollectionView Attach(GroupingWorkspaceModel model)
    {
        DataContext = model;
        var source = (CollectionViewSource)Resources["GroupedSource"];
        source.Source = model.Source;
        return source.View;
    }

    /// <summary>Checks that both selectors track the flattened view's currency.</summary>
    /// <param name="view">The grouped view.</param>
    /// <returns>Whether the selected objects match currency.</returns>
    public bool MatchesCurrency(ICollectionView view) =>
        ReferenceEquals(GroupedList.SelectedItem, view.CurrentItem) && ReferenceEquals(GroupedChoice.SelectedItem, view.CurrentItem);
}
