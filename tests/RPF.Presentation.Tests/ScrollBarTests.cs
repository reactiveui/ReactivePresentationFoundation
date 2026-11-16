// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the scroll bar: its defaults, the commands of a standalone scroll bar, thumb dragging, the default context menu and the peer.</summary>
public sealed class ScrollBarTests
{
    /// <summary>The range maximum used by the scroll tests.</summary>
    private const double Maximum = 100D;

    /// <summary>The small change used by the line tests.</summary>
    private const double SmallChange = 2D;

    /// <summary>The large change used by the page test.</summary>
    private const double LargeChange = 3D;

    /// <summary>The starting value used by the scroll tests, and the viewport size of the drag tests.</summary>
    private const double StartValue = 25D;

    /// <summary>The length of the scroll bar of the drag tests.</summary>
    private const double Length = 100D;

    /// <summary>The thickness of the scroll bar of the drag tests.</summary>
    private const double Thickness = 10D;

    /// <summary>The name of the track part.</summary>
    private const string TrackName = "PART_Track";

    /// <summary>The value 8 pixels of thumb drag make: the range of 100 maps to 80 pixels.</summary>
    private const double DragValue = 10D;

    /// <summary>The number of items of the default context menus.</summary>
    private const int MenuItemCount = 10;

    /// <summary>The index of the first edge item of a default context menu.</summary>
    private const int TopIndex = 2;

    /// <summary>The index of the page right item of the horizontal context menu.</summary>
    private const int PageRightIndex = 6;

    /// <summary>The index of the last item of a default context menu.</summary>
    private const int LastIndex = 9;

    /// <summary>Where the thumb is pressed.</summary>
    private static readonly Point PressPoint = new(5, 5);

    /// <summary>Where the pointer is dragged, 8 pixels below the press.</summary>
    private static readonly Point DraggedPoint = new(5, 13);

    /// <summary>Where the pointer is dragged far across the scroll bar.</summary>
    private static readonly Point FarPoint = new(200, 21);

    /// <summary>The scroll events of the horizontal command test.</summary>
    private static readonly ScrollEventType[] HorizontalEvents = [ScrollEventType.SmallIncrement, ScrollEventType.Last];

    /// <summary>A new scroll bar is vertical, has no viewport and no track, is not focusable and selects its theme style by its type.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task NewScrollBarHasTheDefaultsOfWpf()
    {
        ScrollBar scrollBar = new();

        await Assert.That(scrollBar.Orientation).IsEqualTo(Orientation.Vertical);
        await Assert.That(scrollBar.ViewportSize).IsEqualTo(0D);
        await Assert.That(scrollBar.Track).IsNull();
        await Assert.That(scrollBar.Focusable).IsFalse();
        await Assert.That(scrollBar.IsEnabled).IsTrue();
        await Assert.That(() => scrollBar.ViewportSize = -1).Throws<ArgumentException>();
    }

    /// <summary>The scroll commands carry their WPF names, including the misspelled name of the deferred horizontal command.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ScrollCommandsCarryTheirNames()
    {
        await Assert.That(ScrollBar.LineUpCommand.Name).IsEqualTo("LineUp");
        await Assert.That(ScrollBar.ScrollToEndCommand.Name).IsEqualTo("ScrollToEnd");
        await Assert.That(ScrollBar.ScrollToVerticalOffsetCommand.Name).IsEqualTo("ScrollToVerticalOffset");
        await Assert.That(ScrollBar.DeferScrollToHorizontalOffsetCommand.Name).IsEqualTo("DeferScrollToToHorizontalOffset");
        await Assert.That(ScrollBar.ScrollHereCommand.Name).IsEqualTo("ScrollHere");
    }

    /// <summary>A vertical standalone scroll bar moves by the line, page and end commands of its orientation and raises the scroll event.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task VerticalScrollBarAnswersTheVerticalCommands()
    {
        ScrollBar scrollBar = new() { Maximum = Maximum, SmallChange = SmallChange, LargeChange = LargeChange, Value = StartValue };
        List<(ScrollEventType Type, double Value)> events = [];
        scrollBar.Scroll += (_, e) => events.Add((e.ScrollEventType, e.NewValue));

        ScrollBar.LineDownCommand.Execute(null, scrollBar);
        ScrollBar.PageUpCommand.Execute(null, scrollBar);
        ScrollBar.LineRightCommand.Execute(null, scrollBar);
        ScrollBar.ScrollToEndCommand.Execute(null, scrollBar);
        var beforeBottom = scrollBar.Value;
        ScrollBar.ScrollToBottomCommand.Execute(null, scrollBar);
        ScrollBar.LineDownCommand.Execute(null, scrollBar);
        ScrollBar.ScrollToTopCommand.Execute(null, scrollBar);

        await Assert.That(beforeBottom).IsEqualTo(StartValue + SmallChange - LargeChange);
        await Assert.That(events).IsEquivalentTo(new[]
        {
            (ScrollEventType.SmallIncrement, StartValue + SmallChange),
            (ScrollEventType.LargeDecrement, StartValue + SmallChange - LargeChange),
            (ScrollEventType.Last, Maximum),
            (ScrollEventType.First, 0D),
        });
    }

    /// <summary>A horizontal standalone scroll bar answers the horizontal commands only.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task HorizontalScrollBarAnswersTheHorizontalCommands()
    {
        ScrollBar scrollBar = new() { Orientation = Orientation.Horizontal, Maximum = Maximum, SmallChange = SmallChange, Value = StartValue };
        List<ScrollEventType> events = [];
        scrollBar.Scroll += (_, e) => events.Add(e.ScrollEventType);

        ScrollBar.LineDownCommand.Execute(null, scrollBar);
        ScrollBar.LineRightCommand.Execute(null, scrollBar);
        ScrollBar.ScrollToRightEndCommand.Execute(null, scrollBar);
        ScrollBar.ScrollToVerticalOffsetCommand.Execute(1D, scrollBar);

        await Assert.That(scrollBar.Value).IsEqualTo(Maximum);
        await Assert.That(events).IsEquivalentTo(HorizontalEvents);
    }

    /// <summary>A scroll bar whose maximum is not above its minimum cannot scroll and is disabled.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ScrollBarWithAnEmptyRangeIsDisabled()
    {
        ScrollBar scrollBar = new() { Maximum = 0 };
        var empty = scrollBar.IsEnabled;
        scrollBar.Maximum = Maximum;

        await Assert.That(empty).IsFalse();
        await Assert.That(scrollBar.IsEnabled).IsTrue();
    }

    /// <summary>Dragging the thumb of the track moves the value by the range per pixel, and ends the scroll when released.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DraggingTheThumbMovesTheValue()
    {
        var scrollBar = CreateTemplatedScrollBar();
        List<(ScrollEventType Type, double Value)> events = [];
        scrollBar.Scroll += (_, e) => events.Add((e.ScrollEventType, e.NewValue));
        var thumb = scrollBar.Track!.Thumb!;

        // The range of 100 maps to the 80 pixels the 20 pixel thumb can move: 8 pixels are 10 of the value.
        thumb.DispatchPointerPressed(PressPoint);
        thumb.DispatchPointerMoved(DraggedPoint);
        var dragged = scrollBar.Value;
        thumb.DispatchPointerReleased(DraggedPoint);

        await Assert.That(dragged).IsEqualTo(StartValue + DragValue);
        await Assert.That(events).IsEquivalentTo(new[] { (ScrollEventType.ThumbTrack, StartValue + DragValue), (ScrollEventType.EndScroll, StartValue + DragValue) });
    }

    /// <summary>Dragging the pointer far across the scroll bar returns the value to where the drag started.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DraggingFarAcrossTheScrollBarRestoresTheStartValue()
    {
        var scrollBar = CreateTemplatedScrollBar();
        var thumb = scrollBar.Track!.Thumb!;

        thumb.DispatchPointerPressed(PressPoint);
        thumb.DispatchPointerMoved(DraggedPoint);
        var dragged = scrollBar.Value;
        thumb.DispatchPointerMoved(FarPoint);
        var far = scrollBar.Value;
        thumb.DispatchPointerReleased(FarPoint);

        await Assert.That(dragged).IsEqualTo(StartValue + DragValue);
        await Assert.That(far).IsEqualTo(StartValue);
    }

    /// <summary>While its context menu opens, a scroll bar without one of its own gets the default menu of its orientation.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task OpeningGivesTheDefaultContextMenu()
    {
        var vertical = OpenContextMenu(new());
        var horizontal = OpenContextMenu(new ScrollBar { Orientation = Orientation.Horizontal });
        var own = new ContextMenu();
        var custom = OpenContextMenu(new ScrollBar { ContextMenu = own });

        await Assert.That(vertical).IsNotNull();
        await Assert.That(vertical!.Items.Count).IsEqualTo(MenuItemCount);
        await Assert.That(Describe(vertical, 0)).IsEqualTo(("Scroll Here", "ScrollHere", (ICommand)ScrollBar.ScrollHereCommand));
        await Assert.That(vertical.Items[1]).IsTypeOf<Separator>();
        await Assert.That(Describe(vertical, TopIndex)).IsEqualTo(("Top", "Top", (ICommand)ScrollBar.ScrollToTopCommand));
        await Assert.That(Describe(vertical, LastIndex)).IsEqualTo(("Scroll Down", "ScrollDown", (ICommand)ScrollBar.LineDownCommand));
        await Assert.That(Describe(horizontal!, TopIndex)).IsEqualTo(("Left Edge", "LeftEdge", (ICommand)ScrollBar.ScrollToLeftEndCommand));
        await Assert.That(Describe(horizontal!, PageRightIndex)).IsEqualTo(("Page Right", "PageRight", (ICommand)ScrollBar.PageRightCommand));
        await Assert.That(custom).IsSameReferenceAs(own);
    }

    /// <summary>A scroll bar exposes the scroll bar automation peer with its class name and control type.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ScrollBarExposesTheScrollBarPeer()
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(new ScrollBar());

        await Assert.That(peer is ScrollBarAutomationPeer).IsTrue();
        await Assert.That(peer!.GetClassName()).IsEqualTo("ScrollBar");
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.ScrollBar);
    }

    /// <summary>Creates a vertical scroll bar whose template is a reversed track with a thumb and page buttons, laid out at 25 of 100.</summary>
    /// <returns>The scroll bar.</returns>
    private static ScrollBar CreateTemplatedScrollBar()
    {
        var scrollBar = new ScrollBar
        {
            Maximum = Maximum,
            ViewportSize = StartValue,
            Value = StartValue,
            Template = new(typeof(ScrollBar)) { Factory = CreateTrack },
        };
        _ = scrollBar.ApplyTemplate();
        scrollBar.Measure(new(Thickness, Length));
        scrollBar.Arrange(new(0, 0, Thickness, Length));
        return scrollBar;
    }

    /// <summary>Builds the tree of the scroll bar template: the track part with its thumb and page buttons.</summary>
    /// <param name="owner">The scroll bar.</param>
    /// <returns>The track.</returns>
    private static Track CreateTrack(Control owner)
    {
        var track = new Track
        {
            Name = TrackName,
            IsDirectionReversed = true,
            DecreaseRepeatButton = new() { Command = ScrollBar.PageUpCommand },
            IncreaseRepeatButton = new() { Command = ScrollBar.PageDownCommand },
            Thumb = new(),
        };
        var names = new NameScope();
        NameScope.SetNameScope(track, names);
        names.RegisterName(TrackName, track);
        return track;
    }

    /// <summary>Asks a scroll bar in a panel for its context menu with the context menu key, and reads the menu while it opens.</summary>
    /// <param name="scrollBar">The scroll bar.</param>
    /// <returns>The context menu the scroll bar has while the menu opens.</returns>
    private static ContextMenu? OpenContextMenu(ScrollBar scrollBar)
    {
        var host = new StackPanel();
        _ = host.Children.Add(scrollBar);
        ContextMenu? opening = null;
        scrollBar.ContextMenuOpening += (_, e) =>
        {
            opening = scrollBar.ContextMenu;
            e.Handled = true;
        };
        scrollBar.RaiseEvent(new KeyEventArgs(Key.Apps) { RoutedEvent = UIElement.KeyUpEvent });
        return opening;
    }

    /// <summary>Describes an item of a context menu.</summary>
    /// <param name="menu">The menu.</param>
    /// <param name="index">The index of the item.</param>
    /// <returns>The header, the automation identifier and the command of the item.</returns>
    private static (string? Header, string Id, ICommand? Command) Describe(ContextMenu menu, int index)
    {
        var item = (MenuItem)menu.Items[index]!;
        return (item.Header as string, AutomationProperties.GetAutomationId(item), item.Command);
    }
}
