// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks drawing state scopes through the public recording and retained query APIs.</summary>
public sealed class DrawingStateScopeTests
{
    /// <summary>The translation distance.</summary>
    private const double Offset = 20;

    /// <summary>The scale factor.</summary>
    private const double Scale = 2;

    /// <summary>The rectangle extent.</summary>
    private const double Size = 10;

    /// <summary>The translucent group opacity.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The drawing rectangle.</summary>
    private static readonly Rect Rectangle = new(0, 0, Size, Size);

    /// <summary>The translated rectangle.</summary>
    private static readonly Rect Translated = new(Offset, 0, Size, Size);

    /// <summary>State methods have canonical abstract signatures.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StateMethodsAreCanonicalAbstractMembers()
    {
        var type = typeof(DrawingContext);
        var transform = type.GetMethod(nameof(DrawingContext.PushTransform), [typeof(Transform)]);
        var opacity = type.GetMethod(nameof(DrawingContext.PushOpacity), [typeof(double)]);
        var animated = type.GetMethod(nameof(DrawingContext.PushOpacity), [typeof(double), typeof(AnimationClock)]);
        var methods = Array.FindAll(
            type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly),
            static method => method.Name is nameof(DrawingContext.PushTransform) or nameof(DrawingContext.PushOpacity));
        await Assert.That(transform is { IsAbstract: true, IsVirtual: true }).IsTrue();
        await Assert.That(opacity is { IsAbstract: true, IsVirtual: true }).IsTrue();
        await Assert.That(animated is { IsAbstract: true, IsVirtual: true }).IsTrue();
        await Assert.That(Array.TrueForAll(methods, static method => method.ReturnType == typeof(void))).IsTrue();
    }

    /// <summary>Null and identity scopes remain paired and close balances outstanding scopes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoOpScopesPairAndCloseBalancesOutstandingScopes()
    {
        var visual = new DrawingVisual();
        var context = visual.RenderOpen();
        context.PushTransform(null);
        context.PushTransform(Transform.Identity);
        context.PushOpacity(1);
        context.Pop();
        context.Pop();
        context.Pop();
        var underflow = CaptureFailure(context.Pop);
        context.PushTransform(new TranslateTransform(Offset, 0));
        context.PushOpacity(HalfOpacity);
        context.DrawRectangle(Brushes.Red, null, Rectangle);
        context.Close();
        var closedPush = CaptureFailure(() => context.PushTransform(null));
        var closedPop = CaptureFailure(context.Pop);
        await Assert.That(underflow is InvalidOperationException).IsTrue();
        await Assert.That(closedPush is ObjectDisposedException && closedPop is ObjectDisposedException).IsTrue();
        await Assert.That(visual.ContentBounds).IsEqualTo(Translated);
    }

    /// <summary>Nested transforms apply inner scale before outer translation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedTransformsPreserveCoordinateOrder()
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.PushTransform(new TranslateTransform(Offset, 0));
            context.PushTransform(new ScaleTransform(Scale, Scale));
            context.DrawRectangle(Brushes.Red, null, Rectangle);
        }

        var expected = new Rect(Offset, 0, Rectangle.Width * Scale, Rectangle.Height * Scale);
        await Assert.That(visual.ContentBounds).IsEqualTo(expected);
        await Assert.That(VisualTreeHelper.HitTest(visual, new(Offset + 1, 1))?.VisualHit).IsSameReferenceAs(visual);
        await Assert.That(VisualTreeHelper.HitTest(visual, new(1, 1))).IsNull();
    }

    /// <summary>Clips are captured in the coordinates active at their push.</summary>
    /// <param name="clipFirst">Whether the clip precedes the transform.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ClipCoordinatesFollowPushOrder(bool clipFirst)
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            if (clipFirst)
            {
                context.PushClip(new RectangleGeometry(Rectangle));
                context.PushTransform(new TranslateTransform(Offset, 0));
            }
            else
            {
                context.PushTransform(new TranslateTransform(Offset, 0));
                context.PushClip(new RectangleGeometry(Rectangle));
            }

            context.DrawRectangle(Brushes.Red, null, Rectangle);
        }

        var hit = VisualTreeHelper.HitTest(visual, new(Offset + 1, 1));
        await Assert.That(hit is not null).IsEqualTo(!clipFirst);
        await Assert.That(visual.ContentBounds.IsEmpty).IsEqualTo(clipFirst);
    }

    /// <summary>Queries share transform identity and live mutations refresh retained ink.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LiveTransformRefreshesInkAndQuerySharesResource()
    {
        var transform = new TranslateTransform();
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.PushTransform(transform);
            context.PushOpacity(HalfOpacity);
            context.DrawRectangle(Brushes.Red, null, Rectangle);
        }

        var snapshot = visual.Drawing!;
        var transformScope = (DrawingGroup)snapshot.Children[0];
        var opacityScope = (DrawingGroup)transformScope.Children[0];
        var invalidations = 0;
        visual.Invalidated += (_, _) => invalidations++;
        transform.X = Offset;
        var refreshed = invalidations > 0;
        var movedBounds = visual.ContentBounds;
        var oldHit = VisualTreeHelper.HitTest(visual, new(1, 1));
        var newHit = VisualTreeHelper.HitTest(visual, new(Offset + 1, 1));
        visual.RenderOpen().Close();
        invalidations = 0;
        transform.X = 0;
        await Assert.That(transformScope.Transform).IsSameReferenceAs(transform);
        await Assert.That(opacityScope.Opacity).IsEqualTo(HalfOpacity);
        await Assert.That(refreshed).IsTrue();
        await Assert.That(movedBounds).IsEqualTo(Translated);
        await Assert.That(oldHit).IsNull();
        await Assert.That(newHit?.VisualHit).IsSameReferenceAs(visual);
        await Assert.That(invalidations).IsEqualTo(0);
    }

    /// <summary>Foreign access is rejected before either null state validation or closed state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignStateOperationsCannotMutateOrCloseRecorder()
    {
        var recorder = new DrawingRecorder();
        Exception? foreignPush = null;
        Exception? foreignClosed = null;
        var worker = new Thread(() => foreignPush = CaptureFailure(() => recorder.PushTransform(null)));
        worker.Start();
        worker.Join();
        recorder.PushOpacity(1);
        recorder.Pop();
        recorder.Close();
        worker = new(() => foreignClosed = CaptureFailure(recorder.Pop));
        worker.Start();
        worker.Join();
        await Assert.That(foreignPush is InvalidOperationException).IsTrue();
        await Assert.That(foreignClosed is InvalidOperationException).IsTrue();
    }

    /// <summary>Captures failure while keeping dispatcher operations synchronous.</summary>
    /// <param name="operation">The owner or foreign operation.</param>
    /// <returns>The observed exception.</returns>
    private static Exception? CaptureFailure(Action operation)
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
