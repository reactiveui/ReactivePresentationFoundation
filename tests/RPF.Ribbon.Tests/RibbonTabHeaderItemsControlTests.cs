// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using static RPF.Ribbon.Tests.RibbonTabScene;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the items control that hosts the tab headers: its defaults, its containers, its template and its scrolling.</summary>
[NotInParallel]
public sealed class RibbonTabHeaderItemsControlTests
{
    /// <summary>A header.</summary>
    private const string Home = "Home";

    /// <summary>A second header.</summary>
    private const string Insert = "Insert";

    /// <summary>The name of the scroll viewer of the template.</summary>
    private const string ScrollViewerName = nameof(ScrollViewer);

    /// <summary>The name of the method that scrolls a header into view.</summary>
    private const string ScrollIntoViewName = "ScrollIntoView";

    /// <summary>The number of scroll buttons of a scroll viewer.</summary>
    private const int ButtonCount = 2;

    /// <summary>The width of a scroll button.</summary>
    private const double ButtonWidth = 14;

    /// <summary>The number of headers of the scene that checks the position.</summary>
    private const int HeaderCount = 2;

    /// <summary>The number of tabs in the scrolling tests.</summary>
    private const int Count = 6;

    /// <summary>The number of characters of a long header.</summary>
    private const int LongHeader = 30;

    /// <summary>The width of a narrow tab header items control.</summary>
    private const double NarrowWidth = 200;

    /// <summary>Verifies the defaults of WPF: the control is no tab stop, and the keyboard visits it once.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task HasTheDefaultsOfWpf() => OnFreshThread(static async () =>
    {
            var control = new RibbonTabHeaderItemsControl();

            await Assert.That(control.Focusable).IsFalse();
            await Assert.That(KeyboardNavigation.GetTabNavigation(control)).IsEqualTo(KeyboardNavigationMode.Once);
            await Assert.That(KeyboardNavigation.GetControlTabNavigation(control)).IsEqualTo(KeyboardNavigationMode.Once);
            await Assert.That(control.Background).IsSameReferenceAs(Brushes.Transparent);
            await Assert.That(GetInternal<bool>(control, "HandlesScrolling")).IsTrue();
            await Assert.That(UIElementAutomationPeer.CreatePeerForElement(control)).IsTypeOf<RibbonTabHeaderItemsControlAutomationPeer>();
    });

    /// <summary>Verifies a tab header is its own container, any other item gets a new tab header, and the headers are hosted in the panel of the tab headers.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task GeneratesTabHeadersInATabHeadersPanel() => OnFreshThread(static async () =>
    {
            var own = new RibbonTabHeader();
            var control = Prepare(new RibbonTabHeaderItemsControl());
            _ = control.Items.Add(Home);
            _ = control.Items.Add(own);
            control.Measure(new(Width, Height));
            var first = control.ItemContainerGenerator.ContainerFromIndex(0);
            var second = control.ItemContainerGenerator.ContainerFromIndex(1);
            var panel = VisualTreeHelper.GetParent(own);
            var host = GetInternal<Panel>(control, "InternalItemsHost");

            await Assert.That(first).IsTypeOf<RibbonTabHeader>();
            await Assert.That(second).IsSameReferenceAs(own);
            await Assert.That(panel).IsTypeOf<RibbonTabHeadersPanel>();
            await Assert.That(host).IsSameReferenceAs(panel);
    });

    /// <summary>Verifies the default template: a border around a scroll viewer that scrolls horizontally with a button at each end, and a transparent background.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task DefaultTemplateHasAScrollViewerWithButtons() => OnFreshThread(static async () =>
    {
            var control = Prepare(new RibbonTabHeaderItemsControl { Background = Brushes.Red });
            var border = Find<Border>(control, "MainBorder");
            var scroll = Find<ScrollViewer>(control, ScrollViewerName);
            control.Measure(new(Width, Height));
            control.Arrange(new(0, 0, Width, Height));
            control.UpdateLayout();
            var presenter = Find<ItemsPresenter>(control, nameof(ItemsPresenter));
            var buttons = new List<RepeatButton>();
            Collect(scroll, buttons);
            var scrolling = (scroll.HorizontalScrollBarVisibility, scroll.VerticalScrollBarVisibility, scroll.CanContentScroll, scroll.Focusable);

            await Assert.That(border.Background).IsSameReferenceAs(Brushes.Red);
            await Assert.That(scrolling).IsEqualTo((ScrollBarVisibility.Auto, ScrollBarVisibility.Disabled, true, false));
            await Assert.That(presenter).IsNotNull();
            await Assert.That(buttons.Count).IsEqualTo(ButtonCount);
            await Assert.That(buttons[0].Command).IsSameReferenceAs(ScrollBar.LineLeftCommand);
            await Assert.That(buttons[1].Command).IsSameReferenceAs(ScrollBar.LineRightCommand);
            await Assert.That(buttons[0].Width).IsEqualTo(ButtonWidth);
            await Assert.That(buttons[0].Focusable).IsFalse();
    });

    /// <summary>Verifies the scroll buttons show only while there is something to scroll to in their direction.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ScrollButtonsShowWhileThereIsSomethingToScrollTo() => OnFreshThread(static async () =>
    {
            var tabs = new RibbonTab[Count];
            for (var i = 0; i < Count; i++)
            {
                tabs[i] = new RibbonTab { Header = new string('x', LongHeader) + i };
            }

            using var scene = Create(tabs);
            scene.Headers.Width = NarrowWidth;
            scene.Layout();
            var scroll = Find<ScrollViewer>(scene.Headers, ScrollViewerName);
            var buttons = new List<RepeatButton>();
            Collect(scroll, buttons);
            var atStart = (buttons[0].Visibility, buttons[1].Visibility);
            scroll.ScrollToRightEnd();
            scene.Layout();
            var atEnd = (buttons[0].Visibility, buttons[1].Visibility, scroll.HorizontalOffset > 0);

            await Assert.That(atStart).IsEqualTo((Visibility.Collapsed, Visibility.Visible));
            await Assert.That(atEnd).IsEqualTo((Visibility.Visible, Visibility.Collapsed, true));
    });

    /// <summary>Verifies the position to scroll into view is checked.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ScrollIntoViewChecksThePosition() => OnFreshThread(static async () =>
    {
            using var scene = Create(new RibbonTab { Header = Home }, new RibbonTab { Header = Insert });
            var negative = Catch(() => Call(scene.Headers, ScrollIntoViewName, -1));
            var tooLarge = Catch(() => Call(scene.Headers, ScrollIntoViewName, HeaderCount));
            var valid = Catch(() => Call(scene.Headers, ScrollIntoViewName, 1));

            await Assert.That(negative).IsNotNull();
            await Assert.That(tooLarge).IsNotNull();
            await Assert.That(valid).IsNull();
    });

    /// <summary>Verifies a header that is scrolled out of the view scrolls into it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ScrollIntoViewBringsTheHeaderIntoView() => OnFreshThread(static async () =>
    {
            var tabs = new RibbonTab[Count];
            for (var i = 0; i < Count; i++)
            {
                tabs[i] = new RibbonTab { Header = new string('x', LongHeader) + i };
            }

            using var scene = Create(tabs);
            scene.Headers.Width = NarrowWidth;
            scene.Layout();
            var scroll = Find<ScrollViewer>(scene.Headers, ScrollViewerName);
            var panel = GetInternal<Panel>(scene.Headers, "InternalItemsHost");
            ((IScrollInfo)panel).ScrollOwner = scroll;
            _ = Call(scene.Headers, ScrollIntoViewName, Count - 1);
            scene.Layout();
            var offset = scroll.HorizontalOffset;

            await Assert.That(offset).IsGreaterThan(0.0);
    });

    /// <summary>Runs an action and returns what it threw.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The exception; null when there was none.</returns>
    private static Exception? Catch(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception) when (exception is ArgumentException or System.Reflection.TargetInvocationException)
        {
            return exception;
        }
    }

    /// <summary>Collects the repeat buttons of the visual tree of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="buttons">The list the buttons are added to.</param>
    private static void Collect(DependencyObject element, List<RepeatButton> buttons)
    {
        if (element is RepeatButton button)
        {
            buttons.Add(button);
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
        {
            Collect(VisualTreeHelper.GetChild(element, i), buttons);
        }
    }
}
