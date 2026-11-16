// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies a scroll viewer whose content is an items presenter scrolls through the panel that hosts the items when content
/// scrolling is on and the panel scrolls itself, as in WPF.
/// </summary>
public sealed class ItemsHostScrollInfoTests
{
    /// <summary>The height of each item.</summary>
    private const double ItemHeight = 30;

    /// <summary>The width of each item.</summary>
    private const double ItemWidth = 50;

    /// <summary>The size the control is laid out in, smaller than its items.</summary>
    private const double Viewport = 100;

    /// <summary>The number of items.</summary>
    private const int ItemCount = 10;

    /// <summary>Verifies the items panel becomes the scrolling component and reports the extent of the items.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ItemsPanelScrollsWhenContentScrollingIsOn()
    {
        var (control, viewer) = Create(true);
        Layout(control);
        Layout(control);
        var host = FindHost(control);
        var owner = host?.ScrollOwner;
        var scrollable = viewer.ExtentHeight > viewer.ViewportHeight;
        viewer.ScrollToVerticalOffset(viewer.ScrollableHeight);
        Layout(control);
        var offset = host?.VerticalOffset ?? 0;

        await Assert.That(host).IsNotNull();
        await Assert.That(owner).IsSameReferenceAs(viewer);
        await Assert.That(scrollable).IsTrue();
        await Assert.That(offset).IsGreaterThan(0);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(offset);
    }

    /// <summary>Verifies the panel is left alone, and the viewer scrolls by pixels, when content scrolling is off.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ItemsPanelIsNotUsedWhenContentScrollingIsOff()
    {
        var (control, viewer) = Create(false);
        Layout(control);
        Layout(control);
        var host = FindHost(control);

        await Assert.That(host).IsNotNull();
        await Assert.That(host!.ScrollOwner).IsNull();
        await Assert.That(viewer.ExtentHeight).IsEqualTo(ItemHeight * ItemCount);
        await Assert.That(viewer.ViewportHeight).IsEqualTo(Viewport);
    }

    /// <summary>Creates an items control whose template shows the items in a scroll viewer.</summary>
    /// <param name="contentScrolling">Whether the scroll viewer lets its content scroll itself.</param>
    /// <returns>The control and the scroll viewer of its template.</returns>
    private static (ItemsControl Control, ScrollViewer Viewer) Create(bool contentScrolling)
    {
        var viewer = new ScrollViewer
        {
            CanContentScroll = contentScrolling,
            Content = new ItemsPresenter(),
            Template = new(typeof(ScrollViewer)) { Factory = CreatePresenter },
        };
        var control = new ItemsControl { Template = new(typeof(ItemsControl)) { Factory = _ => viewer } };
        for (var index = 0; index < ItemCount; index++)
        {
            _ = control.Items.Add(new Border { Width = ItemWidth, Height = ItemHeight });
        }

        return (control, viewer);
    }

    /// <summary>Builds the tree of the template of the scroll viewer: a presenter that shows its content.</summary>
    /// <param name="owner">The scroll viewer.</param>
    /// <returns>The presenter.</returns>
    private static ScrollContentPresenter CreatePresenter(Control owner)
    {
        var presenter = new ScrollContentPresenter();
        _ = presenter.SetTemplateBinding(ContentPresenter.ContentProperty, new Binding { Source = owner, Path = new(ContentControl.ContentProperty) });
        _ = presenter.SetTemplateBinding(
            ScrollContentPresenter.CanContentScrollProperty,
            new Binding { Source = owner, Path = new(ScrollViewer.CanContentScrollProperty) });
        return presenter;
    }

    /// <summary>Measures and arranges a control in the viewport.</summary>
    /// <param name="control">The control.</param>
    private static void Layout(ItemsControl control)
    {
        control.Measure(new(Viewport, Viewport));
        control.Arrange(new(0, 0, Viewport, Viewport));
        control.UpdateLayout();
    }

    /// <summary>Finds the stack panel that hosts the items of a control.</summary>
    /// <param name="control">The control.</param>
    /// <returns>The panel, or null before the items are generated.</returns>
    private static StackPanel? FindHost(ItemsControl control) =>
        !control.Items.IsEmpty && control.ItemContainerGenerator.ContainerFromIndex(0) is UIElement container
            ? VisualTreeHelper.GetParent(container) as StackPanel
            : null;
}
