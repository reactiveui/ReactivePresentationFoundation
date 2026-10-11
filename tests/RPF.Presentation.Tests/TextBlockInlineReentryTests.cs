// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks that layout callbacks cannot publish superseded inline snapshots.</summary>
[NotInParallel]
public sealed class TextBlockInlineReentryTests
{
    /// <summary>The deterministic text em size.</summary>
    private const double FontSize = 10;

    /// <summary>The unconstrained test viewport.</summary>
    private const double Extent = 200;

    /// <summary>The factor used by the reentrant replacement run.</summary>
    private const double ReplacementFontSizeFactor = 2;

    /// <summary>The two unaffected text fragments around an inline child.</summary>
    private const int SurroundingTextFragmentCount = 2;

    /// <summary>A text backend callback replaces both the captured content and its effective appearance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextMeasurementReplacementPublishesOnlyTheCurrentRun()
    {
        var previous = TextServices.Measurer;
        try
        {
            var backend = new CallbackMeasurer();
            TextServices.Measurer = backend;
            var original = new Run("old");
            var winner = new Run("N") { FontSize = FontSize * ReplacementFontSizeFactor, Foreground = Brushes.Red };
            var target = new TextBlock(original) { FontSize = FontSize };
            backend.Callback = () =>
            {
                target.Inlines.Clear();
                target.Inlines.Add(winner);
            };

            Layout(target);
            var commands = Draw(target);

            await Assert.That(target.Text).IsEqualTo("N");
            await Assert.That(target.DesiredSize.Width).IsEqualTo(FontSize * ReplacementFontSizeFactor);
            await Assert.That(original.Parent).IsNull();
            await Assert.That(winner.Parent).IsEqualTo(target);
            await Assert.That(commands.Count).IsEqualTo(1);
            await Assert.That(commands[0].Text.Text).IsEqualTo("N");
            await Assert.That(commands[0].Text.FontSize).IsEqualTo(FontSize * ReplacementFontSizeFactor);
            await Assert.That(commands[0].Text.Foreground).IsEqualTo(Brushes.Red);
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>A child that replaces itself while measuring never survives in arrangement or retained drawing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildMeasurementReplacementMeasuresAndArrangesTheCurrentChild()
    {
        const double OriginalWidth = 80;
        const double WinnerWidth = 25;
        var previous = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new CallbackMeasurer();
            var original = new CallbackChild(new(OriginalWidth, FontSize));
            var winner = new CallbackChild(new(WinnerWidth, FontSize));
            var container = new InlineUIContainer(original);
            var target = new TextBlock { FontSize = FontSize };
            target.Inlines.Add(new Run("A"));
            target.Inlines.Add(container);
            target.Inlines.Add(new Run("B"));
            original.Callback = () => container.Child = winner;

            Layout(target);
            var commands = Draw(target);

            await Assert.That(container.Child).IsEqualTo(winner);
            await Assert.That(original.Parent).IsNull();
            await Assert.That(target.IsAncestorOf(original)).IsFalse();
            await Assert.That(target.IsAncestorOf(winner)).IsTrue();
            await Assert.That(original.Arranges).IsEqualTo(0);
            await Assert.That(original.Draws).IsEqualTo(0);
            await Assert.That(winner.Measures).IsEqualTo(1);
            await Assert.That(winner.Arranges > 0).IsTrue();
            await Assert.That(winner.Draws > 0).IsTrue();
            await Assert.That(winner.RenderSize.Width).IsEqualTo(WinnerWidth);
            await Assert.That(target.DesiredSize.Width).IsEqualTo((FontSize * SurroundingTextFragmentCount) + WinnerWidth);
            await Assert.That(ConcatenateText(commands)).IsEqualTo("AB");
            await Assert.That(commands[^1].Origin.X).IsEqualTo(FontSize + WinnerWidth);
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>A child that removes its container while measuring contributes no stale extent or visual.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildMeasurementRemovalReleasesTheVisualAndItsLayoutWidth()
    {
        const double RemovedWidth = 80;
        var previous = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new CallbackMeasurer();
            var child = new CallbackChild(new(RemovedWidth, FontSize));
            var container = new InlineUIContainer(child);
            var target = new TextBlock { FontSize = FontSize };
            target.Inlines.Add(new Run("A"));
            target.Inlines.Add(container);
            target.Inlines.Add(new Run("B"));
            child.Callback = () => target.Inlines.Remove(container);

            Layout(target);
            var commands = Draw(target);

            await Assert.That(container.Parent).IsNull();
            await Assert.That(child.Parent).IsEqualTo(container);
            await Assert.That(target.IsAncestorOf(child)).IsFalse();
            await Assert.That(VisualTreeHelper.GetChildrenCount(target)).IsEqualTo(0);
            await Assert.That(child.Arranges).IsEqualTo(0);
            await Assert.That(child.Draws).IsEqualTo(0);
            await Assert.That(target.Text).IsEqualTo("AB");
            await Assert.That(target.DesiredSize.Width).IsEqualTo(FontSize * SurroundingTextFragmentCount);
            await Assert.That(ConcatenateText(commands)).IsEqualTo("AB");
            var totalCommandWidth = 0.0;
            foreach (var command in commands)
            {
                totalCommandWidth += command.Text.Width;
            }

            await Assert.That(totalCommandWidth).IsEqualTo(FontSize * SurroundingTextFragmentCount);
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Measures and arranges against the same available viewport.</summary>
    /// <param name="target">The block to lay out.</param>
    private static void Layout(TextBlock target)
    {
        target.Measure(new(Extent, Extent));
        target.Arrange(new(0, 0, Extent, Extent));
    }

    /// <summary>Records the production text drawing and visits any retained child visuals.</summary>
    /// <param name="target">The arranged block.</param>
    /// <returns>The retained text commands in visual order.</returns>
    private static List<FormattedTextDrawCommand> Draw(TextBlock target)
    {
        using var drawing = new DrawingRecorder();
        target.RenderDrawing(drawing);
        RenderChildren(target);
        var commands = new List<FormattedTextDrawCommand>();
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand formattedText)
            {
                commands.Add(formattedText);
            }
        }

        return commands;

        void RenderChildren(Visual parent)
        {
            foreach (var child in parent.DrawingChildren)
            {
                child.RenderDrawing(drawing);
                RenderChildren(child);
            }
        }
    }

    /// <summary>Combines formatted command text in drawing order.</summary>
    /// <param name="commands">The commands to combine.</param>
    /// <returns>The combined text.</returns>
    private static string ConcatenateText(IEnumerable<FormattedTextDrawCommand> commands)
    {
        var text = new System.Text.StringBuilder();
        foreach (var command in commands)
        {
            _ = text.Append(command.Text.Text);
        }

        return text.ToString();
    }

    /// <summary>A deterministic backend with one application callback during text measurement.</summary>
    private sealed class CallbackMeasurer : IFormattedTextMeasurer, RPF.Media.ITextBaselineProvider
    {
        /// <summary>Gets or sets the callback consumed by the next measurement.</summary>
        internal Action? Callback { get; set; }

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize)
        {
            var callback = Callback;
            Callback = null;
            callback?.Invoke();
            return new(text.Length * fontSize, fontSize);
        }

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize, Typeface typeface) => Measure(text, fontSize);

        /// <inheritdoc/>
        public double MeasureBaseline(string text, double fontSize, Typeface typeface) => fontSize;
    }

    /// <summary>Records actual layout and drawing while permitting a one-shot measuring callback.</summary>
    /// <param name="size">The child's intrinsic size.</param>
    private sealed class CallbackChild(Size size) : FrameworkElement
    {
        /// <summary>Gets or sets the callback consumed by the next measurement.</summary>
        internal Action? Callback { get; set; }

        /// <summary>Gets the number of actual measurement callbacks.</summary>
        internal int Measures { get; private set; }

        /// <summary>Gets the number of actual arrangement callbacks.</summary>
        internal int Arranges { get; private set; }

        /// <summary>Gets the number of retained drawing callbacks.</summary>
        internal int Draws { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize)
        {
            Measures++;
            var callback = Callback;
            Callback = null;
            callback?.Invoke();
            return size;
        }

        /// <inheritdoc/>
        protected override void ArrangeCore(Size finalSize) => Arranges++;

        /// <inheritdoc/>
        protected override void OnRender(DrawingContext drawingContext)
        {
            Draws++;
            drawingContext.DrawRectangle(Brushes.Blue, null, new(default, RenderSize));
        }
    }
}
