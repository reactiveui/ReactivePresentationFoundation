// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies the scroll content presenter: when it is the scrolling component of its viewer, and how it scrolls and reveals content.</summary>
public sealed class ScrollContentPresenterTests
{
    /// <summary>The side of the viewer.</summary>
    private const double Viewport = 100;

    /// <summary>The height of the items of the panel.</summary>
    private const double ItemHeight = 30;

    /// <summary>The number of items of the panel.</summary>
    private const int ItemCount = 10;

    /// <summary>The distance of one line.</summary>
    private const double Line = 16;

    /// <summary>The height of the spacer above the target.</summary>
    private const double Spacer = 200;

    /// <summary>The name of the scroll content presenter part.</summary>
    private const string PresenterName = "PART_ScrollContentPresenter";

    /// <summary>Outside a scroll viewer the presenter scrolls nothing: its scrolling members do nothing and report zero, as in WPF.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OutsideAViewerThePresenterScrollsNothing()
    {
        var presenter = new ScrollContentPresenter { CanVerticallyScroll = true, Content = new Border { Height = Viewport * ItemCount } };
        presenter.Measure(new(Viewport, Viewport));
        presenter.Arrange(new(0, 0, Viewport, Viewport));
        presenter.SetVerticalOffset(double.NaN);
        presenter.LineDown();

        await Assert.That(presenter.CanContentScroll).IsFalse();
        await Assert.That(presenter.CanVerticallyScroll).IsFalse();
        await Assert.That((presenter.VerticalOffset, presenter.ExtentHeight, presenter.ViewportHeight)).IsEqualTo((0.0, 0.0, 0.0));
        await Assert.That(presenter.ScrollOwner).IsNull();
        await Assert.That(presenter.ClipToBounds).IsTrue();
    }

    /// <summary>In a viewer the presenter scrolls its content by pixels and refuses a NaN offset.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InAViewerThePresenterScrollsByPixels()
    {
        var viewer = ScrollViewerTemplateTests.Create(Viewport, Viewport * ItemCount, ScrollBarVisibility.Disabled, ScrollBarVisibility.Visible);
        var presenter = (ScrollContentPresenter)viewer.Template!.FindName(PresenterName, viewer)!;
        presenter.LineDown();
        viewer.UpdateLayout();

        await Assert.That(presenter.ScrollOwner).IsSameReferenceAs(viewer);
        await Assert.That((presenter.CanVerticallyScroll, presenter.CanHorizontallyScroll)).IsEqualTo((true, false));
        await Assert.That((presenter.ExtentHeight, presenter.ViewportHeight)).IsEqualTo((Viewport * ItemCount, Viewport));
        await Assert.That((presenter.VerticalOffset, viewer.VerticalOffset)).IsEqualTo((Line, Line));
        await Assert.That(() => presenter.SetVerticalOffset(double.NaN)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>With content scrolling on, a panel that scrolls itself becomes the scrolling component, and turning it off hands scrolling back.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ContentThatScrollsItselfTakesOverWithContentScrolling()
    {
        var panel = new StackPanel();
        for (var index = 0; index < ItemCount; index++)
        {
            _ = panel.Children.Add(new Border { Height = ItemHeight });
        }

        var viewer = new ScrollViewer { Content = panel, CanContentScroll = true };
        ScrollViewerTemplateTests.Layout(viewer);
        var presenter = (ScrollContentPresenter)viewer.Template!.FindName(PresenterName, viewer)!;
        var logical = (panel.ScrollOwner, presenter.ExtentHeight, viewer.ExtentHeight);
        viewer.CanContentScroll = false;
        viewer.UpdateLayout();

        await Assert.That(logical.ScrollOwner).IsSameReferenceAs(viewer);
        await Assert.That(logical.Item2).IsEqualTo(0.0);
        await Assert.That(logical.Item3).IsEqualTo(panel.ExtentHeight);
        await Assert.That(presenter.ScrollOwner).IsSameReferenceAs(viewer);
        await Assert.That(viewer.ExtentHeight).IsEqualTo(ItemHeight * ItemCount);
    }

    /// <summary>The presenter has an adorner layer of its own, which is the layer of its content, is its topmost visual child and has the size of the presenter.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PresenterHasAnAdornerLayerOfItsOwn()
    {
        var content = new Border { Height = Viewport * ItemCount };
        var presenter = new ScrollContentPresenter { Content = content };
        presenter.Measure(new(Viewport, Viewport));
        presenter.Arrange(new(0, 0, Viewport, Viewport));
        var layer = presenter.AdornerLayer;

        await Assert.That(presenter.AdornerLayer).IsSameReferenceAs(layer);
        await Assert.That(VisualTreeHelper.GetParent(layer)).IsSameReferenceAs(presenter);
        await Assert.That(presenter.VisualChildren[^1]).IsSameReferenceAs(layer);
        await Assert.That(layer.RenderSize).IsEqualTo(new(Viewport, Viewport));
        await Assert.That(System.Windows.Documents.AdornerLayer.GetAdornerLayer(content)).IsSameReferenceAs(layer);
    }

    /// <summary>The adorner layer of a scrolled presenter stays at the origin of the presenter while the content moves.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AdornerLayerDoesNotScrollWithTheContent()
    {
        var viewer = ScrollViewerTemplateTests.Create(Viewport, Viewport * ItemCount, ScrollBarVisibility.Disabled, ScrollBarVisibility.Visible);
        var presenter = (ScrollContentPresenter)viewer.Template!.FindName(PresenterName, viewer)!;
        presenter.LineDown();
        viewer.UpdateLayout();

        await Assert.That(presenter.AdornerLayer.TranslatePoint(default, presenter)).IsEqualTo(default(Point));
        await Assert.That(presenter.VisualChildren[^1]).IsSameReferenceAs(presenter.AdornerLayer);
    }

    /// <summary>Making a descendant visible scrolls it in with the least movement and returns the part that is visible.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MakeVisibleScrollsTheDescendantIn()
    {
        var target = new Border { Height = ItemHeight };
        var panel = new StackPanel();
        _ = panel.Children.Add(new Border { Height = Spacer });
        _ = panel.Children.Add(target);
        var viewer = new ScrollViewer { Content = panel };
        ScrollViewerTemplateTests.Layout(viewer);
        var presenter = (ScrollContentPresenter)viewer.Template!.FindName(PresenterName, viewer)!;
        var visible = presenter.MakeVisible(target, new(0, 0, 1, ItemHeight));
        viewer.UpdateLayout();

        await Assert.That(presenter.VerticalOffset).IsEqualTo(Spacer + ItemHeight - Viewport);
        await Assert.That(visible).IsEqualTo(new(0, Viewport - ItemHeight, 1, ItemHeight));
    }
}
