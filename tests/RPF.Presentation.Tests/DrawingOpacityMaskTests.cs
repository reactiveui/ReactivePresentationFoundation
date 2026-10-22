// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks retained mask identity, pairing, access and geometric queries.</summary>
public sealed class DrawingOpacityMaskTests
{
    /// <summary>The geometric test extent.</summary>
    private const int Extent = 16;

    /// <summary>The sample coordinate inside the drawing.</summary>
    private const int Interior = 4;

    /// <summary>The translucent mask opacity.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The command count for two balanced scopes.</summary>
    private const int BalancedCommandCount = 4;

    /// <summary>Null masks consume a state scope and close balances outstanding masks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullMasksPairAndCloseBalancesScopes()
    {
        DrawingRecorder recorder = new();
        recorder.PushOpacityMask(null);
        recorder.Pop();
        var underflow = Capture(recorder.Pop);
        recorder.PushOpacityMask(null);
        recorder.Close();
        var closed = Capture(() => recorder.PushOpacityMask(null));
        var mask = typeof(DrawingContext).GetMethod(nameof(DrawingContext.PushOpacityMask), [typeof(Brush)])!;
        await Assert.That(recorder.Commands.Count).IsEqualTo(BalancedCommandCount);
        await Assert.That(recorder.Commands[0] is OpacityMaskDrawCommand { OpacityMask: null }).IsTrue();
        await Assert.That(recorder.Commands[BalancedCommandCount - 1] is PopDrawCommand).IsTrue();
        await Assert.That(underflow is InvalidOperationException).IsTrue();
        await Assert.That(closed is ObjectDisposedException).IsTrue();
        await Assert.That(mask.IsAbstract && mask.IsVirtual).IsTrue();
        await Assert.That(mask.GetParameters()[0].Name).IsEqualTo("opacityMask");
        await Assert.That(new NullabilityInfoContext().Create(mask.GetParameters()[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Mask queries preserve brush identity and transparent alpha does not erase geometric ink.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueryAndOpenRetainMaskIdentityWithoutChangingInk()
    {
        SolidColorBrush mask = new(Colors.Transparent);
        DrawingGroup group = new();
        using (var context = group.Open())
        {
            context.PushOpacityMask(mask);
            context.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
        }

        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.PushOpacityMask(mask);
            context.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
        }

        await Assert.That(((DrawingGroup)group.Children[0]).OpacityMask).IsSameReferenceAs(mask);
        await Assert.That(((DrawingGroup)visual.Drawing.Children[0]).OpacityMask).IsSameReferenceAs(mask);
        Rect expected = new(0, 0, Extent, Extent);
        await Assert.That(visual.ContentBounds).IsEqualTo(expected);
        await Assert.That(VisualTreeHelper.HitTest(visual, new(Interior, Interior))?.VisualHit).IsSameReferenceAs(visual);
    }

    /// <summary>Mask mutation invalidates retained content until that recording is retired.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutableMaskIsObservedAndRetired()
    {
        SolidColorBrush mask = new(Colors.Black);
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.PushOpacityMask(mask);
            context.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
        }

        var invalidations = 0;
        visual.Invalidated += (_, _) => invalidations++;
        mask.Opacity = HalfOpacity;
        var observed = invalidations > 0;
        visual.RenderOpen().Close();
        invalidations = 0;
        mask.Opacity = 1;
        await Assert.That(observed).IsTrue();
        await Assert.That(invalidations).IsEqualTo(0);
    }

    /// <summary>Thread checks precede closed checks and reject even a null mask.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignThreadCannotPushMaskBeforeOrAfterClose()
    {
        DrawingRecorder recorder = new();
        Exception? open = null;
        Exception? closed = null;
        Thread worker = new(() => open = Capture(() => recorder.PushOpacityMask(null)));
        worker.Start();
        worker.Join();
        recorder.Close();
        worker = new(() => closed = Capture(() => recorder.PushOpacityMask(null)));
        worker.Start();
        worker.Join();
        await Assert.That(open is InvalidOperationException).IsTrue();
        await Assert.That(closed is InvalidOperationException).IsTrue();
        await Assert.That(recorder.Commands.Count).IsEqualTo(0);
    }

    /// <summary>Captures synchronous failures without moving dispatcher operations.</summary>
    /// <param name="operation">The recording operation.</param>
    /// <returns>The captured exception.</returns>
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
