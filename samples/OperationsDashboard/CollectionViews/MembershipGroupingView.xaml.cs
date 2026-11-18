// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Data;

namespace CollectionViewWorkspaceSample;

/// <summary>Shows enumerable property values producing multiple group memberships.</summary>
public partial class MembershipGroupingView : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="MembershipGroupingView"/> class.</summary>
    public MembershipGroupingView() => InitializeComponent();

    /// <summary>Attaches a source shared with the other composed controls.</summary>
    /// <param name="model">The source owner.</param>
    /// <returns>The membership view.</returns>
    public ICollectionView Attach(GroupingWorkspaceModel model)
    {
        var source = (CollectionViewSource)Resources["MembershipSource"];
        source.Source = model.Source;
        return source.View;
    }
}
