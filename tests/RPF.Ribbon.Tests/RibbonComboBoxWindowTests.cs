// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Input;

namespace RPF.Ribbon.Tests;

/// <summary>Opens the drop down of ribbon combo boxes in a shown window, and uses the keyboard in it.</summary>
[NotInParallel]
public sealed class RibbonComboBoxWindowTests
{
    /// <summary>The first text.</summary>
    private const string Alpha = "Alpha";

    /// <summary>The second text.</summary>
    private const string Beta = "Beta";

    /// <summary>The third text.</summary>
    private const string Gamma = "Gamma";

    /// <summary>The space the popup may overlap the box by, which is the offset of the popup.</summary>
    private const double PopupOverlap = 2;

    /// <summary>Verifies the drop down opens in the popup below the combo box, at least as wide as the box, and closes again.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DropDownOpensBelowTheBox()
    {
        var (window, comboBox) = ShowCombo(false);
        var popup = RibbonComboBoxScene.Find<Popup>(comboBox, "PART_Popup");
        var box = RibbonComboBoxScene.Find<Border>(comboBox, nameof(Border));
        List<string> events = [];
        comboBox.DropDownOpened += (_, _) => events.Add("opened");
        comboBox.DropDownClosed += (_, _) => events.Add("closed");

        comboBox.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var host = RibbonTestSetup.Hosts.FindOwned(window);
        var origin = box.PointToScreen(default);
        var opened = (comboBox.IsDropDownOpen, popup.IsOpen, host?.IsOpen);
        var bounds = host?.PopupBounds ?? Rect.Empty;
        comboBox.IsDropDownOpen = false;
        var closed = (comboBox.IsDropDownOpen, popup.IsOpen);
        window.Close();

        await Assert.That(opened).IsEqualTo((true, true, (bool?)true));
        await Assert.That(bounds.Y).IsGreaterThanOrEqualTo(origin.Y + box.ActualHeight - PopupOverlap);
        await Assert.That(bounds.Width).IsGreaterThanOrEqualTo(box.ActualWidth);
        await Assert.That(closed).IsEqualTo((false, false));
        await Assert.That(events).IsEquivalentTo(["opened", "closed"]);
    }

    /// <summary>Verifies the toggle button is bound to the drop down of the combo box in both directions.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToggleButtonIsBoundToTheDropDown()
    {
        var (window, comboBox) = ShowCombo(false);
        var toggle = RibbonComboBoxScene.Find<RibbonToggleButton>(comboBox, "PART_ToggleButton");

        comboBox.IsDropDownOpen = true;
        var opened = toggle.IsChecked;
        toggle.IsChecked = false;
        var closed = comboBox.IsDropDownOpen;
        window.Close();

        await Assert.That(opened).IsTrue();
        await Assert.That(closed).IsFalse();
    }

    /// <summary>Verifies opening the drop down puts the selection aside and highlights it, and the tooltip is not shown while it is open.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OpeningPutsTheSelectionAside()
    {
        var (window, comboBox) = ShowCombo(false);
        var gallery = RibbonComboBoxScene.FirstGallery(comboBox)!;
        var second = RibbonComboBoxScene.Item(gallery, 0, 1);
        gallery.SelectedItem = second;

        comboBox.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var state = (RibbonComboBoxScene.IsSelectedItemCached(comboBox), gallery.SelectedItem, gallery.HighlightedItem, comboBox.Text);
        var toolTipEnabled = ToolTipService.GetIsEnabled(comboBox);
        window.Close();

        await Assert.That(state.Item1).IsTrue();
        await Assert.That(state.SelectedItem).IsNull();
        await Assert.That(state.HighlightedItem).IsSameReferenceAs(second);
        await Assert.That(state.Text).IsEqualTo(Beta);
        await Assert.That(toolTipEnabled).IsFalse();
    }

    /// <summary>Verifies the Escape key puts the selection back, and closes the drop down.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EscapeCancelsTheChoice()
    {
        var (window, comboBox) = ShowCombo(false);
        var gallery = RibbonComboBoxScene.FirstGallery(comboBox)!;
        var first = RibbonComboBoxScene.Item(gallery, 0, 0);
        var third = RibbonComboBoxScene.Item(gallery, 1, 0);
        gallery.SelectedItem = first;
        comboBox.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        RibbonComboBoxScene.Highlight(gallery, third);
        var highlighted = comboBox.Text;

        var escape = Press(comboBox, Key.Escape);
        var state = (comboBox.IsDropDownOpen, RibbonComboBoxScene.IsSelectedItemCached(comboBox), gallery.SelectedItem, gallery.HighlightedItem, comboBox.Text);
        window.Close();

        await Assert.That(highlighted).IsEqualTo(Gamma);
        await Assert.That(escape.Handled).IsTrue();
        await Assert.That(state.IsDropDownOpen).IsFalse();
        await Assert.That(state.Item2).IsFalse();
        await Assert.That(state.SelectedItem).IsSameReferenceAs(first);
        await Assert.That(state.HighlightedItem).IsNull();
        await Assert.That(state.Text).IsEqualTo(Alpha);
    }

    /// <summary>Verifies the Enter key makes the highlighted item the selection, and dismisses the popups.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EnterCommitsTheChoice()
    {
        var (window, comboBox) = ShowCombo(false);
        var gallery = RibbonComboBoxScene.FirstGallery(comboBox)!;
        var third = RibbonComboBoxScene.Item(gallery, 1, 0);
        gallery.SelectedItem = RibbonComboBoxScene.Item(gallery, 0, 0);
        comboBox.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        RibbonComboBoxScene.Highlight(gallery, third);
        var dismissed = 0;
        RibbonControlService.AddDismissPopupHandler(window, (_, _) => dismissed++);

        var enter = Press(comboBox, Key.Enter);
        var state = (comboBox.IsDropDownOpen, RibbonComboBoxScene.IsSelectedItemCached(comboBox), gallery.SelectedItem, gallery.HighlightedItem, comboBox.Text);
        window.Close();

        await Assert.That(enter.Handled).IsTrue();
        await Assert.That(dismissed).IsEqualTo(1);
        await Assert.That(state.IsDropDownOpen).IsFalse();
        await Assert.That(state.Item2).IsFalse();
        await Assert.That(state.SelectedItem).IsSameReferenceAs(third);
        await Assert.That(state.HighlightedItem).IsNull();
        await Assert.That(state.Text).IsEqualTo(Gamma);
    }

    /// <summary>Verifies the Enter key of a combo box that is not editable and is closed is left alone.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EnterOnAClosedComboBoxIsNotHandled()
    {
        var (window, comboBox) = ShowCombo(false);

        var enter = Press(comboBox, Key.Enter);
        window.Close();

        await Assert.That(enter.Handled).IsFalse();
    }

    /// <summary>Verifies the Enter key of an editable combo box that is closed commits the text and is handled.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EnterOnAnEditableComboBoxCommitsTheText()
    {
        var (window, comboBox) = ShowCombo(true);
        var dismissed = 0;
        RibbonControlService.AddDismissPopupHandler(window, (_, _) => dismissed++);

        var enter = Press(comboBox, Key.Enter);
        window.Close();

        await Assert.That(enter.Handled).IsTrue();
        await Assert.That(dismissed).IsEqualTo(1);
    }

    /// <summary>Verifies the Escape key on a closed editable combo box that has put its selection aside cancels the edit and is handled.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EscapeCancelsTheEditOfAClosedEditableComboBox()
    {
        var (window, comboBox) = ShowCombo(true);
        var gallery = RibbonComboBoxScene.FirstGallery(comboBox)!;
        var first = RibbonComboBoxScene.Item(gallery, 0, 0);
        gallery.SelectedItem = first;
        RibbonComboBoxScene.TextBox(comboBox)!.Text = "Be";
        var cached = RibbonComboBoxScene.IsSelectedItemCached(comboBox);

        var escape = Press(comboBox, Key.Escape);
        var state = (RibbonComboBoxScene.IsSelectedItemCached(comboBox), gallery.SelectedItem, comboBox.Text);
        window.Close();

        await Assert.That(cached).IsTrue();
        await Assert.That(escape.Handled).IsTrue();
        await Assert.That(state.Item1).IsFalse();
        await Assert.That(state.SelectedItem).IsSameReferenceAs(first);
        await Assert.That(state.Text).IsEqualTo(Alpha);
    }

    /// <summary>Verifies the arrow keys of the open drop down highlight the items: down starts at the first, then goes on, and up goes back.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ArrowKeysHighlightTheItems()
    {
        var (window, comboBox) = ShowCombo(false);
        _ = comboBox.Focus();
        comboBox.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var gallery = RibbonComboBoxScene.FirstGallery(comboBox)!;

        var down = PressPreview(comboBox, Key.Down);
        var first = comboBox.Text;
        _ = PressPreview(comboBox, Key.Down);
        var second = comboBox.Text;
        _ = PressPreview(comboBox, Key.Up);
        var back = comboBox.Text;
        window.Close();

        await Assert.That(down.Handled).IsTrue();
        await Assert.That(first).IsNotEmpty();
        await Assert.That(second).IsNotEqualTo(first);
        await Assert.That(back).IsEqualTo(first);
        await Assert.That(gallery.HighlightedItem).IsNotNull();
    }

    /// <summary>Verifies the down key opens the drop down of an editable combo box, and is left alone on one that is not editable.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DownOpensTheDropDownOfAnEditableComboBox()
    {
        var (editableWindow, editable) = ShowCombo(true);
        var (plainWindow, plain) = ShowCombo(false);
        _ = editable.Focus();
        var editableDown = PressPreview(editable, Key.Down);

        // The drop down is read before the focus moves to the other window, which takes the menu mode and the capture of the first combo box away.
        var editableOpened = editable.IsDropDownOpen;
        _ = plain.Focus();
        var plainDown = PressPreview(plain, Key.Down);
        var states = (editableOpened, plain.IsDropDownOpen);
        editableWindow.Close();
        plainWindow.Close();

        await Assert.That(editableDown.Handled).IsTrue();
        await Assert.That(plainDown.Handled).IsFalse();
        await Assert.That(states).IsEqualTo((true, false));
    }

    /// <summary>Verifies the navigation keys are left alone while nothing in the combo box has the focus.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeysAreLeftAloneWithoutTheFocus()
    {
        var (window, comboBox) = ShowCombo(false);
        comboBox.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        _ = Keyboard.Focus(null);

        var down = PressPreview(comboBox, Key.Down);
        window.Close();

        await Assert.That(down.Handled).IsFalse();
    }

    /// <summary>Verifies the Space key opens the drop down when it is released.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SpaceOpensTheDropDownOnKeyUp()
    {
        var (window, comboBox) = ShowCombo(false);
        _ = comboBox.Focus();

        var up = new KeyEventArgs(Key.Space) { RoutedEvent = Keyboard.KeyUpEvent, Source = comboBox };
        comboBox.RaiseEvent(up);
        var opened = comboBox.IsDropDownOpen;
        window.Close();

        await Assert.That(up.Handled).IsTrue();
        await Assert.That(opened).IsTrue();
    }

    /// <summary>Verifies text typed while the combo box has the focus searches the categories, and is handled even when nothing matches.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TypedTextSearchesTheGallery()
    {
        var (window, comboBox) = ShowCombo(false);
        _ = comboBox.Focus();

        var matching = TextInput(comboBox, "G");
        var nothing = TextInput(comboBox, "Q");
        comboBox.IsTextSearchEnabled = false;
        var disabled = TextInput(comboBox, "G");
        window.Close();

        await Assert.That(matching.Handled).IsTrue();
        await Assert.That(nothing.Handled).IsTrue();
        await Assert.That(disabled.Handled).IsFalse();
    }

    /// <summary>Verifies the focus of an editable combo box goes to its text box, with the text selected.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FocusGoesToTheTextBox()
    {
        var (window, comboBox) = ShowCombo(true);
        comboBox.Text = Alpha;

        _ = comboBox.Focus();
        var textBox = RibbonComboBoxScene.TextBox(comboBox)!;
        var state = (textBox.IsKeyboardFocused, textBox.SelectionLength);
        window.Close();

        await Assert.That(state).IsEqualTo((true, Alpha.Length));
    }

    /// <summary>Verifies the focus rectangle shows while the keyboard focus is in the combo box and the drop down is closed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FocusRectangleShowsWhileFocused()
    {
        var (window, comboBox) = ShowCombo(false);
        var before = comboBox.ShowKeyboardCues;

        // The focus rectangle only shows when the keyboard was used last, so a key is pressed first.
        _ = Press(comboBox, Key.LeftShift);
        _ = comboBox.Focus();
        var focused = comboBox.ShowKeyboardCues;
        comboBox.IsDropDownOpen = true;
        var open = comboBox.ShowKeyboardCues;
        window.Close();

        await Assert.That(before).IsFalse();
        await Assert.That(focused).IsTrue();
        await Assert.That(open).IsFalse();
    }

    /// <summary>Verifies a click on the text box of an editable combo box moves the focus into the combo box and is handled, unless the drop down stays open on an edit.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ClickOnTheTextBoxClaimsTheFocus()
    {
        var (window, comboBox) = ShowCombo(true);
        var textBox = RibbonComboBoxScene.TextBox(comboBox)!;
        _ = Keyboard.Focus(null);

        var click = PressMouse(textBox);
        var claimed = (click.Handled, comboBox.IsKeyboardFocusWithin);
        comboBox.IsDropDownOpen = true;
        comboBox.StaysOpenOnEdit = true;
        var stays = PressMouse(textBox);
        var stillOpen = comboBox.IsDropDownOpen;
        window.Close();

        await Assert.That(claimed).IsEqualTo((true, true));
        await Assert.That(stays.Handled).IsFalse();
        await Assert.That(stillOpen).IsTrue();
    }

    /// <summary>Verifies the key tip of an editable combo box puts the focus in the text box, and the one of a combo box that is not editable opens the drop down.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipAccessedFocusesTheTextBoxOrOpensTheDropDown()
    {
        var (editableWindow, editable) = ShowCombo(true);
        var (plainWindow, plain) = ShowCombo(false);
        var editableAccessed = new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.KeyTipAccessedEvent, Source = editable };
        var plainAccessed = new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.KeyTipAccessedEvent, Source = plain };

        editable.RaiseEvent(editableAccessed);
        RibbonMenuScene.Pump();
        var focused = RibbonComboBoxScene.TextBox(editable)!.IsKeyboardFocused;
        plain.RaiseEvent(plainAccessed);
        RibbonMenuScene.Pump();
        var states = (focused, editable.IsDropDownOpen, plain.IsDropDownOpen, editableAccessed.Handled, plainAccessed.Handled);
        editableWindow.Close();
        plainWindow.Close();

        await Assert.That(states).IsEqualTo((true, false, true, true, true));
    }

    /// <summary>Verifies the key tip is placed at the bottom of a large combo box and at the text box of one that is not large.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipIsPlacedAtTheBox()
    {
        var (window, comboBox) = ShowCombo(true);
        comboBox.ControlSizeDefinition = new() { ImageSize = RibbonImageSize.Small, IsLabelVisible = true };
        var small = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent, Source = comboBox };
        comboBox.RaiseEvent(small);
        comboBox.ControlSizeDefinition = new() { ImageSize = RibbonImageSize.Large, IsLabelVisible = true };
        var large = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent, Source = comboBox };
        comboBox.RaiseEvent(large);
        window.Close();

        await Assert.That(small.KeyTipHorizontalPlacement).IsEqualTo(KeyTipHorizontalPlacement.KeyTipLeftAtTargetCenter);
        await Assert.That(small.PlacementTarget).IsSameReferenceAs(RibbonComboBoxScene.TextBox(comboBox));
        await Assert.That(large.KeyTipVerticalPlacement).IsEqualTo(KeyTipVerticalPlacement.KeyTipCenterAtTargetBottom);
    }

    /// <summary>Verifies an element in the popup that takes the keyboard focus keeps the keyboard focus within the combo box, so nothing is committed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FocusInThePopupIsWithinTheComboBox()
    {
        var (window, comboBox) = ShowCombo(false);
        var gallery = RibbonComboBoxScene.FirstGallery(comboBox)!;
        var inPopup = new RibbonMenuItem { Header = "Command" };
        _ = comboBox.Items.Add(inPopup);
        _ = comboBox.Focus();
        comboBox.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        _ = PressPreview(comboBox, Key.Down);
        var highlighted = gallery.HighlightedItem;

        var focused = inPopup.Focus();
        RibbonMenuScene.Pump();
        var state = (focused, comboBox.IsKeyboardFocusWithin, comboBox.IsDropDownOpen);
        var selected = gallery.SelectedItem;
        var stillHighlighted = gallery.HighlightedItem;
        window.Close();

        await Assert.That(highlighted).IsNotNull();
        await Assert.That(state).IsEqualTo((true, true, true));
        await Assert.That(selected).IsNull();
        await Assert.That(stillHighlighted).IsEqualTo(highlighted);
    }

    /// <summary>Verifies the pending choice is committed once the keyboard focus leaves the combo box and its popup.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LeavingTheComboBoxAndItsPopupCommitsTheChoice()
    {
        var (window, comboBox) = ShowCombo(false);
        var gallery = RibbonComboBoxScene.FirstGallery(comboBox)!;
        _ = comboBox.Focus();
        comboBox.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        _ = PressPreview(comboBox, Key.Down);
        var highlighted = gallery.HighlightedItem;

        _ = Keyboard.Focus(null);
        var committed = RibbonMenuScene.PumpUntil(() => gallery.SelectedItem is not null);
        var selected = gallery.SelectedItem;
        window.Close();

        await Assert.That(committed).IsTrue();
        await Assert.That(selected).IsEqualTo(highlighted);
    }

    /// <summary>Shows a combo box with three items in a window.</summary>
    /// <param name="editable">Whether the combo box is editable.</param>
    /// <returns>The window and the combo box.</returns>
    private static (Window Window, RibbonComboBox ComboBox) ShowCombo(bool editable)
    {
        var comboBox = RibbonComboBoxScene.Create(editable, [Alpha, Beta], [Gamma]);
        var window = RibbonComboBoxScene.Show(comboBox);
        return (window, comboBox);
    }

    /// <summary>Raises a key press at a combo box.</summary>
    /// <param name="comboBox">The combo box.</param>
    /// <param name="key">The key.</param>
    /// <returns>The event data.</returns>
    private static KeyEventArgs Press(RibbonComboBox comboBox, Key key)
    {
        var e = new KeyEventArgs(key) { RoutedEvent = Keyboard.KeyDownEvent, Source = comboBox };
        comboBox.RaiseEvent(e);
        return e;
    }

    /// <summary>Raises the preview of a key press at a combo box.</summary>
    /// <param name="comboBox">The combo box.</param>
    /// <param name="key">The key.</param>
    /// <returns>The event data.</returns>
    private static KeyEventArgs PressPreview(RibbonComboBox comboBox, Key key)
    {
        var e = new KeyEventArgs(key) { RoutedEvent = Keyboard.PreviewKeyDownEvent, Source = comboBox };
        comboBox.RaiseEvent(e);
        return e;
    }

    /// <summary>Raises the typing of a text at a combo box.</summary>
    /// <param name="comboBox">The combo box.</param>
    /// <param name="text">The text.</param>
    /// <returns>The event data.</returns>
    private static TextCompositionEventArgs TextInput(RibbonComboBox comboBox, string text)
    {
        var e = new TextCompositionEventArgs(Keyboard.PrimaryDevice, new(InputManager.Current, comboBox, text)) { RoutedEvent = TextCompositionManager.TextInputEvent, Source = comboBox };
        comboBox.RaiseEvent(e);
        return e;
    }

    /// <summary>Raises the preview of a mouse press at an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The event data.</returns>
    private static MouseButtonEventArgs PressMouse(UIElement element)
    {
        var e = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Mouse.PreviewMouseDownEvent, Source = element };
        element.RaiseEvent(e);
        return e;
    }
}
