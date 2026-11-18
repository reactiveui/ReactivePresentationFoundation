// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Data;

namespace CollectionViewWorkspaceSample;

/// <summary>Demonstrates ordered declarative group descriptions with per-depth header styles.</summary>
public partial class NestedGroupingView : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="NestedGroupingView"/> class.</summary>
    public NestedGroupingView() => InitializeComponent();

    /// <summary>Attaches the shared source to this independently grouped view.</summary>
    /// <param name="model">The source owner.</param>
    /// <returns>The nested view.</returns>
    public ICollectionView Attach(GroupingWorkspaceModel model)
    {
        var source = (CollectionViewSource)Resources["NestedSource"];
        source.Source = model.Source;
        return source.View;
    }
}
