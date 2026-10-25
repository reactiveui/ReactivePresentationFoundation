// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks state validation, live queries and scaled stroke semantics.</summary>
public sealed class DrawingStateScopeEdgeTests
{
    /// <summary>The base opacity.</summary>
    private const double BaseOpacity = 0.75;

    /// <summary>The animated opacity.</summary>
    private const double AnimatedOpacity = 0.25;

    /// <summary>The line length.</summary>
    private const int Length = 10;

    /// <summary>The horizontal scale.</summary>
    private const int Scale = 3;

    /// <summary>The stroke thickness.</summary>
    private const int Thickness = 2;

    /// <summary>The balanced opacity scope and its drawing command.</summary>
    private const int ScopeCommandCount = 3;

    /// <summary>A rejected clock does not consume a scope; null clocks preserve the supplied opacity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrongClockDoesNotConsumeScopeAndNullClockPreservesBase()
    {
        DrawingRecorder recorder = new();
        var wrong = new RectAnimation().CreateClock();
        var failure = Capture(() => recorder.PushOpacity(BaseOpacity, wrong));
        var underflow = Capture(recorder.Pop);
        recorder.PushOpacity(BaseOpacity, null);
        recorder.DrawRectangle(Brushes.Red, null, new(0, 0, Length, Length));
        recorder.Pop();
        var commands = recorder.Commands.Count;
        recorder.Close();
        await Assert.That(failure is ArgumentException).IsTrue();
        await Assert.That(underflow is InvalidOperationException).IsTrue();
        await Assert.That(commands).IsEqualTo(ScopeCommandCount);
    }

    /// <summary>DrawingGroup recording preserves opacity clocks and query base values independently.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GroupOpenRetainsOpacityClockAndStopsToItsBase()
    {
        var clock = new DoubleAnimation { From = AnimatedOpacity, To = AnimatedOpacity }.CreateClock();
        clock.Controller!.Begin();
        clock.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        DrawingGroup group = new();
        using (var context = group.Open())
        {
            context.PushOpacity(BaseOpacity, clock);
            context.DrawRectangle(Brushes.Red, null, new(0, 0, Length, Length));
        }

        var scope = (DrawingGroup)group.Children[0];
        var active = scope.Opacity;
        clock.Controller.Stop();
        GradientAnimationClockTests.PumpAnimationTick();
        var stopped = scope.Opacity;
        await Assert.That(active).IsEqualTo(AnimatedOpacity);
        await Assert.That(stopped).IsEqualTo(BaseOpacity);
    }

    /// <summary>Inverse point tests preserve stroke width under nonuniform state transforms.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScaledLineStrokeUsesOriginalShapeCoordinates()
    {
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.PushTransform(new ScaleTransform(Scale, Thickness));
            context.DrawLine(new(Brushes.Red, Thickness), new(0, 0), new(Length, 0));
        }

        var inside = VisualTreeHelper.HitTest(visual, new(Length, 1));
        var outside = VisualTreeHelper.HitTest(visual, new(Length, Scale));
        await Assert.That(inside?.VisualHit).IsSameReferenceAs(visual);
        await Assert.That(outside).IsNull();
    }

    /// <summary>Captures an operation synchronously on its owner thread.</summary>
    /// <param name="operation">The operation.</param>
    /// <returns>The actual failure, or null.</returns>
    private static Exception? Capture(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}
