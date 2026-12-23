// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the layout, the visual layering and the incremental updates of the ink presenter.</summary>
[NotInParallel]
public sealed class InkPresenterRenderingTests
{
    /// <summary>The size of the available layout space.</summary>
    private const double Extent = 400;

    /// <summary>The right end of the stroke.</summary>
    private const double StrokeRight = 120;

    /// <summary>The bottom of the stroke.</summary>
    private const double StrokeBottom = 90;

    /// <summary>The number of points of a stroke.</summary>
    private const int PointCount = 2;

    /// <summary>The opacity of a highlighter group.</summary>
    private const double HighlighterOpacity = 0.5;

#if !NATIVE_WPF
    /// <summary>Repaints existing ink when the platform reports a contrast change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PaletteChangesRedrawExistingInk()
    {
        var previous = PresentationRuntime.HighContrastSource;
        var source = new ContrastSource();
        try
        {
            PresentationRuntime.HighContrastSource = source;
            var stroke = CreateStroke(StrokeRight, StrokeBottom, false);
            var presenter = new InkPresenter { Strokes = [stroke, CreateStroke(StrokeRight, StrokeBottom, true)] };
            var root = ArrangedRoot(presenter);
            var highlighters = (ContainerVisual)VisualTreeHelper.GetChild(root, 0);
            var group = (ContainerVisual)VisualTreeHelper.GetChild(highlighters, 0);
            var marker = (DrawingVisual)VisualTreeHelper.GetChild(group, 0);
            var regular = (ContainerVisual)VisualTreeHelper.GetChild(root, 1);
            var ink = (DrawingVisual)VisualTreeHelper.GetChild(regular, 0);
            var original = InkColor(ink);
            source.IsHighContrast = true;
            PresentationRuntime.NotifySystemSettingsChanged();
            var contrast = InkColor(ink);
            var expected = SystemColors.WindowTextColor;
            var hidden = marker.Drawing is null;
            source.IsHighContrast = false;
            PresentationRuntime.NotifySystemSettingsChanged();
            var restored = InkColor(ink);
            var visible = marker.Drawing?.Children.Count > 0;
            await Assert.That(original).IsEqualTo(Colors.Red);
            await Assert.That(contrast).IsEqualTo(expected);
            await Assert.That(hidden).IsTrue();
            await Assert.That(restored).IsEqualTo(Colors.Red);
            await Assert.That(visible).IsTrue();
            await Assert.That(stroke.DrawingAttributes.Color).IsEqualTo(Colors.Red);
        }
        finally
        {
            PresentationRuntime.HighContrastSource = previous;
        }
    }
#endif

    /// <summary>The measured size covers the strokes when the strokes extend beyond the child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MeasureCoversTheStrokes()
    {
        var presenter = new InkPresenter { Strokes = [CreateStroke(StrokeRight, StrokeBottom, false)] };
        presenter.Measure(new(Extent, Extent));
        await Assert.That(presenter.DesiredSize.Width).IsGreaterThanOrEqualTo(StrokeRight);
        await Assert.That(presenter.DesiredSize.Height).IsGreaterThanOrEqualTo(StrokeBottom);
    }

    /// <summary>The ink presenter does not clip to its bounds by default and the root of the renderer is the last visual child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InkVisualsComeAfterTheChild()
    {
        var child = new Border();
        var presenter = new InkPresenter { Child = child, Strokes = [CreateStroke(StrokeRight, StrokeBottom, false)] };
        presenter.Measure(new(Extent, Extent));
        presenter.Arrange(new(0, 0, Extent, Extent));
        await Assert.That(VisualTreeHelper.GetChildrenCount(presenter)).IsEqualTo(PointCount);
        await Assert.That(VisualTreeHelper.GetChild(presenter, 0)).IsSameReferenceAs(child);
    }

    /// <summary>Highlighters are drawn in a group of their own that lies below the regular ink and has half the opacity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HighlightersLieBelowTheInkWithHalfOpacity()
    {
        var presenter = new InkPresenter { Strokes = [CreateStroke(StrokeRight, StrokeBottom, false), CreateStroke(StrokeRight, StrokeBottom, true)] };
        var root = ArrangedRoot(presenter);
        var highlighters = (ContainerVisual)VisualTreeHelper.GetChild(root, 0);
        var group = (ContainerVisual)VisualTreeHelper.GetChild(highlighters, 0);
        var regular = (ContainerVisual)VisualTreeHelper.GetChild(root, 1);
        await Assert.That(group.Opacity).IsEqualTo(HighlighterOpacity);
        await Assert.That(VisualTreeHelper.GetChildrenCount(regular)).IsEqualTo(1);
    }

    /// <summary>Visuals attached with highlighter attributes lie below the ink.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedHighlighterVisualsLieBelowInk()
    {
        var presenter = new InkPresenter { Strokes = [CreateStroke(StrokeRight, StrokeBottom, false)] };
        var visual = new DrawingVisual();
        presenter.AttachVisuals(visual, new() { IsHighlighter = true });
        var root = ArrangedRoot(presenter);
        await Assert.That(TopLevelIndex(root, visual)).IsEqualTo(0);
        presenter.DetachVisuals(visual);
        await Assert.That(() => presenter.DetachVisuals(visual)).Throws<InvalidOperationException>();
    }

    /// <summary>Detaching a visual that is not attached is an error.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DetachingAnUnknownVisualThrows()
    {
        var presenter = new InkPresenter();
        await Assert.That(() => presenter.DetachVisuals(new DrawingVisual())).Throws<InvalidOperationException>();
    }

    /// <summary>Adding and removing strokes changes the visuals of the ink without rebuilding the others.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StrokeChangesUpdateTheVisualsIncrementally()
    {
        var strokes = new StrokeCollection { CreateStroke(StrokeRight, StrokeBottom, false) };
        var presenter = new InkPresenter { Strokes = strokes };
        var regular = (ContainerVisual)VisualTreeHelper.GetChild(ArrangedRoot(presenter), 1);
        var count = VisualTreeHelper.GetChildrenCount(regular);
        strokes.Add(CreateStroke(StrokeRight, StrokeBottom, false));
        var afterAdd = VisualTreeHelper.GetChildrenCount(regular);
        strokes.RemoveAt(0);
        var afterRemove = VisualTreeHelper.GetChildrenCount(regular);
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(afterAdd).IsEqualTo(PointCount);
        await Assert.That(afterRemove).IsEqualTo(1);
    }

    /// <summary>Arranges a presenter without a child so that the root of its ink visuals is a visual child.</summary>
    /// <param name="presenter">The presenter.</param>
    /// <returns>The root of the ink visuals.</returns>
    private static ContainerVisual ArrangedRoot(InkPresenter presenter)
    {
        presenter.Measure(new(Extent, Extent));
        presenter.Arrange(new(0, 0, Extent, Extent));
        return (ContainerVisual)VisualTreeHelper.GetChild(presenter, 0);
    }

    /// <summary>Finds the index of the child of a root that holds a visual.</summary>
    /// <param name="root">The root.</param>
    /// <param name="visual">The visual.</param>
    /// <returns>The index, or minus one.</returns>
    private static int TopLevelIndex(ContainerVisual root, Visual visual)
    {
        DependencyObject? current = visual;
        while (current is not null && !ReferenceEquals(VisualTreeHelper.GetParent(current), root))
        {
            current = VisualTreeHelper.GetParent(current);
        }

        for (var index = 0; current is not null && index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            if (ReferenceEquals(VisualTreeHelper.GetChild(root, index), current))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Creates a stroke from the origin to a point.</summary>
    /// <param name="x">The horizontal end.</param>
    /// <param name="y">The vertical end.</param>
    /// <param name="highlighter">Whether the stroke is a highlighter.</param>
    /// <returns>The stroke.</returns>
    private static Stroke CreateStroke(double x, double y, bool highlighter) =>
        new(new StylusPointCollection([new Point(0, 0), new Point(x, y)])) { DrawingAttributes = { IsHighlighter = highlighter, Color = Colors.Red } };

#if !NATIVE_WPF
    /// <summary>Reads the brush used to draw a stroke.</summary>
    /// <param name="ink">The retained ink visual.</param>
    /// <returns>The rendered color.</returns>
    private static Color InkColor(DrawingVisual ink) => ((SolidColorBrush)((GeometryDrawing)ink.Drawing.Children[0]).Brush!).Color;

    /// <summary>Supplies host contrast state without changing the desktop.</summary>
    private sealed class ContrastSource : IHighContrastSource
    {
        /// <inheritdoc/>
        public bool IsHighContrast { get; set; }
    }
#endif
}
