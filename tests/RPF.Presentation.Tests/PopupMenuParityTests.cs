// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Tests for the text, menu and popup parity members.</summary>
public class PopupMenuParityTests
{
    /// <summary>A font size used for attached accessors.</summary>
    private const double FontSizeValue = 20;

    /// <summary>A horizontal offset used for placement mirroring.</summary>
    private const double OffsetValue = 7;

    /// <summary>Verifies the TextBlock alignment property and attached font accessors.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextBlockAlignmentAndAttachedAccessors()
    {
        var block = new TextBlock();
        await Assert.That(block.TextAlignment).IsEqualTo(TextAlignment.Left);
        block.TextAlignment = TextAlignment.Center;
        await Assert.That(TextBlock.GetTextAlignment(block)).IsEqualTo(TextAlignment.Center);
        TextBlock.SetFontSize(block, FontSizeValue);
        await Assert.That(TextBlock.GetFontSize(block)).IsEqualTo(FontSizeValue);
        await Assert.That(block.GetPositionFromPoint(new(1, 1), true)).IsNull();
    }

    /// <summary>Verifies popup transparency drives the drop shadow and animation round-trips.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PopupTransparencyAndAnimation()
    {
        var popup = new Popup();
        await Assert.That(popup.HasDropShadow).IsFalse();
        popup.AllowsTransparency = true;
        await Assert.That(popup.AllowsTransparency).IsTrue();
        popup.PopupAnimation = PopupAnimation.Fade;
        await Assert.That(popup.PopupAnimation).IsEqualTo(PopupAnimation.Fade);
    }

    /// <summary>Verifies the root popup mirrors the child placement.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateRootPopupMirrorsChild()
    {
        var popup = new Popup();
        var tip = new ToolTip { HorizontalOffset = OffsetValue };
        Popup.CreateRootPopup(popup, tip);
        await Assert.That(popup.Child).IsSameReferenceAs(tip);
        await Assert.That(popup.HorizontalOffset).IsEqualTo(OffsetValue);
    }

    /// <summary>Verifies the tooltip and service attached properties.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToolTipShadowAndKeyboardFocus()
    {
        var tip = new ToolTip { HasDropShadow = true };
        await Assert.That(ToolTipService.GetHasDropShadow(tip)).IsTrue();
        await Assert.That(tip.ShowsToolTipOnKeyboardFocus).IsNull();
        ToolTipService.SetShowsToolTipOnKeyboardFocus(tip, true);
        await Assert.That(tip.ShowsToolTipOnKeyboardFocus is true).IsTrue();
    }

    /// <summary>Verifies menu item and menu properties.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuItemAndMenuProperties()
    {
        var item = new MenuItem { InputGestureText = "Ctrl+S", Icon = "i" };
        await Assert.That(item.InputGestureText).IsEqualTo("Ctrl+S");
        await Assert.That(item.Icon).IsEqualTo("i");
        await Assert.That(item.IsPressed).IsFalse();
        var menu = new Menu();
        await Assert.That(menu.IsMainMenu).IsTrue();
        menu.UsesItemContainerTemplate = true;
        await Assert.That(menu.UsesItemContainerTemplate).IsTrue();
    }

    /// <summary>Verifies selector attached selection-active state and handlers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectorAttachedState()
    {
        var box = new ListBox();
        await Assert.That(Selector.GetIsSelectionActive(box)).IsFalse();
        var raised = 0;
        RoutedEventHandler handler = (_, _) => raised++;
        Selector.AddSelectedHandler(box, handler);
        box.RaiseEvent(new(Selector.SelectedEvent));
        Selector.RemoveSelectedHandler(box, handler);
        box.RaiseEvent(new(Selector.SelectedEvent));
        await Assert.That(raised).IsEqualTo(1);
    }
}
