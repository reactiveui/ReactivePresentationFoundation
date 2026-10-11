// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls.Primitives;

/// <summary>Presents the details of a <see cref="DataGridRow"/> below its cells.</summary>
public class DataGridDetailsPresenter : ContentPresenter
{
    /// <summary>Initializes static members of the <see cref="DataGridDetailsPresenter"/> class: the type is the default style key, as in WPF.</summary>
    static DataGridDetailsPresenter() => DefaultStyleKeyProperty.OverrideMetadata(typeof(DataGridDetailsPresenter), new FrameworkPropertyMetadata(typeof(DataGridDetailsPresenter)));

    /// <inheritdoc/>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.DataGridDetailsPresenterAutomationPeer(this);
}
