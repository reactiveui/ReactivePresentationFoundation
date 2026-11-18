// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace OperationsDashboard.App;

/// <summary>Shows live 3D mathematics results in the showcase.</summary>
internal sealed class Math3DWindow : Window
{
    private readonly TextBox _angle = new() { Text = "90", Width = 120, Margin = new Thickness(0, 0, 8, 0) };
    private readonly TextBlock _output = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0) };

    /// <summary>Creates the interactive 3D mathematics workspace.</summary>
    internal Math3DWindow()
    {
        Title = "3D mathematics";
        Width = 760;
        Height = 520;
        Background = Brushes.White;
        Foreground = Brushes.Black;
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock { Text = "3D mathematics", FontSize = 24 });
        panel.Children.Add(new TextBlock { Text = "Enter a rotation angle in degrees, then calculate the transforms.", Margin = new Thickness(0, 8, 0, 8) });
        var controls = new StackPanel { Orientation = Orientation.Horizontal };
        controls.Children.Add(_angle);
        var calculate = new Button { Content = "Calculate", Padding = new Thickness(12, 4, 12, 4) };
        calculate.Click += (_, _) => Recalculate();
        controls.Children.Add(calculate);
        panel.Children.Add(controls);
        panel.Children.Add(_output);
        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = panel };
        Recalculate();
    }

    /// <summary>Gets the last successful calculation.</summary>
    internal Math3DResult? LastResult { get; private set; }

    /// <summary>Reads the input and displays actual calculation results.</summary>
    private void Recalculate()
    {
        if (!double.TryParse(_angle.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var angle) || !double.IsFinite(angle))
        {
            LastResult = null;
            _output.Text = "Enter a finite angle using a decimal point.";
            return;
        }

        try
        {
            var result = Math3DWorkspace.Calculate(angle);
            LastResult = result;
            _output.Text = $"Center: {result.Center}\nTransformed point: {result.Point}\nTransformed vector: {result.Vector}\n" +
                $"Transformed array: {result.Batch[0]} / {result.Batch[1]}\nHalfway rotation: {result.Halfway}\n" +
                $"Projective point: {result.Projected}\nInverse available: {result.HasInverse}\nInverse round trip: {result.Restored}\n\n" +
                $"Perspective projection of (2, 4, 8):\nPoint3D (divided by W): {result.PerspectivePoint}\n" +
                $"Point4D (before division): {result.HomogeneousPoint}";
        }
        catch (Exception error)
        {
            LastResult = null;
            _output.Text = $"Calculation failed: {error.Message}";
        }
    }
}

public sealed partial class MainWindow
{
    /// <summary>Opens the managed 3D mathematics workspace.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenMath3D(object sender, RoutedEventArgs e)
    {
        var window = new Math3DWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }
}
