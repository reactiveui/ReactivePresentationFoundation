// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies a routed event raised inside an open popup continues through the popup to the elements above it, as in WPF.</summary>
[NotInParallel]
public sealed class PopupRoutedEventTests
{
    /// <summary>The name the route records for the button inside the popup.</summary>
    private const string Inner = "button";

    /// <summary>The name the route records for the popup.</summary>
    private const string PopupName = "popup";

    /// <summary>The name the route records for the panel that holds the popup.</summary>
    private const string PanelName = "panel";

    /// <summary>The name the route records for the window.</summary>
    private const string WindowName = "window";

    /// <summary>Verifies a bubbling event raised in the popup reaches the popup, its panel and its window, in that order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BubblingEventLeavesThePopup()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var (owner, panel, popup, button) = CreateScene();
            List<string> route = [];
            object? source = null;
            button.Click += (_, _) => route.Add(Inner);
            popup.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((_, _) => route.Add(PopupName)));
            panel.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((_, e) =>
            {
                route.Add(PanelName);
                source = e.OriginalSource;
            }));
            owner.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((_, _) => route.Add(WindowName)));
            button.RaiseEvent(new(ButtonBase.ClickEvent, button));
            var open = string.Join(',', route);
            var original = ReferenceEquals(source, button);
            owner.Close();
            return (open, original);
        });

        await Assert.That(result.open).IsEqualTo("button,popup,panel,window");
        await Assert.That(result.original).IsTrue();
    }

    /// <summary>Verifies a tunnelling event raised in the popup starts at the window and comes down through the popup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TunnellingEventComesDownThroughThePopup()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var (owner, panel, popup, button) = CreateScene();
            List<string> route = [];
            owner.PreviewKeyDown += (_, _) => route.Add(WindowName);
            panel.PreviewKeyDown += (_, _) => route.Add(PanelName);
            popup.PreviewKeyDown += (_, _) => route.Add(PopupName);
            button.PreviewKeyDown += (_, _) => route.Add(Inner);
            button.RaiseEvent(new KeyEventArgs(Key.A) { RoutedEvent = UIElement.PreviewKeyDownEvent, Source = button });
            owner.Close();
            return string.Join(',', route);
        });

        await Assert.That(result).IsEqualTo("window,panel,popup,button");
    }

    /// <summary>Verifies an event handled inside the popup is not seen above it, except by handlers that ask for handled events.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandledEventStopsInsideThePopup()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var (owner, panel, _, button) = CreateScene();
            var plain = 0;
            var handledToo = 0;
            button.Click += static (_, e) => e.Handled = true;
            panel.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((_, _) => plain++));
            owner.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((_, _) => handledToo++), true);
            button.RaiseEvent(new(ButtonBase.ClickEvent, button));
            owner.Close();
            return (plain, handledToo);
        });

        await Assert.That(result).IsEqualTo((0, 1));
    }

    /// <summary>Creates a shown window with a panel that holds an open popup with a button.</summary>
    /// <returns>The window, the panel, the popup and the button.</returns>
    private static (Window Owner, StackPanel Panel, Popup Popup, Button Button) CreateScene()
    {
        TextServices.Measurer ??= new BrowserTestTextMeasurer();
        var button = new Button { Content = "Inside" };
        var popup = new Popup { Child = button };
        var panel = new StackPanel();
        _ = panel.Children.Add(popup);
        var owner = new Window { Content = panel };
        owner.Show();
        popup.IsOpen = true;
        return (owner, panel, popup, button);
    }
}
