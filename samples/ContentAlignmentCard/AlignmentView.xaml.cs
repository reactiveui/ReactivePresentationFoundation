// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace ContentAlignmentCard;

/// <summary>Demonstrates the same WPF content alignment API in a reusable view.</summary>
public partial class AlignmentView : System.Windows.Controls.UserControl
{
    /// <summary>Initializes a new instance of the <see cref="AlignmentView"/> class.</summary>
    public AlignmentView() => InitializeComponent();

    /// <summary>Moves both default content and the explicitly bound template presenter.</summary>
    /// <param name="sender">The activated button.</param>
    /// <param name="args">The routed click.</param>
    private void MoveContent(object sender, System.Windows.RoutedEventArgs args)
    {
        var trailing = DefaultHost.HorizontalContentAlignment != System.Windows.HorizontalAlignment.Right;
        DefaultHost.HorizontalContentAlignment = trailing ? System.Windows.HorizontalAlignment.Right : System.Windows.HorizontalAlignment.Left;
        DefaultHost.VerticalContentAlignment = trailing ? System.Windows.VerticalAlignment.Bottom : System.Windows.VerticalAlignment.Top;
        TemplateHost.HorizontalContentAlignment = DefaultHost.HorizontalContentAlignment;
        TemplateHost.VerticalContentAlignment = DefaultHost.VerticalContentAlignment;
    }
}
