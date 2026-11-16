// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Pins FlowDirection to dotnet/wpf v11.0.0: an element whose direction differs from its visual parent is mirrored about its center line.</summary>
public sealed class FlowDirectionTests
{
    /// <summary>The tolerance of the comparisons of computed values.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>The width of the first child.</summary>
    private const double FirstWidth = 20;

    /// <summary>The width of the second child.</summary>
    private const double SecondWidth = 30;

    /// <summary>The height of the children.</summary>
    private const double ChildHeight = 10;

    /// <summary>The offset of the element in its canvas.</summary>
    private const double Offset = 10;

    /// <summary>The size of the canvas.</summary>
    private const double CanvasSize = 200;

    /// <summary>The total width of both children.</summary>
    private const double TotalWidth = FirstWidth + SecondWidth;

    /// <summary>The range of the slider.</summary>
    private const double SliderMaximum = 10;

    /// <summary>The value of the slider before a key is pressed.</summary>
    private const double SliderStart = 5;

    /// <summary>An element that is right to left in a left to right parent is mirrored about its width.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightToLeftElementInLeftToRightParentIsMirrored()
    {
        var (canvas, element) = CreateCanvasWith(new Border { Width = FirstWidth, Height = ChildHeight, FlowDirection = FlowDirection.RightToLeft });
        await Assert.That(VisualTreeHelper.GetTransform(element).Value).IsEqualTo(new(-1, 0, 0, 1, FirstWidth, 0));
        var left = element.TranslatePoint(default, canvas);
        var right = element.TranslatePoint(new(FirstWidth, 0), canvas);
        await Assert.That(left.X).IsEqualTo(Offset + FirstWidth).Within(Tolerance);
        await Assert.That(right.X).IsEqualTo(Offset).Within(Tolerance);
    }

    /// <summary>Elements with the same direction as their parent are not mirrored again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DescendantsOfAMirroredElementAreNotMirroredAgain()
    {
        var child = new Border { Width = FirstWidth, Height = ChildHeight };
        var (_, element) = CreateCanvasWith(new Border { Child = child, FlowDirection = FlowDirection.RightToLeft });
        await Assert.That(VisualTreeHelper.GetTransform(element)).IsNotNull();
        await Assert.That(VisualTreeHelper.GetTransform(child)).IsNull();

        child.FlowDirection = FlowDirection.LeftToRight;
        element.Measure(new(CanvasSize, CanvasSize));
        element.Arrange(new(Offset, Offset, FirstWidth, ChildHeight));
        await Assert.That(VisualTreeHelper.GetTransform(child)).IsNotNull();
    }

    /// <summary>A horizontal stack panel that flows right to left puts its first child at the right.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StackPanelPlacesTheFirstChildAtTheRight()
    {
        var first = new Border { Width = FirstWidth, Height = ChildHeight };
        var second = new Border { Width = SecondWidth, Height = ChildHeight };
        var panel = new StackPanel { Orientation = Orientation.Horizontal, FlowDirection = FlowDirection.RightToLeft };
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        var (canvas, _) = CreateCanvasWith(panel);
        var firstLeft = first.TranslatePoint(default, canvas).X;
        var firstRight = first.TranslatePoint(new(FirstWidth, 0), canvas).X;
        var secondRight = second.TranslatePoint(new(SecondWidth, 0), canvas).X;
        await Assert.That(firstLeft).IsEqualTo(Offset + TotalWidth).Within(Tolerance);
        await Assert.That(firstRight).IsEqualTo(Offset + SecondWidth).Within(Tolerance);
        await Assert.That(secondRight).IsEqualTo(Offset).Within(Tolerance);
    }

    /// <summary>Clearing the direction removes the mirror transform after the next arrange.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingTheDirectionUpdatesTheMirror()
    {
        var (canvas, element) = CreateCanvasWith(new Border { Width = FirstWidth, Height = ChildHeight, FlowDirection = FlowDirection.RightToLeft });
        element.FlowDirection = FlowDirection.LeftToRight;
        canvas.Measure(new(CanvasSize, CanvasSize));
        canvas.Arrange(new(0, 0, CanvasSize, CanvasSize));
        await Assert.That(VisualTreeHelper.GetTransform(element)).IsNull();
    }

    /// <summary>A mirrored element that clips to its bounds carries the mirror in its clip so that the clip stays in the parent's space.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MirroredClipCarriesTheMirrorTransform()
    {
        var (_, element) = CreateCanvasWith(new Border { Width = FirstWidth, Height = ChildHeight, ClipToBounds = true, FlowDirection = FlowDirection.RightToLeft });
        var clip = VisualTreeHelper.GetClip(element);
        await Assert.That(clip).IsNotNull();
        await Assert.That(clip!.Transform!.Value).IsEqualTo(new(-1, 0, 0, 1, FirstWidth, 0));
    }

    /// <summary>The left and right keys of a horizontal slider swap in a right to left slider.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SliderKeysAreInvertedWhenFlowingRightToLeft()
    {
        var slider = new Slider { Minimum = 0, Maximum = SliderMaximum, Value = SliderStart, FlowDirection = FlowDirection.RightToLeft };
        slider.RaiseEvent(new KeyEventArgs(Key.Right) { RoutedEvent = UIElement.KeyDownEvent });
        await Assert.That(slider.Value).IsLessThan(SliderStart);
        slider.Value = SliderStart;
        slider.RaiseEvent(new KeyEventArgs(Key.Left) { RoutedEvent = UIElement.KeyDownEvent });
        await Assert.That(slider.Value).IsGreaterThan(SliderStart);
    }

    /// <summary>Creates a canvas with an element at an offset and lays it out.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The canvas and the element.</returns>
    private static (Canvas Canvas, FrameworkElement Element) CreateCanvasWith(FrameworkElement element)
    {
        var canvas = new Canvas();
        Canvas.SetLeft(element, Offset);
        Canvas.SetTop(element, Offset);
        _ = canvas.Children.Add(element);
        canvas.Measure(new(CanvasSize, CanvasSize));
        canvas.Arrange(new(0, 0, CanvasSize, CanvasSize));
        return (canvas, element);
    }
}
