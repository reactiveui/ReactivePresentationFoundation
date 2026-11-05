// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Windows.Data;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks relative bindings change actual rasterized geometry and item colors.</summary>
public sealed class RelativeSourceRenderingTests
{
    /// <summary>The raster surface extent.</summary>
    private const int SurfaceExtent = 64;

    /// <summary>The initial square extent and item row height.</summary>
    private const int SmallExtent = 20;

    /// <summary>The expanded bound extent.</summary>
    private const int LargeExtent = 40;

    /// <summary>The sample inside an initial shape.</summary>
    private const int InsidePixel = 10;

    /// <summary>The sample admitted only by expanded geometry.</summary>
    private const int ExpandedPixel = 30;

    /// <summary>The first row's interior sample.</summary>
    private const int FirstRowPixel = 5;

    /// <summary>The second row's interior sample.</summary>
    private const int SecondRowPixel = 25;

    /// <summary>The third row's interior sample.</summary>
    private const int ThirdRowPixel = 45;

    /// <summary>Checks a Self binding updates both measured geometry and painted pixels.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task SelfBindingChangesSquarePixels()
    {
        var target = new Controls.Border
        {
            Width = SmallExtent, Background = Brushes.Red, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
        };
        _ = BindingOperations.SetBinding(target, FrameworkElement.HeightProperty, new Binding(nameof(FrameworkElement.Width)) { RelativeSource = RelativeSource.Self });
        using var before = Render(target);
        var beforeBounds = target.RenderSize;
        target.Width = LargeExtent;
        using var after = Render(target);
        await Assert.That(beforeBounds).IsEqualTo(new(SmallExtent, SmallExtent));
        await Assert.That(target.RenderSize).IsEqualTo(new(LargeExtent, LargeExtent));
        await Assert.That(before.GetPixel(InsidePixel, InsidePixel)).IsEqualTo(SKColors.Red);
        await Assert.That(before.GetPixel(ExpandedPixel, InsidePixel)).IsEqualTo(SKColors.White);
        await Assert.That(before.GetPixel(InsidePixel, ExpandedPixel)).IsEqualTo(SKColors.White);
        await Assert.That(after.GetPixel(ExpandedPixel, InsidePixel)).IsEqualTo(SKColors.Red);
        await Assert.That(after.GetPixel(InsidePixel, ExpandedPixel)).IsEqualTo(SKColors.Red);
    }

    /// <summary>Checks ancestor reparenting retains painted width until the binding is attached again.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task AncestorReparentingRetainsPaintedWidthUntilReattachment()
    {
        var target = new Controls.Border { Height = SmallExtent, Background = Brushes.Blue };
        var first = new Controls.Canvas { Width = SmallExtent, Height = SurfaceExtent, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        _ = first.Children.Add(target);
        var binding = new Binding(nameof(FrameworkElement.Width))
        {
            RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(Controls.Canvas), 1),
        };
        _ = BindingOperations.SetBinding(target, FrameworkElement.WidthProperty, binding);
        using var before = Render(first);
        var beforeBounds = target.RenderSize;
        first.Children.Remove(target);
        var second = new Controls.Canvas { Width = LargeExtent, Height = SurfaceExtent, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        _ = second.Children.Add(target);
        using var moved = Render(second);
        var movedBounds = target.RenderSize;
        var movedWidth = target.Width;
        BindingOperations.ClearBinding(target, FrameworkElement.WidthProperty);
        _ = BindingOperations.SetBinding(target, FrameworkElement.WidthProperty, binding);
        var reboundWidth = target.Width;
        using var rebound = Render(second);
        await Assert.That(beforeBounds).IsEqualTo(new(SmallExtent, SmallExtent));
        await Assert.That(movedBounds).IsEqualTo(new(SmallExtent, SmallExtent));
        await Assert.That(movedWidth).IsEqualTo(first.Width);
        await Assert.That(reboundWidth).IsEqualTo(second.Width);
        await Assert.That(target.RenderSize).IsEqualTo(new(LargeExtent, SmallExtent));
        await Assert.That(VisualTreeHelper.GetParent(target)).IsSameReferenceAs(second);
        await Assert.That(target.Width).IsEqualTo(second.Width);
        await Assert.That(before.GetPixel(InsidePixel, InsidePixel)).IsEqualTo(SKColors.Blue);
        await Assert.That(before.GetPixel(ExpandedPixel, InsidePixel)).IsEqualTo(SKColors.White);
        await Assert.That(moved.GetPixel(InsidePixel, InsidePixel)).IsEqualTo(SKColors.Blue);
        await Assert.That(moved.GetPixel(ExpandedPixel, InsidePixel)).IsEqualTo(SKColors.White);
        await Assert.That(rebound.GetPixel(InsidePixel, InsidePixel)).IsEqualTo(SKColors.Blue);
        await Assert.That(rebound.GetPixel(ExpandedPixel, InsidePixel)).IsEqualTo(SKColors.Blue);
        await Assert.That(rebound.GetPixel(InsidePixel, ExpandedPixel)).IsEqualTo(SKColors.White);
    }

    /// <summary>Checks preceding data colors are rasterized and update after a real collection replacement.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PreviousDataChangesRasterizedRowColors()
    {
        var source = new ObservableCollection<object> { Brushes.Red, Brushes.Blue, Brushes.Red };
        var owner = new Controls.ItemsControl
        {
            ItemsSource = source,
            ItemTemplate = new()
            {
                Factory = static item =>
                {
                    var target = new Controls.Border
                    {
                        Width = LargeExtent, Height = SmallExtent, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
                    };
                    _ = BindingOperations.SetBinding(
                        target,
                        Controls.Border.BackgroundProperty,
                        new Binding { RelativeSource = RelativeSource.PreviousData, FallbackValue = Brushes.White });
                    return target;
                },
            },
        };
        using var before = Render(owner);
        var beforeBackground = DisplayedBorder(owner, 1).Background;
        source[0] = Brushes.Blue;
        using var after = Render(owner);
        var afterBorder = DisplayedBorder(owner, 1);
        await Assert.That(beforeBackground).IsSameReferenceAs(Brushes.Red);
        await Assert.That(afterBorder.Background).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(afterBorder.RenderSize).IsEqualTo(new(LargeExtent, SmallExtent));
        await Assert.That(before.GetPixel(InsidePixel, FirstRowPixel)).IsEqualTo(SKColors.White);
        await Assert.That(before.GetPixel(InsidePixel, SecondRowPixel)).IsEqualTo(SKColors.Red);
        await Assert.That(before.GetPixel(InsidePixel, ThirdRowPixel)).IsEqualTo(SKColors.Blue);
        await Assert.That(after.GetPixel(InsidePixel, SecondRowPixel)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Reads the actual realized template visual in a displayed occurrence.</summary>
    /// <param name="owner">The realized item owner.</param>
    /// <param name="index">The displayed occurrence index.</param>
    /// <returns>The actual template border rendered for the occurrence.</returns>
    private static Controls.Border DisplayedBorder(Controls.ItemsControl owner, int index) => (Controls.Border)owner.VisualChildren[0].VisualChildren[index].VisualChildren[0];

    /// <summary>Measures, arranges and paints a real portable visual tree.</summary>
    /// <param name="root">The tree to rasterize.</param>
    /// <returns>The resulting pixel surface.</returns>
    private static SKBitmap Render(UIElement root)
    {
        root.Measure(new(SurfaceExtent, SurfaceExtent));
        root.Arrange(new(0, 0, SurfaceExtent, SurfaceExtent));
        root.UpdateLayout();
        var bitmap = new SKBitmap(SurfaceExtent, SurfaceExtent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(root, canvas);
        return bitmap;
    }
}
