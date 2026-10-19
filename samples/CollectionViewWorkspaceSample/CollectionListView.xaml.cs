// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls;

namespace CollectionViewWorkspaceSample;

/// <summary>Presents two selectors synchronized to one collection-view currency.</summary>
public partial class CollectionListView : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="CollectionListView"/> class.</summary>
    public CollectionListView() => InitializeComponent();

    /// <summary>Gets whether both selectors currently agree with the view currency.</summary>
    /// <param name="model">The expected workspace.</param>
    /// <returns>Whether both selected items are the view's current item.</returns>
    public bool MatchesCurrency(CollectionWorkspaceModel model) =>
        ReferenceEquals(Rows.SelectedItem, model.View.CurrentItem) &&
        ReferenceEquals(Chooser.SelectedItem, model.View.CurrentItem);
}
