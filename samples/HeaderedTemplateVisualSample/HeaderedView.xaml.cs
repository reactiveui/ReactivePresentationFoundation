// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace HeaderedTemplateVisualSample;

/// <summary>Demonstrates public header templates and actual layout updates through generated XAML.</summary>
public partial class HeaderedView : System.Windows.Controls.UserControl
{
    /// <summary>Creates the generated header and item tree.</summary>
    public HeaderedView()
    {
        InitializeComponent();
        _ = Queue.Items.Add("Compile public UserControl markup");
        _ = Queue.Items.Add("Apply header data template");
        _ = Queue.Items.Add("Retain independent item containers");
    }

    /// <summary>Removes or restores header data through the public property.</summary>
    /// <param name="sender">The actual button sender.</param>
    /// <param name="args">The routed click event.</param>
    private void ToggleHeader(object sender, System.Windows.RoutedEventArgs args)
    {
        Queue.Header = Queue.HasHeader ? null : "Build queue";
        Status.Text = Queue.HasHeader ? "Header present" : "Header removed; item containers retained";
    }
}
