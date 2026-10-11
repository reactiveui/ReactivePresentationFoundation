// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that pointer motion makes the deepest enabled element under the pointer the one the mouse is directly over, as in WPF.</summary>
[NotInParallel]
public sealed class MouseDirectlyOverTests
{
    /// <summary>The size of the outer element.</summary>
    private const double OuterSize = 40;

    /// <summary>The offset of the inner element in the outer one.</summary>
    private const double InnerOffset = 10;

    /// <summary>The size of the inner element.</summary>
    private const double InnerSize = 20;

    /// <summary>A pointer position inside the inner element, relative to the outer one.</summary>
    private static readonly Point InsideInner = new(15, 18);

    /// <summary>Motion dispatched to an element is raised from the enabled descendant under the pointer, and its ancestors report the mouse over them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MotionComesFromTheDeepestElementUnderThePointer()
    {
        var (outer, inner) = Create();
        object? source = null;
        outer.MouseMove += (_, e) => source = e.OriginalSource;

        outer.DispatchPointerMoved(InsideInner);

        await Assert.That(Mouse.DirectlyOver).IsSameReferenceAs(inner);
        await Assert.That(source).IsSameReferenceAs(inner);
        await Assert.That((outer.IsMouseOver, outer.IsMouseDirectlyOver, inner.IsMouseDirectlyOver)).IsEqualTo((true, false, true));
        await Assert.That(Mouse.GetPosition(inner)).IsEqualTo(new(InsideInner.X - InnerOffset, InsideInner.Y - InnerOffset));
    }

    /// <summary>A disabled descendant takes no input, so the pointer is over the element below it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ADisabledDescendantIsSkipped()
    {
        var (outer, inner) = Create();
        inner.IsEnabled = false;

        outer.DispatchPointerMoved(InsideInner);

        await Assert.That(Mouse.DirectlyOver).IsSameReferenceAs(outer);
        await Assert.That(inner.IsMouseOver).IsFalse();
    }

    /// <summary>While the mouse is captured, motion stays on the element it is dispatched to.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ACapturedPointerStaysOnTheElement()
    {
        var (outer, _) = Create();
        _ = outer.CaptureMouse();
        try
        {
            outer.DispatchPointerMoved(InsideInner);

            await Assert.That(Mouse.DirectlyOver).IsSameReferenceAs(outer);
        }
        finally
        {
            outer.ReleaseMouseCapture();
        }
    }

    /// <summary>Creates an arranged element with an enabled, hit-testable element inside it.</summary>
    /// <returns>The outer and inner elements.</returns>
    private static (Border Outer, Border Inner) Create()
    {
        var inner = new Border
        {
            Background = Brushes.Red,
            Width = InnerSize,
            Height = InnerSize,
            Margin = new(InnerOffset, InnerOffset, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var outer = new Border { Background = Brushes.Blue, Child = inner };
        outer.Measure(new(OuterSize, OuterSize));
        outer.Arrange(new(0, 0, OuterSize, OuterSize));
        return (outer, inner);
    }
}
