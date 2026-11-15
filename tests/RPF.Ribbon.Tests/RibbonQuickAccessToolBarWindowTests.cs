// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Input;

namespace RPF.Ribbon.Tests;

/// <summary>Opens the overflow popup of the quick access toolbar in a shown window, which is presented by a host without an operating system window.</summary>
[NotInParallel]
public sealed class RibbonQuickAccessToolBarWindowTests
{
    /// <summary>The width of the window.</summary>
    private const double WindowWidth = 400;

    /// <summary>The height of the window.</summary>
    private const double WindowHeight = 300;

    /// <summary>The width of a toolbar that holds two buttons.</summary>
    private const double TwoButtons = 130;

    /// <summary>The number of buttons that fit.</summary>
    private const int Two = 2;

    /// <summary>The number of buttons of the toolbars of the tests.</summary>
    private const int Three = 3;

    /// <summary>Verifies the overflow popup opens, shows the controls that do not fit, and closes again from the toolbar and from the popup.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OpensAndClosesTheOverflowPopup()
    {
        var (window, qat) = ShowOverflowing();
        var popup = RibbonQuickAccessToolBarScene.Find<Popup>(qat, RibbonQuickAccessToolBarScene.OverflowPopupName);
        var button = RibbonQuickAccessToolBarScene.Find<RibbonToggleButton>(qat, RibbonQuickAccessToolBarScene.OverflowButtonName);
        var overflow = RibbonQuickAccessToolBarScene.Find<RibbonQuickAccessToolBarOverflowPanel>(qat, RibbonQuickAccessToolBarScene.OverflowPanelName);
        var closed = (qat.IsOverflowOpen, popup.IsOpen, button.IsChecked);

        qat.IsOverflowOpen = true;
        KeyTipScene.Pump();
        var host = RibbonTestSetup.Hosts.FindOwned(window);
        var opened = (qat.IsOverflowOpen, popup.IsOpen, host?.IsOpen, button.IsChecked);
        var shown = overflow.Children.Count;

        qat.IsOverflowOpen = false;
        var closedAgain = (qat.IsOverflowOpen, popup.IsOpen, button.IsChecked);

        popup.IsOpen = true;
        var openedByPopup = qat.IsOverflowOpen;
        popup.IsOpen = false;
        var closedByPopup = qat.IsOverflowOpen;
        window.Close();

        await Assert.That(closed).IsEqualTo((false, false, (bool?)false));
        await Assert.That(opened).IsEqualTo((true, true, (bool?)true, (bool?)true));
        await Assert.That(shown).IsEqualTo(1);
        await Assert.That(closedAgain).IsEqualTo((false, false, (bool?)false));
        await Assert.That(openedByPopup).IsTrue();
        await Assert.That(closedByPopup).IsFalse();
    }

    /// <summary>Verifies the popup closes when the last control leaves the overflow.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ClosesWhenNoControlOverflowsAnyMore()
    {
        var (window, qat) = ShowOverflowing();
        qat.IsOverflowOpen = true;
        var open = qat.IsOverflowOpen;

        qat.Width = WindowWidth;
        KeyTipScene.Pump();
        qat.Measure(new(WindowWidth, WindowHeight));
        qat.Arrange(new(0, 0, WindowWidth, WindowHeight));
        var afterWidening = (qat.HasOverflowItems, qat.IsOverflowOpen);
        window.Close();

        await Assert.That(open).IsTrue();
        await Assert.That(afterWidening).IsEqualTo((false, false));
    }

    /// <summary>Verifies a request to dismiss the popups, and the Escape key, close the popup, and F4 toggles it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DismissingThePopupsAndTheKeysCloseThePopup()
    {
        var (window, qat) = ShowOverflowing();
        qat.IsOverflowOpen = true;
        var openedFirst = qat.IsOverflowOpen;
        qat.RaiseEvent(new RibbonDismissPopupEventArgs(RibbonDismissPopupMode.Always));
        var afterDismiss = qat.IsOverflowOpen;

        qat.IsOverflowOpen = true;
        qat.RaiseEvent(new KeyEventArgs(Key.Escape) { RoutedEvent = Keyboard.KeyDownEvent });
        var afterEscape = qat.IsOverflowOpen;

        qat.RaiseEvent(new KeyEventArgs(Key.F4) { RoutedEvent = Keyboard.KeyDownEvent });
        var afterF4 = qat.IsOverflowOpen;
        qat.RaiseEvent(new KeyEventArgs(Key.F4) { RoutedEvent = Keyboard.KeyDownEvent });
        var afterSecondF4 = qat.IsOverflowOpen;
        window.Close();

        await Assert.That(openedFirst).IsTrue();
        await Assert.That(afterDismiss).IsFalse();
        await Assert.That(afterEscape).IsFalse();
        await Assert.That(afterF4).IsTrue();
        await Assert.That(afterSecondF4).IsFalse();
    }

    /// <summary>Verifies a dismiss request that comes from the overflow button itself is cancelled, so that the button can toggle the popup.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DismissRequestFromTheOverflowButtonIsCancelled()
    {
        var (window, qat) = ShowOverflowing();
        var button = RibbonQuickAccessToolBarScene.Find<RibbonToggleButton>(qat, RibbonQuickAccessToolBarScene.OverflowButtonName);
        qat.IsOverflowOpen = true;
        var args = new RibbonDismissPopupEventArgs(RibbonDismissPopupMode.Always) { RoutedEvent = RibbonControlService.DismissPopupEvent };

        button.RaiseEvent(args);
        var stillOpen = qat.IsOverflowOpen;
        var handled = args.Handled;
        window.Close();

        await Assert.That(stillOpen).IsTrue();
        await Assert.That(handled).IsTrue();
    }

    /// <summary>Verifies the key tip of the overflow button is hidden while the button is not shown, and placed at the middle of the button otherwise.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PlacesTheKeyTipOfTheOverflowButton()
    {
        var (window, qat) = ShowOverflowing();
        var button = RibbonQuickAccessToolBarScene.Find<RibbonToggleButton>(qat, RibbonQuickAccessToolBarScene.OverflowButtonName);
        var shown = Activate(button);
        var shownPlacement = (shown.KeyTipVisibility, shown.KeyTipHorizontalPlacement, shown.KeyTipVerticalPlacement);

        qat.Width = WindowWidth;
        qat.Measure(new(WindowWidth, WindowHeight));
        qat.Arrange(new(0, 0, WindowWidth, WindowHeight));
        var hidden = Activate(button).KeyTipVisibility;
        window.Close();

        await Assert.That(shownPlacement).IsEqualTo((Visibility.Visible, KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter, KeyTipVerticalPlacement.KeyTipTopAtTargetCenter));
        await Assert.That(hidden).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>Verifies accessing the key tip of the overflow button opens the popup and hands the key tips over to it, and only for the button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AccessingTheKeyTipOfTheOverflowButtonOpensThePopup()
    {
        var (window, qat) = ShowOverflowing();
        var button = RibbonQuickAccessToolBarScene.Find<RibbonToggleButton>(qat, RibbonQuickAccessToolBarScene.OverflowButtonName);
        var popup = RibbonQuickAccessToolBarScene.Find<Popup>(qat, RibbonQuickAccessToolBarScene.OverflowPopupName);
        var other = new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.PreviewKeyTipAccessedEvent };
        qat.RaiseEvent(other);
        var untouched = (qat.IsOverflowOpen, other.Handled);
        var accessed = new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.PreviewKeyTipAccessedEvent };

        button.RaiseEvent(accessed);
        var opened = (qat.IsOverflowOpen, accessed.Handled, ReferenceEquals(accessed.TargetKeyTipScope, popup.Child));
        var scope = popup.Child is not null && KeyTipService.GetIsKeyTipScope(popup.Child);
        window.Close();

        await Assert.That(untouched).IsEqualTo((false, false));
        await Assert.That(opened).IsEqualTo((true, true, true));
        await Assert.That(scope).IsTrue();
    }

    /// <summary>Verifies accessing the key tip of the overflow button of a toolbar without overflow handles the key tip and opens nothing.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AccessingTheKeyTipWithoutOverflowOpensNothing()
    {
        var qat = RibbonQuickAccessToolBarScene.Create(1, WindowWidth);
        var button = RibbonQuickAccessToolBarScene.Find<RibbonToggleButton>(qat, RibbonQuickAccessToolBarScene.OverflowButtonName);
        var accessed = new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.PreviewKeyTipAccessedEvent };

        button.RaiseEvent(accessed);

        await Assert.That(qat.IsOverflowOpen).IsFalse();
        await Assert.That(accessed.Handled).IsTrue();
        await Assert.That(accessed.TargetKeyTipScope).IsNull();
    }

    /// <summary>Verifies the controls that get a generated key tip are those of the toolbar and then those of the overflow popup, without the ones that have a key tip.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ListsTheControlsForGeneratedKeyTips()
    {
        var (window, qat) = ShowOverflowing();
        var overflow = RibbonQuickAccessToolBarScene.Find<RibbonQuickAccessToolBarOverflowPanel>(qat, RibbonQuickAccessToolBarScene.OverflowPanelName);
        var buttons = new List<object>();
        for (var i = 0; i < Three; i++)
        {
            buttons.Add(((ContentControl)qat.ItemContainerGenerator.ContainerFromIndex(i)!).Content!);
        }

        var all = ReadKeyTipElements(qat);
        var ofPopup = ReadKeyTipElements(overflow);
        KeyTipService.SetKeyTip((DependencyObject)buttons[1], "B");
        var withoutTheOneWithAKeyTip = ReadKeyTipElements(qat);
        window.Close();

        await Assert.That(all.Count).IsEqualTo(Three);
        await Assert.That(ofPopup.Count).IsEqualTo(Three);
        for (var i = 0; i < Three; i++)
        {
            await Assert.That(all[i]).IsSameReferenceAs(buttons[i]);
            await Assert.That(ofPopup[i]).IsSameReferenceAs(buttons[i]);
        }

        await Assert.That(withoutTheOneWithAKeyTip.Count).IsEqualTo(Two);
        await Assert.That(withoutTheOneWithAKeyTip[1]).IsSameReferenceAs(buttons[Two]);
    }

    /// <summary>Shows a window with a toolbar that is too narrow for its buttons.</summary>
    /// <returns>The window and the toolbar.</returns>
    private static (Window Window, RibbonQuickAccessToolBar ToolBar) ShowOverflowing()
    {
        var qat = new RibbonQuickAccessToolBar { Width = TwoButtons, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        for (var i = 0; i < Three; i++)
        {
            _ = qat.Items.Add(RibbonQuickAccessToolBarScene.CreateButton());
        }

        var window = new Window { Content = qat, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        KeyTipScene.Pump();
        return (window, qat);
    }

    /// <summary>Reads the elements the key tip service generates key tips for.</summary>
    /// <param name="element">The element that lists them.</param>
    /// <returns>The elements.</returns>
    private static List<object> ReadKeyTipElements(DependencyObject element)
    {
        var elements = (IEnumerable<DependencyObject>)typeof(KeyTipService).GetMethod("GetKeyTipAutoGenerationElements", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [element])!;
        List<object> result = [];
        result.AddRange(elements);
        return result;
    }

    /// <summary>Raises the event that asks an element where to place its key tip.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The event data after the handlers ran.</returns>
    private static ActivatingKeyTipEventArgs Activate(UIElement element)
    {
        var args = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent };
        element.RaiseEvent(args);
        return args;
    }
}
