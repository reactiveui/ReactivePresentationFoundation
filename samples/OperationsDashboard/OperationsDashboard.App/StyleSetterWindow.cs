// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace OperationsDashboard.App;

/// <summary>Hosts the shared style-setter and trigger example.</summary>
internal sealed class StyleSetterWindow : Window
{
    private readonly StyleSetterCard.StyleSetterView _card = new() { Background = Brushes.Blue };
    private readonly TextBlock _status = new() { Margin = new Thickness(0, 12, 0, 0) };
    private bool _expanded;

    /// <summary>Creates the style-setter workspace.</summary>
    internal StyleSetterWindow()
    {
        Title = "Style setter card";
        Width = 600;
        Height = 350;
        Background = Brushes.White;
        Foreground = Brushes.Black;
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock { Text = "Style setter card", FontSize = 24 });
        panel.Children.Add(new TextBlock { Text = "Change the height to activate the style trigger, then clear it to restore the style value.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 8) });
        panel.Children.Add(new Border { Background = Brushes.WhiteSmoke, Height = 64, Child = _card });
        var toggle = new Button { Content = "Toggle trigger", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 12, 0, 0), Padding = new Thickness(12, 4, 12, 4) };
        toggle.Click += (_, _) => Toggle();
        panel.Children.Add(toggle);
        panel.Children.Add(_status);
        Content = panel;
        UpdateStatus();
    }

    /// <summary>Changes or clears the local height and refreshes the observed values.</summary>
    private void Toggle()
    {
        _expanded = !_expanded;
        if (_expanded) _card.Height = 24;
        else _card.ClearValue(FrameworkElement.HeightProperty);
        UpdateStatus();
    }

    /// <summary>Displays the card's current style and trigger values.</summary>
    private void UpdateStatus() => _status.Text = $"Height: {_card.Height}  Width: {_card.Width}";
}

public sealed partial class MainWindow
{
    /// <summary>Opens the shared style-setter workspace.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The routed click event.</param>
    private void OpenStyleSetterCard(object sender, RoutedEventArgs e)
    {
        var window = new StyleSetterWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }
}
