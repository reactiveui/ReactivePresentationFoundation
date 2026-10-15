// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using ContentAlignmentCard;

namespace ContentAlignmentFixture;

/// <summary>Executes unchanged sample markup and code-behind against the portable desktop implementation.</summary>
internal static class Program
{
    /// <summary>The allocated view width.</summary>
    private const double ViewWidth = 240;

    /// <summary>The allocated view height.</summary>
    private const double ViewHeight = 360;

    /// <summary>The sample content host width.</summary>
    private const double HostWidth = 200;

    /// <summary>The sample content host height.</summary>
    private const double HostHeight = 80;

    /// <summary>The sample visual width.</summary>
    private const double ChildWidth = 32;

    /// <summary>The sample visual height.</summary>
    private const double ChildHeight = 24;

    /// <summary>The divisor for centered placement.</summary>
    private const double CenterDivisor = 2;

    /// <summary>The explicit template inset.</summary>
    private const double TemplatePadding = 8;

    /// <summary>The geometry comparison tolerance.</summary>
    private const double GeometryTolerance = 0.0001;

    /// <summary>Runs generated controls and records concrete geometry and routed-handler observations.</summary>
    private static void Main()
    {
        System.Windows.Media.TextServices.Measurer = new RPF.Wpf.Skia.SkiaTextMeasurer();
        var view = new AlignmentView();
        var defaultHost = view.FindName("DefaultHost") as ContentControl ?? throw new InvalidOperationException("Generated default host missing.");
        var templateHost = view.FindName("TemplateHost") as ContentControl ?? throw new InvalidOperationException("Generated template host missing.");
        Layout(view);
        var child = defaultHost.Content as FrameworkElement ?? throw new InvalidOperationException("Generated content missing.");
        Require(view.HorizontalContentAlignment == HorizontalAlignment.Stretch && view.VerticalContentAlignment == VerticalAlignment.Stretch, "UserControl metadata defaults");
        Require(child.Bounds == new Rect((HostWidth - ChildWidth) / CenterDivisor, (HostHeight - ChildHeight) / CenterDivisor, ChildWidth, ChildHeight), "Generated literal layout");
        Require(templateHost.HorizontalContentAlignment == HorizontalAlignment.Right && templateHost.VerticalContentAlignment == VerticalAlignment.Bottom, "Generated setter values");
        var chrome = templateHost.VisualChildren[0] as Border ?? throw new InvalidOperationException("Generated template chrome missing.");
        var presenter = chrome.Child as ContentPresenter ?? throw new InvalidOperationException("Generated presenter missing.");
        Require(Near(presenter.Bounds.X, HostWidth - TemplatePadding - ChildWidth), "Generated template horizontal binding");
        Require(Near(presenter.Bounds.Y, HostHeight - TemplatePadding - ChildHeight), "Generated template vertical binding");
        var button = ((StackPanel)view.Content!).Children[^1] as Button ?? throw new InvalidOperationException("Generated activation button missing.");
        button.RaiseEvent(new(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        Layout(view);
        Require(child.Bounds == new Rect(HostWidth - ChildWidth, HostHeight - ChildHeight, ChildWidth, ChildHeight), "Generated click and trailing movement");
        button.RaiseEvent(new(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        Layout(view);
        Require(child.Bounds == new Rect(0, 0, ChildWidth, ChildHeight), "Generated click and leading movement");
        Require(Near(presenter.Bounds.X, TemplatePadding) && Near(presenter.Bounds.Y, TemplatePadding), "Live generated template binding movement");
        WriteObservation();
    }

    /// <summary>Measures and arranges through the same public calls as an ordinary host.</summary>
    /// <param name="view">The generated reusable view.</param>
    private static void Layout(AlignmentView view)
    {
        view.Measure(new(ViewWidth, ViewHeight));
        view.Arrange(new(0, 0, ViewWidth, ViewHeight));
    }

    /// <summary>Compares finite sample geometry within an explicit tolerance.</summary>
    /// <param name="actual">The actual element coordinate.</param>
    /// <param name="expected">The independently stated coordinate.</param>
    /// <returns>Whether the coordinate matches.</returns>
    private static bool Near(double actual, double expected) => Math.Abs(actual - expected) < GeometryTolerance;

    /// <summary>Fails the consumer process when an independently stated observation is false.</summary>
    /// <param name="condition">The observed contract result.</param>
    /// <param name="contract">The contract being checked.</param>
    private static void Require(bool condition, string contract)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(contract);
    }

    /// <summary>Writes the passing observation receipt beside this standalone executable.</summary>
    private static void WriteObservation() => File.WriteAllText(
        Path.Combine(AppContext.BaseDirectory, "observed.json"),
        JsonSerializer.Serialize(new
        {
            source = "samples/ContentAlignmentCard/AlignmentView.xaml and unchanged code-behind",
            checks = new[]
            {
                "UserControl stretch metadata",
                "literal center layout",
                "style trailing values",
                "explicit template bindings",
                "two generated click handlers",
                "live leading default and template layout",
            },
            status = "passed",
            limits = "Portable generated C# execution on Linux; Microsoft WPF/Windows/macOS runtime and native host execution were not performed.",
        }));
}
