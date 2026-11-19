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
    private readonly TextBox _pointText = new() { Text = "1.5,2.5,3.5", Width = 180, Margin = new Thickness(0, 0, 8, 0) };
    private readonly TextBlock _pointOutput = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
    private readonly TextBox _boundsX = new() { Text = "0.5", Width = 120, Margin = new Thickness(0, 0, 8, 0) };
    private readonly TextBlock _boundsOutput = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
    private readonly TextBlock _edgeOutput = new() { Text = "Run the edge cases to inspect the results.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };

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
        panel.Children.Add(new TextBlock { Text = "Point3D text conversion", FontSize = 20, Margin = new Thickness(0, 20, 0, 8) });
        panel.Children.Add(new TextBlock { Text = "Enter invariant coordinates, for example 1.5,2.5,3.5. Output is formatted in French.", TextWrapping = TextWrapping.Wrap });
        var pointControls = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        pointControls.Children.Add(_pointText);
        var convert = new Button { Content = "Convert point", Padding = new Thickness(12, 4, 12, 4) };
        convert.Click += (_, _) => ConvertPoint();
        pointControls.Children.Add(convert);
        panel.Children.Add(pointControls);
        panel.Children.Add(_pointOutput);
        panel.Children.Add(new TextBlock { Text = "3D bounds", FontSize = 20, Margin = new Thickness(0, 20, 0, 8) });
        panel.Children.Add(new TextBlock { Text = "Test X in the unit cube; Y and Z are 0.5.", TextWrapping = TextWrapping.Wrap });
        var boundsControls = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        boundsControls.Children.Add(_boundsX);
        var testBounds = new Button { Content = "Test bounds", Padding = new Thickness(12, 4, 12, 4) };
        testBounds.Click += (_, _) => TestBounds();
        boundsControls.Children.Add(testBounds);
        panel.Children.Add(boundsControls);
        panel.Children.Add(_boundsOutput);
        panel.Children.Add(new TextBlock { Text = "3D math edge cases", FontSize = 20, Margin = new Thickness(0, 20, 0, 8) });
        panel.Children.Add(new TextBlock { Text = "Inspect actual values and exception types for nonfinite, empty, conversion and quaternion cases.", TextWrapping = TextWrapping.Wrap });
        var edgeCases = new Button { Content = "Run 3D edge cases", HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(0, 8, 0, 0) };
        edgeCases.Click += (_, _) => _edgeOutput.Text = string.Join("\n", Math3DEdgeCases.Run());
        panel.Children.Add(edgeCases);
        panel.Children.Add(_edgeOutput);
        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = panel };
        Recalculate();
        ConvertPoint();
        TestBounds();
    }

    /// <summary>Gets the last successful calculation.</summary>
    internal Math3DResult? LastResult { get; private set; }

    /// <summary>Shows point containment and the results for empty bounds.</summary>
    private void TestBounds()
    {
        if (!double.TryParse(_boundsX.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var x) || !double.IsFinite(x))
        {
            _boundsOutput.Text = "Enter a finite X coordinate using a decimal point.";
            return;
        }

        _boundsOutput.Text = $"Point inside unit cube: {Math3DWorkspace.BoundsContain(x)}\n" +
            $"Unit cube contains empty bounds: {Math3DWorkspace.BoundsContainEmpty()}\n" +
            $"Empty bounds contain empty bounds: {Math3DWorkspace.EmptyContainsEmpty()}\n" +
            $"Unbounded X contains positive infinity: {Math3DWorkspace.UnboundedContainsInfinity()}\n" +
            $"Union of two width-1 bounds at X=1e16 has width: {Math3DWorkspace.LargeCoordinateUnionWidth()}\n" +
            $"Empty bounds united with an infinite X point have NaN width: {Math3DWorkspace.InfinitePointUnionHasNaNWidth()}\n" +
            $"Touching bounds retain a negative-zero intersection width: {Math3DWorkspace.IntersectionHasNegativeZeroWidth()}";
    }

    /// <summary>Converts point input and shows the resulting French formatting or an input error.</summary>
    private void ConvertPoint()
    {
        try
        {
            var point = Math3DWorkspace.ParsePoint(_pointText.Text);
            _pointOutput.Text = $"French formatted point: {Math3DWorkspace.FormatPointFrench(point)}";
        }
        catch (FormatException)
        {
            _pointOutput.Text = "Invalid point. Use invariant decimal points and comma-separated coordinates.";
        }
    }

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
            $"Point4D (before division): {result.HomogeneousPoint}\n" +
                $"Vector division by a subnormal value overflows: {Math3DWorkspace.SubnormalVectorDivisionOverflows()}\n" +
                $"Near-parallel vector angle (degrees): {Math3DWorkspace.NearParallelAngle().ToString("E6", CultureInfo.InvariantCulture)}";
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
