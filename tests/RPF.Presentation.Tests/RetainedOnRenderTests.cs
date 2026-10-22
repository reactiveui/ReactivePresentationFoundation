// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Exercises transactional retained element rendering.</summary>
public sealed class RetainedOnRenderTests
{
    /// <summary>The initial render width.</summary>
    private const double InitialWidth = 20;

    /// <summary>The initial render height.</summary>
    private const double InitialHeight = 30;

    /// <summary>The replacement render width.</summary>
    private const double ReplacementWidth = 40;

    /// <summary>The replacement render height.</summary>
    private const double ReplacementHeight = 50;

    /// <summary>The callback count after recording a replacement.</summary>
    private const int ReplacementRenderCount = 2;

    /// <summary>The callback count after a third recording attempt.</summary>
    private const int ThirdRenderCount = 3;

    /// <summary>Bounds queries and painting share the same completed callback.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task BoundsAndPlaybackShareSnapshot()
    {
        var element = new InkElement { RenderSize = new(InitialWidth, InitialHeight) };
        await Assert.That(VisualTreeHelper.GetContentBounds(element)).IsEqualTo(new(0, 0, InitialWidth, InitialHeight));
        using DrawingRecorder drawing = new();
        element.RenderDrawing(drawing);
        await Assert.That(drawing.Commands.Count).IsEqualTo(1);
        await Assert.That(element.RenderCount).IsEqualTo(1);
        element.InvalidateVisual();
        _ = VisualTreeHelper.GetContentBounds(element);
        await Assert.That(element.RenderCount).IsEqualTo(ReplacementRenderCount);
        element.RenderSize = new(ReplacementWidth, ReplacementHeight);
        await Assert.That(VisualTreeHelper.GetContentBounds(element)).IsEqualTo(new(0, 0, ReplacementWidth, ReplacementHeight));
        await Assert.That(element.RenderCount).IsEqualTo(ThirdRenderCount);
    }

    /// <summary>Hidden content keeps its last ink until it becomes visible again.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task HiddenContentRetainsInkWithoutRecording()
    {
        var element = new InkElement { RenderSize = new(InitialWidth, InitialHeight) };
        _ = VisualTreeHelper.GetContentBounds(element);
        element.Visibility = Visibility.Hidden;
        element.RenderSize = new(ReplacementWidth, ReplacementHeight);
        await Assert.That(VisualTreeHelper.GetContentBounds(element)).IsEqualTo(new(0, 0, InitialWidth, InitialHeight));
        using DrawingRecorder hidden = new();
        element.RenderDrawing(hidden);
        await Assert.That(hidden.Commands.Count).IsEqualTo(0);
        await Assert.That(element.RenderCount).IsEqualTo(1);
        element.Visibility = Visibility.Visible;
        await Assert.That(VisualTreeHelper.GetContentBounds(element)).IsEqualTo(new(0, 0, ReplacementWidth, ReplacementHeight));
        await Assert.That(element.RenderCount).IsEqualTo(ReplacementRenderCount);
    }

    /// <summary>Exceptions do not publish a partially recorded replacement.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task FailedRecordingCanRecover()
    {
        var element = new InkElement { RenderSize = new(InitialWidth, InitialHeight) };
        _ = VisualTreeHelper.GetContentBounds(element);
        element.Fail = true;
        element.InvalidateVisual();
        await Assert.That(() => VisualTreeHelper.GetContentBounds(element)).Throws<InvalidOperationException>();
        element.Visibility = Visibility.Hidden;
        await Assert.That(VisualTreeHelper.GetContentBounds(element)).IsEqualTo(new(0, 0, InitialWidth, InitialHeight));
        element.Fail = false;
        element.Visibility = Visibility.Visible;
        _ = VisualTreeHelper.GetContentBounds(element);
        await Assert.That(element.RenderCount).IsEqualTo(ThirdRenderCount);
    }

    /// <summary>Recorded commands keep the brush identity rather than cloning paint.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task MutableBrushRemainsLive()
    {
        var element = new InkElement { RenderSize = new(InitialWidth, InitialHeight) };
        using DrawingRecorder first = new();
        element.RenderDrawing(first);
        element.Paint.Color = Colors.Blue;
        using DrawingRecorder second = new();
        element.RenderDrawing(second);
        await Assert.That(ReferenceEquals(first.Commands[0], second.Commands[0])).IsTrue();
        await Assert.That(element.Paint.Color).IsEqualTo(Colors.Blue);
        await Assert.That(element.RenderCount).IsEqualTo(1);
    }

    /// <summary>A completed callback publishes ink even when it requests a replacement.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task InvalidationDuringRecordingPublishesInkAndRemainsDirty()
    {
        var element = new InkElement { RenderSize = new(InitialWidth, InitialHeight) };
        element.AfterDrawing = () =>
        {
            element.AfterDrawing = null;
            element.RenderSize = new(ReplacementWidth, ReplacementHeight);
        };
        await Assert.That(VisualTreeHelper.GetContentBounds(element)).IsEqualTo(new(0, 0, InitialWidth, InitialHeight));
        await Assert.That(element.RenderCount).IsEqualTo(1);
        await Assert.That(VisualTreeHelper.GetContentBounds(element)).IsEqualTo(new(0, 0, ReplacementWidth, ReplacementHeight));
        await Assert.That(element.RenderCount).IsEqualTo(ReplacementRenderCount);
        _ = VisualTreeHelper.GetContentBounds(element);
        await Assert.That(element.RenderCount).IsEqualTo(ReplacementRenderCount);
    }

    /// <summary>Recursive rendering sees the previous completed stream.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task ReentrantRecordingUsesPreviousSnapshot()
    {
        var element = new InkElement { RenderSize = new(InitialWidth, InitialHeight) };
        using DrawingRecorder original = new();
        element.RenderDrawing(original);
        using DrawingRecorder recursive = new();
        element.AfterDrawing = () => element.RenderDrawing(recursive);
        element.RenderSize = new(ReplacementWidth, ReplacementHeight);
        using DrawingRecorder replacement = new();
        element.RenderDrawing(replacement);
        await Assert.That(element.RenderCount).IsEqualTo(ReplacementRenderCount);
        await Assert.That(recursive.Commands.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(original.Commands[0], recursive.Commands[0])).IsTrue();
        await Assert.That(ReferenceEquals(original.Commands[0], replacement.Commands[0])).IsFalse();
        await Assert.That(VisualTreeHelper.GetContentBounds(element)).IsEqualTo(new(0, 0, ReplacementWidth, ReplacementHeight));
        await Assert.That(element.RenderCount).IsEqualTo(ReplacementRenderCount);
    }

    /// <summary>A render callback with observable invocation count.</summary>
    private sealed class InkElement : UIElement
    {
        /// <summary>Gets the mutable paint.</summary>
        internal SolidColorBrush Paint { get; } = new(Colors.Red);

        /// <summary>Gets the callback count.</summary>
        internal int RenderCount { get; private set; }

        /// <summary>Gets or sets whether recording fails after emitting ink.</summary>
        internal bool Fail { get; set; }

        /// <summary>Gets or sets a callback invoked after recording ink.</summary>
        internal Action? AfterDrawing { get; set; }

        /// <inheritdoc/>
        protected override void OnRender(DrawingContext drawingContext)
        {
            RenderCount++;
            drawingContext.DrawRectangle(Paint, null, new(0, 0, RenderSize.Width, RenderSize.Height));
            AfterDrawing?.Invoke();
            if (!Fail)
            {
                return;
            }

            throw new InvalidOperationException("Recording failed.");
        }
    }
}
