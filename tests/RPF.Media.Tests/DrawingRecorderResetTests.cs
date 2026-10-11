// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Media.Tests;

/// <summary>Checks that a reset recorder records a new drawing, and that only a plain recorder can be reset.</summary>
public sealed class DrawingRecorderResetTests
{
    /// <summary>The opacity pushed by the tests.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The commands of one pushed opacity, one rectangle and the pop that closing adds.</summary>
    private const int PushDrawAndPop = 3;

    /// <summary>The rectangle drawn by the tests.</summary>
    private static readonly Rect Area = new(0, 0, 10, 10);

    /// <summary>A closed recorder that is reset is empty and records again, with balanced state scopes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AResetRecorderIsEmptyAndRecordsAgain()
    {
        using var recorder = new DrawingRecorder();
        recorder.PushOpacity(HalfOpacity);
        recorder.DrawRectangle(Brushes.Red, null, Area);
        recorder.Close();
        var closedCount = recorder.Commands.Count;

        recorder.Reset();
        var resetCount = recorder.Commands.Count;
        recorder.DrawRectangle(Brushes.Blue, null, Area);
        recorder.Close();

        await Assert.That(closedCount).IsEqualTo(PushDrawAndPop);
        await Assert.That(resetCount).IsEqualTo(0);
        await Assert.That(recorder.Commands.Count).IsEqualTo(1);
        await Assert.That(((RectangleDrawCommand)recorder.Commands[0]).Brush).IsSameReferenceAs(Brushes.Blue);
    }

    /// <summary>A reset forgets the scopes that were still open, so popping after it fails as on a new recorder.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AResetForgetsOpenScopes()
    {
        using var recorder = new DrawingRecorder();
        recorder.PushOpacity(HalfOpacity);
        recorder.Reset();

        await Assert.That(recorder.Pop).Throws<InvalidOperationException>();
    }

    /// <summary>A recorder that publishes a visual's drawing cannot be reset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARecorderThatPublishesADrawingCannotBeReset()
    {
        var visual = new DrawingVisual();
        var context = (DrawingRecorder)visual.RenderOpen();
        context.DrawRectangle(Brushes.Red, null, Area);

        await Assert.That(context.Reset).Throws<InvalidOperationException>();
        context.Close();
        await Assert.That(VisualTreeHelper.GetContentBounds(visual)).IsEqualTo(Area);
    }

    /// <summary>A recorder can only be reset on the thread that created it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AResetOnAnotherThreadFails()
    {
        using var recorder = new DrawingRecorder();
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                recorder.Reset();
            }
            catch (InvalidOperationException exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        thread.Join();

        await Assert.That(failure).IsNotNull();
    }
}
