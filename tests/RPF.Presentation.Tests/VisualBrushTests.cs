// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks retained visual brush content and Freezable contracts.</summary>
public sealed class VisualBrushTests
{
    /// <summary>Checks dependency property defaults and empty content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsHaveNullVisualAndAutomaticLayoutRequested()
    {
        var brush = new VisualBrush();
        await Assert.That(brush.Visual).IsNull();
        await Assert.That(brush.AutoLayoutContent).IsTrue();
        await Assert.That(VisualBrush.VisualProperty.GetMetadata(typeof(VisualBrush)).DefaultValue).IsNull();
        await Assert.That((bool)VisualBrush.AutoLayoutContentProperty.GetMetadata(typeof(VisualBrush)).DefaultValue!).IsTrue();
        await Assert.That(ReadContentBounds(brush)).IsEqualTo(Rect.Empty);
        await Assert.That(ReadContentBounds(new(null))).IsEqualTo(Rect.Empty);
    }

    /// <summary>Checks typed copies retain the visual and clone mutable transforms.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypedClonesRetainVisualAndCopyTransform()
    {
        const double initialOffset = 7;
        const double updatedOffset = 13;
        var visual = new DrawingVisual();
        var transform = new TranslateTransform(initialOffset, initialOffset);
        var brush = new VisualBrush(visual) { AutoLayoutContent = false, Transform = transform };
        VisualBrush clone = brush.Clone();
        VisualBrush current = brush.CloneCurrentValue();
        await Assert.That(ReferenceEquals(clone.Visual, visual)).IsTrue();
        await Assert.That(ReferenceEquals(current.Visual, visual)).IsTrue();
        await Assert.That(clone.AutoLayoutContent).IsFalse();
        await Assert.That(current.AutoLayoutContent).IsFalse();
        await Assert.That(clone.IsFrozen).IsFalse();
        await Assert.That(current.IsFrozen).IsFalse();
        await Assert.That(ReferenceEquals(clone.Transform, transform)).IsFalse();
        await Assert.That(ReferenceEquals(current.Transform, transform)).IsFalse();
        await Assert.That(ReferenceEquals(clone.Transform, current.Transform)).IsFalse();
        ((TranslateTransform)clone.Transform!).X = updatedOffset;
        await Assert.That(transform.X).IsEqualTo(initialOffset);
        await Assert.That(((TranslateTransform)current.Transform!).X).IsEqualTo(initialOffset);
    }

    /// <summary>Checks that live visual content prevents freezing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyBrushFreezesButLiveVisualCannotFreeze()
    {
        var empty = new VisualBrush();
        await Assert.That(empty.CanFreeze).IsTrue();
        empty.Freeze();
        await Assert.That(empty.IsFrozen).IsTrue();
        var live = new VisualBrush(new DrawingVisual());
        await Assert.That(live.CanFreeze).IsFalse();
        await Assert.That(() => live.Freeze()).Throws<InvalidOperationException>();
        await Assert.That(live.IsFrozen).IsFalse();
        live.Visual = null;
        await Assert.That(live.CanFreeze).IsTrue();
    }

    /// <summary>Checks that the bounds hook reads current retained drawing content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentBoundsFollowRetainedDrawing()
    {
        const double contentX = -7;
        const double contentY = 11;
        const double contentWidth = 23;
        const double contentHeight = 31;
        var visual = new DrawingVisual();
        var brush = new VisualBrush(visual);
        await Assert.That(ReadContentBounds(brush)).IsEqualTo(Rect.Empty);
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawRectangle(new SolidColorBrush(Colors.Red), null, new(contentX, contentY, contentWidth, contentHeight));
        }

        await Assert.That(ReadContentBounds(brush)).IsEqualTo(visual.ContentBounds);
        await Assert.That(ReadContentBounds(brush)).IsEqualTo(new(contentX, contentY, contentWidth, contentHeight));
        visual.RenderOpen().Close();
        await Assert.That(ReadContentBounds(brush)).IsEqualTo(Rect.Empty);
    }

    /// <summary>Invokes the protected bounds hook on the sealed brush.</summary>
    /// <param name="brush">The brush to inspect.</param>
    /// <returns>The reported content bounds.</returns>
    private static Rect ReadContentBounds(VisualBrush brush)
    {
        var method = typeof(VisualBrush).GetMethod("GetContentBounds", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!;
        object?[] arguments = [null];
        _ = method.Invoke(brush, arguments);
        return (Rect)arguments[0]!;
    }
}
