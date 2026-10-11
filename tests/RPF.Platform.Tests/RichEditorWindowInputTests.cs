// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Checks host input routing into a constrained document viewport.</summary>
[NotInParallel]
public sealed class RichEditorWindowInputTests
{
    /// <summary>The report window width.</summary>
    private const double WindowWidth = 1180;

    /// <summary>The report window height.</summary>
    private const double WindowHeight = 850;

    /// <summary>The ribbon row height.</summary>
    private const double HeaderHeight = 150;

    /// <summary>The status row height.</summary>
    private const double FooterHeight = 40;

    /// <summary>The document paragraph count.</summary>
    private const int ParagraphCount = 40;

    /// <summary>The downward wheel delta.</summary>
    private const int DownwardDelta = -120;

    /// <summary>The midpoint fraction within a viewport.</summary>
    private const double Midpoint = 0.5;

    /// <summary>Routes root-coordinate wheel input and retains its offset after layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WheelTargetsNestedDocumentAndSurvivesLayout()
    {
        var previous = System.Windows.Media.TextServices.Measurer;
        try
        {
            System.Windows.Media.TextServices.Measurer = new RPF.Wpf.Skia.SkiaTextMeasurer();
            var editor = new RichTextBox { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            for (var index = 0; index < ParagraphCount; index++)
            {
                editor.Document.Blocks.Add(new System.Windows.Documents.Paragraph(new System.Windows.Documents.Run("Report paragraph with enough content to occupy the document viewport.")));
            }

            var grid = new Grid();
            grid.RowDefinitions.Add(new() { Height = new(HeaderHeight) });
            grid.RowDefinitions.Add(new());
            grid.RowDefinitions.Add(new() { Height = new(FooterHeight) });
            Grid.SetRow(editor, 1);
            _ = grid.Children.Add(editor);
            var window = new Window { Width = WindowWidth, Height = WindowHeight, Content = grid, Visibility = Visibility.Visible };
            window.Measure(new(WindowWidth, WindowHeight));
            window.Arrange(new(0, 0, WindowWidth, WindowHeight));
            window.UpdateLayout();
            var position = new Point(editor.Bounds.X + (editor.ActualWidth * Midpoint), editor.Bounds.Y + (editor.ActualHeight * Midpoint));

            // The view that shows the document inside the template of the editor is what the point hits.
            var hit = RPF.Wpf.Skia.VisualHitTester.HitTest(window, position);
            await Assert.That(hit is Visual visual && editor.IsAncestorOf(visual)).IsTrue();
            new WindowInputDispatcher(window).DispatchWheel(new NativeWheelEvent
            {
                Version = 1,
                X = (float)position.X,
                Y = (float)position.Y,
                Vertical = DownwardDelta,
            });
            await Assert.That(editor.VerticalOffset).IsGreaterThan(0);
            window.UpdateLayout();
            await Assert.That(editor.VerticalOffset).IsGreaterThan(0);
        }
        finally
        {
            System.Windows.Media.TextServices.Measurer = previous;
        }
    }
}
