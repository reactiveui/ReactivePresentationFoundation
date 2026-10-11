// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the context menu, its attached service and the members that expose it.</summary>
[NotInParallel]
public sealed class ContextMenuTests
{
    /// <summary>A displacement used to check attached values.</summary>
    private const double Offset = 7;

    /// <summary>The service attached properties start with the WPF defaults.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ServiceDefaultsMatchWpf()
    {
        var element = new Border();

        await Assert.That(ContextMenuService.GetContextMenu(element)).IsNull();
        await Assert.That(ContextMenuService.GetHorizontalOffset(element)).IsEqualTo(0D);
        await Assert.That(ContextMenuService.GetVerticalOffset(element)).IsEqualTo(0D);
        await Assert.That(ContextMenuService.GetHasDropShadow(element)).IsFalse();
        await Assert.That(ContextMenuService.GetPlacementTarget(element)).IsNull();
        await Assert.That(ContextMenuService.GetPlacementRectangle(element)).IsEqualTo(Rect.Empty);
        await Assert.That(ContextMenuService.GetPlacement(element)).IsEqualTo(PlacementMode.MousePoint);
        await Assert.That(ContextMenuService.GetShowOnDisabled(element)).IsFalse();
        await Assert.That(ContextMenuService.GetIsEnabled(element)).IsTrue();
    }

    /// <summary>The service setters store values that a menu reads as its own.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ServiceSettersStoreValues()
    {
        var element = new Border();
        var menu = new ContextMenu();

        ContextMenuService.SetContextMenu(element, menu);
        ContextMenuService.SetHorizontalOffset(element, Offset);
        ContextMenuService.SetPlacement(element, PlacementMode.Bottom);

        await Assert.That(element.ContextMenu).IsSameReferenceAs(menu);
        await Assert.That(ContextMenuService.GetHorizontalOffset(element)).IsEqualTo(Offset);
        await Assert.That(ContextMenuService.GetPlacement(element)).IsEqualTo(PlacementMode.Bottom);
        await Assert.That(static () => ContextMenuService.GetContextMenu(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>A new menu is closed, keeps its popup defaults and exposes its automation peer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MenuDefaultsAndPeer()
    {
        var menu = new ContextMenu();

        await Assert.That(menu.IsOpen).IsFalse();
        await Assert.That(menu.StaysOpen).IsFalse();
        await Assert.That(menu.Placement).IsEqualTo(PlacementMode.MousePoint);
        await Assert.That(menu.HorizontalOffset).IsEqualTo(0D);
        await Assert.That(menu.PlacementTarget).IsNull();
        await Assert.That(menu.IsTabStop).IsFalse();
        var peer = UIElementAutomationPeer.CreatePeerForElement(menu);
        await Assert.That(peer).IsTypeOf<ContextMenuAutomationPeer>();
        await Assert.That(peer!.GetClassName()).IsEqualTo("ContextMenu");
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Menu);
        await Assert.That(peer.IsContentElement()).IsFalse();
    }

    /// <summary>Framework content exposes the same context menu property as framework elements.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContentElementExposesContextMenu()
    {
        var content = new Run();
        var menu = new ContextMenu();

        content.ContextMenu = menu;

        await Assert.That(ContextMenuService.GetContextMenu(content)).IsSameReferenceAs(menu);
        await Assert.That(FrameworkContentElement.ContextMenuProperty).IsSameReferenceAs(FrameworkElement.ContextMenuProperty);
    }

    /// <summary>A handler of the opening event can cancel the menu and receives the unavailable keyboard position.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OpeningHandlerCancelsMenuForKeyboardRequest()
    {
        var element = new Border();
        var menu = new ContextMenu();
        element.ContextMenu = menu;
        ContextMenuEventArgs? received = null;
        element.ContextMenuOpening += (_, e) =>
        {
            received = e;
            e.Handled = true;
        };

        element.RaiseEvent(new KeyEventArgs(Key.Apps) { RoutedEvent = UIElement.KeyUpEvent });

        await Assert.That(received).IsNotNull();
        await Assert.That(received!.CursorLeft).IsEqualTo(-1D);
        await Assert.That(received.CursorTop).IsEqualTo(-1D);
        await Assert.That(menu.IsOpen).IsFalse();
    }

    /// <summary>Handlers can only be attached to input elements.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HandlersRequireInputElement()
    {
        static void Handler(object sender, ContextMenuEventArgs e) => e.Handled = sender is null;

        await Assert.That(static () => ContextMenuService.AddContextMenuOpeningHandler(new DependencyObjectStub(), Handler)).Throws<ArgumentException>();
        await Assert.That(static () => ContextMenuService.AddContextMenuClosingHandler(null!, Handler)).Throws<ArgumentNullException>();
    }

    /// <summary>The grid view context menu reaches the header row presenter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GridViewColumnHeaderContextMenuIsExposed()
    {
        var menu = new ContextMenu();
        var view = new GridView { ColumnHeaderContextMenu = menu };
        var presenter = new GridViewHeaderRowPresenter { ColumnHeaderContextMenu = menu };

        await Assert.That(view.ColumnHeaderContextMenu).IsSameReferenceAs(menu);
        await Assert.That(presenter.ColumnHeaderContextMenu).IsSameReferenceAs(menu);
        await Assert.That(GridViewHeaderRowPresenter.ColumnHeaderContextMenuProperty).IsSameReferenceAs(GridView.ColumnHeaderContextMenuProperty);
    }

    /// <summary>A dependency object that is not an input element.</summary>
    private sealed class DependencyObjectStub : DependencyObject;
}
