// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace OperationsDashboard.App;

/// <summary>Hosts the shared default and template content alignment view.</summary>
internal sealed class ContentAlignmentWindow : Window
{
    /// <summary>Creates the content alignment workspace.</summary>
    internal ContentAlignmentWindow()
    {
        Title = "Content alignment";
        Width = 600;
        Height = 460;
        Background = Brushes.White;
        Foreground = Brushes.Black;
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock { Text = "Content alignment", FontSize = 24, Margin = new Thickness(0, 0, 0, 12) });
        panel.Children.Add(new TextBlock { Text = "The theme decides whether the plain presenter follows alignment. The custom template binds to it explicitly.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) });
        panel.Children.Add(new ContentAlignmentCard.AlignmentView());
        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = panel };
    }
}

public sealed partial class MainWindow
{
    /// <summary>Opens the shared content alignment workspace.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The routed click event.</param>
    private void OpenContentAlignment(object sender, RoutedEventArgs e)
    {
        var window = new ContentAlignmentWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }
}
