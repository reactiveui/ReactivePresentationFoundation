// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks wrapping, embedded-object exclusions and drawing reentry for character fills.</summary>
public sealed partial class TextBlockBackgroundTests
{
    /// <summary>Places each fill relative to its own ascent on the common baseline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrappedMixedSizesUseEachRunBaselineAndHeight()
    {
        const int ExpectedCommands = 6;
        const double LargeFontSize = 20;
        const double LineWidth = 30;
        const double SmallTop = 7.5;
        var target = new TextBlock { FontSize = FontSize, TextWrapping = TextWrapping.Wrap };
        target.Inlines.Add(new Run("A") { Background = Brushes.Red });
        target.Inlines.Add(new Run("B") { FontSize = LargeFontSize, Background = Brushes.Blue });
        target.Inlines.Add(new Run("C") { Background = Brushes.Yellow });
        Layout(target, LineWidth);
        var commands = Draw(target);
        await Assert.That(commands.Count).IsEqualTo(ExpectedCommands);
        await Assert.That(((RectangleDrawCommand)commands[0]).Rect).IsEqualTo(new(0, SmallTop, FontSize, FontSize));
        await Assert.That(((RectangleDrawCommand)commands[2]).Rect).IsEqualTo(new(FontSize, 0, LargeFontSize, LargeFontSize));
        await Assert.That(((RectangleDrawCommand)commands[4]).Rect).IsEqualTo(new(0, LargeFontSize, FontSize, FontSize));
        await Assert.That(target.DesiredSize).IsEqualTo(new(LineWidth, LargeFontSize + FontSize));
    }

    /// <summary>Paints host and character fills in independent coordinate extents.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostFillPrecedesRunFillAndDoesNotBecomeItsBackground()
    {
        const int ExpectedCommands = 4;
        var target = new TextBlock { FontSize = FontSize, Background = Brushes.Green };
        target.Inlines.Add(new Run("A") { Background = Brushes.Red });
        target.Inlines.Add(new Run("B"));
        Layout(target);
        var commands = Draw(target);
        await Assert.That(commands.Count).IsEqualTo(ExpectedCommands);
        await Assert.That(((RectangleDrawCommand)commands[0]).Brush).IsEqualTo(Brushes.Green);
        await Assert.That(((RectangleDrawCommand)commands[1]).Brush).IsEqualTo(Brushes.Red);
        await Assert.That(((RectangleDrawCommand)commands[1]).Rect.Width).IsEqualTo(FontSize);
        await Assert.That(((FormattedTextDrawCommand)commands[3]).Text.Text).IsEqualTo("B");
    }

    /// <summary>Leaves embedded objects to their own visual rather than painting character fills.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmbeddedObjectDoesNotEmitCharacterBackground()
    {
        var child = new Border { Width = FontSize, Height = FontSize };
        var target = new TextBlock(new InlineUIContainer(child) { Background = Brushes.Red }) { FontSize = FontSize };
        Layout(target);
        foreach (var command in Draw(target))
        {
            await Assert.That(command is RectangleDrawCommand).IsFalse();
        }

        await Assert.That(child.IsArrangeValid).IsTrue();
    }

    /// <summary>Stops stale glyph publication when a background callback changes the source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackgroundDrawReentryDoesNotPublishStaleText()
    {
        var run = new Run("A") { Background = Brushes.Red };
        var target = new BackgroundRenderProbe(run) { FontSize = FontSize };
        Layout(target);
        using var drawing = new ReentrantBackgroundRecorder(() => run.Background = Brushes.Blue);
        target.DrawDirect(drawing);
        await Assert.That(drawing.Commands.Count).IsEqualTo(1);
        await Assert.That(drawing.Commands[0]).IsTypeOf<RectangleDrawCommand>();
        Layout(target);
        await Assert.That(((RectangleDrawCommand)Draw(target)[0]).Brush).IsEqualTo(Brushes.Blue);
    }

    /// <summary>Exposes the protected render callback without retained-command replay.</summary>
    /// <param name="inline">The initial inline.</param>
    private sealed class BackgroundRenderProbe(Inline inline) : TextBlock(inline)
    {
        /// <summary>Calls the production rendering override directly.</summary>
        /// <param name="drawingContext">The callback-observing drawing context.</param>
        internal void DrawDirect(DrawingContext drawingContext) => OnRender(drawingContext);
    }

    /// <summary>Runs one callback from the background drawing boundary.</summary>
    /// <param name="callback">The formatting mutation.</param>
    private sealed class ReentrantBackgroundRecorder(Action callback) : DrawingRecorder
    {
        /// <summary>Tracks whether the callback has already run.</summary>
        private bool _invoked;

        /// <inheritdoc/>
        public override void DrawRectangle(Brush? brush, Pen? pen, Rect rectangle)
        {
            base.DrawRectangle(brush, pen, rectangle);
            if (_invoked)
            {
                return;
            }

            _invoked = true;
            callback();
        }
    }
}
