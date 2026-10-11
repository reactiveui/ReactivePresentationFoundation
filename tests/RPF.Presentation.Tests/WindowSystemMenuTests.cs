// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the menu <see cref="SystemCommands.ShowSystemMenu"/> shows for a window whose host has no menu of its own.</summary>
[NotInParallel]
public sealed class WindowSystemMenuTests
{
    /// <summary>The horizontal screen position the menu is asked for.</summary>
    private const double Left = 40;

    /// <summary>The vertical screen position the menu is asked for.</summary>
    private const double Top = 30;

    /// <summary>The number of entries of the menu, the separator included.</summary>
    private const int Entries = 5;

    /// <summary>The position of the item that restores the window.</summary>
    private const int Restore = 0;

    /// <summary>The position of the item that minimizes the window.</summary>
    private const int Minimize = 1;

    /// <summary>The position of the item that maximizes the window.</summary>
    private const int Maximize = 2;

    /// <summary>The position of the separator.</summary>
    private const int Divider = 3;

    /// <summary>The position of the item that closes the window.</summary>
    private const int Close = 4;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Supplies deterministic text dimensions.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Verifies the menu opens with the window commands, and enables those that apply to a normal window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MenuOffersTheCommandsOfANormalWindow()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var owner = new Window();
            owner.Show();
            SystemCommands.ShowSystemMenu(owner, new(Left, Top));
            var menu = FindMenu(owner);
            var headers = menu is { Items.Count: Entries } ? Describe(menu) : default;
            var placement = menu is null ? default : (menu.Placement, menu.HorizontalOffset, menu.VerticalOffset, menu.IsOpen);
            owner.Close();
            return (Found: menu is not null, headers, placement);
        });

        await Assert.That(result.Found).IsTrue();
        await Assert.That(result.headers).IsEqualTo((("Restore", false), ("Minimize", true), ("Maximize", true), true, ("Close", true)));
        await Assert.That(result.placement).IsEqualTo((System.Windows.Controls.Primitives.PlacementMode.AbsolutePoint, Left, Top, true));
    }

    /// <summary>Verifies the items follow the state and the resize mode of the window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ItemsFollowTheStateOfTheWindow()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var maximized = new Window { WindowState = WindowState.Maximized };
            maximized.Show();
            SystemCommands.ShowSystemMenu(maximized, new(Left, Top));
            var whenMaximized = Enabled(FindMenu(maximized));
            maximized.Close();

            var fixedSize = new Window { ResizeMode = ResizeMode.NoResize };
            fixedSize.Show();
            SystemCommands.ShowSystemMenu(fixedSize, new(Left, Top));
            var whenFixed = Enabled(FindMenu(fixedSize));
            fixedSize.Close();

            var minimizeOnly = new Window { ResizeMode = ResizeMode.CanMinimize };
            minimizeOnly.Show();
            SystemCommands.ShowSystemMenu(minimizeOnly, new(Left, Top));
            var whenMinimizeOnly = Enabled(FindMenu(minimizeOnly));
            minimizeOnly.Close();
            return (whenMaximized, whenFixed, whenMinimizeOnly);
        });

        await Assert.That(result.whenMaximized).IsEqualTo((true, true, false, true));
        await Assert.That(result.whenFixed).IsEqualTo((false, false, false, true));
        await Assert.That(result.whenMinimizeOnly).IsEqualTo((false, true, false, true));
    }

    /// <summary>Verifies choosing an item performs its command on the window and closes the menu.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChoosingAnItemPerformsItsCommand()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var owner = new Window();
            owner.Show();
            var afterMaximize = Choose(owner, Maximize);
            var afterRestore = Choose(owner, Restore);
            var afterMinimize = Choose(owner, Minimize);
            var closed = false;
            owner.Closed += (_, _) => closed = true;
            _ = Choose(owner, Close);
            return (afterMaximize, afterRestore, afterMinimize, closed);
        });

        await Assert.That(result.afterMaximize).IsEqualTo((WindowState.Maximized, false));
        await Assert.That(result.afterRestore).IsEqualTo((WindowState.Normal, false));
        await Assert.That(result.afterMinimize).IsEqualTo((WindowState.Minimized, false));
        await Assert.That(result.closed).IsTrue();
    }

    /// <summary>Shows the menu, chooses the item at a position and reports the state of the window and whether the menu stayed open.</summary>
    /// <param name="owner">The window.</param>
    /// <param name="position">The position of the item.</param>
    /// <returns>The state of the window and whether the menu is still open.</returns>
    private static (WindowState State, bool Open) Choose(Window owner, int position)
    {
        SystemCommands.ShowSystemMenu(owner, new(Left, Top));
        var menu = FindMenu(owner)!;
        var item = (MenuItem)menu.Items[position]!;
        item.RaiseEvent(new KeyEventArgs(Key.Enter) { RoutedEvent = UIElement.KeyDownEvent, Source = item });
        if (menu.IsOpen)
        {
            menu.IsOpen = false;
            return (owner.WindowState, true);
        }

        return (owner.WindowState, false);
    }

    /// <summary>Describes the entries of the menu: the header and enabled state of each item, and whether the divider is a separator.</summary>
    /// <param name="menu">The menu.</param>
    /// <returns>The description.</returns>
    private static ((string Header, bool Enabled) Restore, (string Header, bool Enabled) Minimize, (string Header, bool Enabled) Maximize, bool Divider,
        (string Header, bool Enabled) Close) Describe(ContextMenu menu) =>
        (Describe(menu.Items[Restore]), Describe(menu.Items[Minimize]), Describe(menu.Items[Maximize]), menu.Items[Divider] is Separator, Describe(menu.Items[Close]));

    /// <summary>Describes an item.</summary>
    /// <param name="entry">The entry of the menu.</param>
    /// <returns>The header and the enabled state.</returns>
    private static (string Header, bool Enabled) Describe(object? entry) =>
        entry is MenuItem item ? (item.Header as string ?? string.Empty, item.IsEnabled) : default;

    /// <summary>Reads which window commands the menu enables.</summary>
    /// <param name="menu">The menu.</param>
    /// <returns>The enabled state of restore, minimize, maximize and close.</returns>
    private static (bool Restore, bool Minimize, bool Maximize, bool Close) Enabled(ContextMenu? menu) =>
        menu is { Items.Count: Entries }
            ? (Describe(menu.Items[Restore]).Enabled, Describe(menu.Items[Minimize]).Enabled, Describe(menu.Items[Maximize]).Enabled,
                Describe(menu.Items[Close]).Enabled)
            : default;

    /// <summary>Finds the open menu among the popups a window owns.</summary>
    /// <param name="owner">The window.</param>
    /// <returns>The menu, or null.</returns>
    private static ContextMenu? FindMenu(Window owner)
    {
        for (var index = owner.OwnedWindows.Count - 1; index >= 0; index--)
        {
            if (FindMenuBelow(owner.OwnedWindows[index]) is { } menu)
            {
                return menu;
            }
        }

        return null;
    }

    /// <summary>Finds a context menu at or below an element of the visual tree.</summary>
    /// <param name="root">The element.</param>
    /// <returns>The menu, or null.</returns>
    private static ContextMenu? FindMenuBelow(DependencyObject root)
    {
        if (root is ContextMenu found)
        {
            return found;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            if (FindMenuBelow(VisualTreeHelper.GetChild(root, index)) is { } menu)
            {
                return menu;
            }
        }

        return null;
    }
}
