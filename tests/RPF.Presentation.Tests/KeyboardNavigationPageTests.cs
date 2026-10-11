// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Input;
using static RPF.Presentation.Tests.KeyboardNavigationFixtures;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies the page navigation of the items of a list that a stack panel that does not virtualize shows: PageDown moves focus to the item at
/// the bottom edge of the viewport, and when focus is there already, to the item at the bottom edge of the next page, as in WPF's NavigateByPage.
/// </summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class KeyboardNavigationPageTests
{
    /// <summary>The number of items of the list.</summary>
    private const int ItemCount = 40;

    /// <summary>The height of an item.</summary>
    private const double ItemHeight = 20;

    /// <summary>The number of items that fit in the viewport.</summary>
    private const int ViewportItems = 10;

    /// <summary>The number of pages that are shown in turn.</summary>
    private const int PageCount = 2;

    /// <summary>The width of the list.</summary>
    private const double ListWidth = 100;

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Installs deterministic text metrics, which the items of the list need, and clears focus.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new AccessTextTestTextMeasurer();
        _ = Keyboard.Focus(null);
    }

    /// <summary>Restores the text metrics and clears focus.</summary>
    [After(Test)]
    public void AfterTest()
    {
        _ = Keyboard.Focus(null);
        TextServices.Measurer = _previous;
    }

    /// <summary>NavigateByPage of WPF: PageDown from the first item focuses the last item that is completely in view.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageDownFocusesTheItemAtTheBottomEdgeOfTheViewport()
    {
        var (list, viewer) = CreateList();
        var first = (ListBoxItem)list.Items[0]!;
        _ = first.Focus();

        _ = Press(first, Key.PageDown);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(list.Items[ViewportItems - 1]);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(0);
    }

    /// <summary>NavigateByPage of WPF: PageDown from the item at the bottom edge scrolls a page and focuses the item at the new bottom edge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageDownFromTheBottomEdgeScrollsAPageAndFocusesTheNextEdge()
    {
        var (list, viewer) = CreateList();
        var edge = (ListBoxItem)list.Items[ViewportItems - 1]!;
        _ = edge.Focus();

        _ = Press(edge, Key.PageDown);

        await Assert.That(viewer.VerticalOffset).IsGreaterThan(0);
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(list.Items[(ViewportItems * PageCount) - 1]);
    }

    /// <summary>NavigateByPage of WPF: PageUp from the item at the top edge scrolls a page back and focuses the item at the new top edge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageUpFocusesTheItemAtTheTopEdgeOfThePreviousPage()
    {
        var (list, viewer) = CreateList();
        viewer.ScrollToVerticalOffset(ViewportItems * ItemHeight);
        list.UpdateLayout();
        var top = (ListBoxItem)list.Items[ViewportItems]!;
        _ = top.Focus();

        _ = Press(top, Key.PageUp);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(list.Items[0]);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(0);
    }

    /// <summary>Creates the scroll content presenter that is the template of the scroll viewer of the list.</summary>
    /// <param name="owner">The scroll viewer.</param>
    /// <returns>The presenter.</returns>
    private static ScrollContentPresenter CreatePresenter(Control owner)
    {
        var presenter = new ScrollContentPresenter();
        _ = presenter.SetTemplateBinding(ContentPresenter.ContentProperty, new Binding { Source = owner, Path = new(ContentControl.ContentProperty) });
        _ = presenter.SetTemplateBinding(ScrollContentPresenter.CanContentScrollProperty, new Binding { Source = owner, Path = new(ScrollViewer.CanContentScrollProperty) });
        return presenter;
    }

    /// <summary>Creates a list of items in a stack panel that does not virtualize, in a scroll viewer that scrolls by pixels.</summary>
    /// <returns>The list and its scroll viewer.</returns>
    private static (ListBox List, ScrollViewer Viewer) CreateList()
    {
        var factory = new FrameworkElementFactory(typeof(StackPanel));
        FrameworkElementFactoryTypeRegistry.Register(typeof(StackPanel));
        var list = new ListBox { ItemsPanel = new(factory), Width = ListWidth, Height = ViewportItems * ItemHeight };
        for (var index = 0; index < ItemCount; index++)
        {
            _ = list.Items.Add(new ListBoxItem { Content = index, Height = ItemHeight });
        }

        var viewer = new ScrollViewer
        {
            Content = new ItemsPresenter(),
            CanContentScroll = false,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            Template = new(typeof(ScrollViewer)) { Factory = CreatePresenter },
        };
        list.Template = new(typeof(ListBox)) { Factory = _ => viewer };
        list.Measure(new(ListWidth, ViewportItems * ItemHeight));
        list.Arrange(new(0, 0, ListWidth, ViewportItems * ItemHeight));
        list.UpdateLayout();
        return (list, viewer);
    }
}
