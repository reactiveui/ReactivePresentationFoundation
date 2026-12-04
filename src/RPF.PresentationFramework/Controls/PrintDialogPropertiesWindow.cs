// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>
/// The properties page of the print dialog of RPF: one list of options for each setting the printer offers, such as the paper size or
/// two-sided printing. The controls carry names, so that automation and tests can find them.
/// </summary>
internal sealed class PrintDialogPropertiesWindow
{
    /// <summary>The space between the parts of the page.</summary>
    private const double Spacing = 8;

    /// <summary>The space around the content of the page.</summary>
    private const double Border = 12;

    /// <summary>The width of the labels of the settings.</summary>
    private const double LabelWidth = 150;

    /// <summary>The width of the lists of options.</summary>
    private const double ListWidth = 220;

    /// <summary>The width of the buttons.</summary>
    private const double ButtonWidth = 80;

    /// <summary>The settings, which receive the choice of the user when the page ends with OK.</summary>
    private readonly List<PrintDialogFeature> _features;

    /// <summary>The list of options of each setting, in the order of the settings.</summary>
    private readonly List<ComboBox> _lists = [];

    /// <summary>The window.</summary>
    private readonly Window _window = new()
    {
        Title = "Printer properties",
        ResizeMode = ResizeMode.NoResize,
        ShowInTaskbar = false,
        WindowStartupLocation = WindowStartupLocation.CenterScreen,
    };

    /// <summary>The button that takes the choices.</summary>
    private readonly Button _ok = new() { Name = "PropertiesOkButton", Content = "OK", IsDefault = true, MinWidth = ButtonWidth };

    /// <summary>The button that gives the page up.</summary>
    private readonly Button _cancel = new() { Name = "PropertiesCancelButton", Content = "Cancel", IsCancel = true, MinWidth = ButtonWidth, Margin = new(Spacing, 0, 0, 0) };

    /// <summary>Stores whether the user took the choices.</summary>
    private bool _isAccepted;

    /// <summary>Initializes a new instance of the <see cref="PrintDialogPropertiesWindow"/> class.</summary>
    /// <param name="features">The settings the printer offers, which receive the choices of the user.</param>
    /// <param name="owner">The window the page belongs to; null when there is none.</param>
    internal PrintDialogPropertiesWindow(List<PrintDialogFeature> features, Window? owner)
    {
        _features = features;
        var content = BuildContent();
        _window.Content = content;
        if (owner is not null)
        {
            _window.Owner = owner;
            _window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }

        content.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        _window.Width = Math.Ceiling(content.DesiredSize.Width);
        _window.Height = Math.Ceiling(content.DesiredSize.Height);
        _ok.Click += (_, _) => Accept();
        _cancel.Click += (_, _) => _window.DialogResult = false;
    }

    /// <summary>Shows the page and returns when the user ends it.</summary>
    /// <returns>True when the user took the choices.</returns>
    internal bool Show()
    {
        _ = _window.ShowDialog();
        return _isAccepted;
    }

    /// <summary>Builds the content of the window.</summary>
    /// <returns>The content.</returns>
    private StackPanel BuildContent()
    {
        var content = new StackPanel { Margin = new(Border) };
        if (_features.Count == 0)
        {
            _ = content.Children.Add(new TextBlock { Name = "NoProperties", Text = "This printer offers no options to change.", Margin = new(0, 0, 0, Spacing) });
        }

        foreach (var feature in _features)
        {
            var list = new ComboBox { Name = $"Property_{feature.Name}", Width = ListWidth };
            foreach (var label in feature.Labels)
            {
                _ = list.Items.Add(label);
            }

            list.SelectedIndex = feature.Selected;
            _lists.Add(list);
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 0, 0, Spacing) };
            _ = row.Children.Add(new TextBlock { Text = feature.Title, Width = LabelWidth, VerticalAlignment = VerticalAlignment.Center });
            _ = row.Children.Add(list);
            _ = content.Children.Add(row);
        }

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        _ = buttons.Children.Add(_ok);
        _ = buttons.Children.Add(_cancel);
        _ = content.Children.Add(buttons);
        return content;
    }

    /// <summary>Takes the choices and closes the page.</summary>
    private void Accept()
    {
        for (var index = 0; index < _features.Count; index++)
        {
            _features[index].Selected = _lists[index].SelectedIndex;
        }

        _isAccepted = true;
        _window.DialogResult = true;
    }
}
