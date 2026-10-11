// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the clipboard commands of the text controls and the default context menu that offers them.</summary>
[NotInParallel]
public sealed class TextEditorContextMenuTests
{
    /// <summary>The window extent.</summary>
    private const double Extent = 200;

    /// <summary>The headers of the items of the default menu.</summary>
    private const string ClipboardItems = "Cu_t,_Copy,_Paste";

    /// <summary>A text of six characters.</summary>
    private const string SixCharacters = "abcdef";

    /// <summary>The first selected character of a selection at the end of the text.</summary>
    private const int TailStart = 4;

    /// <summary>The length of a selection at the end of the text.</summary>
    private const int TailLength = 2;

    /// <summary>The position of the mouse inside the text control.</summary>
    private const double Position = 8;

    /// <summary>Stores the menu that opened last on this thread.</summary>
    [ThreadStatic]
    private static ContextMenu? _lastOpened;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Initializes a new instance of the <see cref="TextEditorContextMenuTests"/> class, which watches the menus that open.</summary>
    static TextEditorContextMenuTests() =>
        EventManager.RegisterClassHandler(typeof(ContextMenu), ContextMenu.OpenedEvent, new RoutedEventHandler(static (sender, _) => _lastOpened = (ContextMenu)sender));

    /// <summary>Registers deterministic text measurement and an in-memory clipboard.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new AccessTextTestTextMeasurer();
        _ = InMemoryClipboardBackend.Install();
    }

    /// <summary>Restores the text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The clipboard commands of a text box follow its selection, read-only state and the clipboard.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBoxCommandsFollowSelectionAndReadOnly()
    {
        Clipboard.SetText("clip");
        var box = new TextBox { Text = "abc" };
        var noSelection = (Cut: ApplicationCommands.Cut.CanExecute(null, box), Copy: ApplicationCommands.Copy.CanExecute(null, box), Paste: ApplicationCommands.Paste.CanExecute(null, box));
        box.SelectAll();
        var selected = (Cut: ApplicationCommands.Cut.CanExecute(null, box), Copy: ApplicationCommands.Copy.CanExecute(null, box), Paste: ApplicationCommands.Paste.CanExecute(null, box));
        box.IsReadOnly = true;
        var readOnly = (Cut: ApplicationCommands.Cut.CanExecute(null, box), Copy: ApplicationCommands.Copy.CanExecute(null, box), Paste: ApplicationCommands.Paste.CanExecute(null, box));

        await Assert.That(noSelection).IsEqualTo((false, false, true));
        await Assert.That(selected).IsEqualTo((true, true, true));
        await Assert.That(readOnly).IsEqualTo((false, true, false));
    }

    /// <summary>Running the clipboard commands on a text box copies, cuts and pastes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBoxCommandsRunOnTheirTarget()
    {
        var box = new TextBox { Text = "abc" };
        box.SelectAll();
        ApplicationCommands.Copy.Execute(null, box);
        var copied = Clipboard.GetText();
        ApplicationCommands.Cut.Execute(null, box);
        var afterCut = box.Text;
        ApplicationCommands.Paste.Execute(null, box);

        await Assert.That(copied).IsEqualTo("abc");
        await Assert.That(afterCut).IsEqualTo(string.Empty);
        await Assert.That(box.Text).IsEqualTo("abc");
    }

    /// <summary>A rich text box answers the clipboard commands from its selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RichTextBoxCommandsFollowSelection()
    {
        var box = new RichTextBox();
        box.AppendText("abc");
        box.Selection.Select(box.Document.ContentStart, box.Document.ContentStart);
        var empty = ApplicationCommands.Copy.CanExecute(null, box);
        box.SelectAll();

        await Assert.That(empty).IsFalse();
        await Assert.That(ApplicationCommands.Copy.CanExecute(null, box)).IsTrue();
        await Assert.That(ApplicationCommands.Cut.CanExecute(null, box)).IsTrue();
    }

    /// <summary>A password box never copies or cuts and pastes through the command.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PasswordBoxAllowsOnlyPaste()
    {
        Clipboard.SetText("pw");
        var box = new PasswordBox { Password = "secret" };
        box.SelectAll();
        var state = (Cut: ApplicationCommands.Cut.CanExecute(null, box), Copy: ApplicationCommands.Copy.CanExecute(null, box), Paste: ApplicationCommands.Paste.CanExecute(null, box));
        ApplicationCommands.Paste.Execute(null, box);

        await Assert.That(state).IsEqualTo((false, false, true));
        await Assert.That(box.Password).IsEqualTo("pw");
    }

    /// <summary>A right click on a text box opens the default menu with Cut, Copy and Paste whose commands target the box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightClickOpensTheDefaultMenu()
    {
        var result = await PopupTests.OnUiThread(static factory => Click(factory, new TextBox { Text = "abc" }, MouseButton.Right));

        await Assert.That(result.Opened).IsTrue();
        await Assert.That(result.Items).IsEqualTo(ClipboardItems);
        await Assert.That(result.CommandsTarget).IsTrue();
    }

    /// <summary>The same menu opens for a password box and a rich text box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PasswordBoxAndRichTextBoxOpenTheDefaultMenu()
    {
        var password = await PopupTests.OnUiThread(static factory => Click(factory, new PasswordBox(), MouseButton.Right));
        var rich = await PopupTests.OnUiThread(static factory => Click(factory, new RichTextBox(), MouseButton.Right));

        await Assert.That(password.Opened).IsTrue();
        await Assert.That(password.Items).IsEqualTo(ClipboardItems);
        await Assert.That(rich.Opened).IsTrue();
        await Assert.That(rich.Items).IsEqualTo(ClipboardItems);
    }

    /// <summary>A left click opens no menu.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LeftClickOpensNothing()
    {
        var result = await PopupTests.OnUiThread(static factory => Click(factory, new TextBox { Text = "abc" }, MouseButton.Left));

        await Assert.That(result.Opened).IsFalse();
    }

    /// <summary>A menu of the application replaces the default one, and a menu set to null removes it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ApplicationMenuReplacesTheDefault()
    {
        var custom = await PopupTests.OnUiThread(static factory => Click(factory, new TextBox { Text = "abc", ContextMenu = new() }, MouseButton.Right));
        var none = await PopupTests.OnUiThread(static factory => Click(factory, new TextBox { Text = "abc", ContextMenu = null }, MouseButton.Right));

        await Assert.That(custom.Opened).IsTrue();
        await Assert.That(custom.Items).IsEqualTo(string.Empty);
        await Assert.That(none.Opened).IsFalse();
    }

    /// <summary>A text box that cannot be edited offers the menu only over a selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyTextBoxOffersTheMenuOnlyOverASelection()
    {
        var plain = await PopupTests.OnUiThread(static factory => Click(factory, new TextBox { Text = SixCharacters, IsReadOnly = true }, MouseButton.Right));
        var selected = await PopupTests.OnUiThread(static factory =>
        {
            var box = new TextBox { Text = SixCharacters, IsReadOnly = true };
            box.SelectAll();
            return Click(factory, box, MouseButton.Right);
        });

        await Assert.That(plain.Opened).IsFalse();
        await Assert.That(selected.Opened).IsTrue();
    }

    /// <summary>A right click outside the selection puts the caret there and one inside keeps the selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightClickMovesTheCaretOutsideTheSelection()
    {
        var outside = await PopupTests.OnUiThread(static factory =>
        {
            var box = new TextBox { Text = SixCharacters, SelectionStart = TailStart, SelectionLength = TailLength };
            _ = Click(factory, box, MouseButton.Right);
            return (box.SelectionStart, box.SelectionLength);
        });
        var inside = await PopupTests.OnUiThread(static factory =>
        {
            var box = new TextBox { Text = SixCharacters, SelectionStart = 0, SelectionLength = SixCharacters.Length };
            _ = Click(factory, box, MouseButton.Right);
            return (box.SelectionStart, box.SelectionLength);
        });

        await Assert.That(outside).IsEqualTo((0, 0));
        await Assert.That(inside).IsEqualTo((0, SixCharacters.Length));
    }

    /// <summary>A request from the keyboard opens the menu next to the control without moving the caret.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeyboardRequestOpensTheMenu()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var box = new TextBox { Text = "abc", SelectionStart = 1, SelectionLength = 1 };
            var window = new Window { Width = Extent, Height = Extent, Content = box };
            window.Show();
            window.UpdateLayout();
            var hosts = factory.Hosts.Count;
            box.RaiseEvent((ContextMenuEventArgs)Activator.CreateInstance(typeof(ContextMenuEventArgs), BindingFlags.NonPublic | BindingFlags.Instance, null, [box, true], null)!);
            var opened = factory.Hosts.Count > hosts;
            window.Close();
            return (opened, box.SelectionStart, box.SelectionLength);
        });

        await Assert.That(result).IsEqualTo((true, 1, 1));
    }

    /// <summary>Clicks a button over a text control in a shown window and reports what opened.</summary>
    /// <param name="factory">The host factory of the scenario.</param>
    /// <param name="control">The text control.</param>
    /// <param name="button">The button to click.</param>
    /// <returns>What the click opened.</returns>
    private static ClickResult Click(PopupTests.TestHostFactory factory, FrameworkElement control, MouseButton button)
    {
        var window = new Window { Width = Extent, Height = Extent, Content = control };
        window.Show();
        window.UpdateLayout();
        PopupPresentationRuntime.NotifyPointerMoved(window, new(Position, Position));
        var hosts = factory.Hosts.Count;
        control.DispatchPointerPressed(new(Position, Position), button);
        control.DispatchPointerReleased(new(Position, Position), button);
        var opened = factory.Hosts.Count > hosts;
        var items = new StringBuilder();
        var commandsTarget = false;
        if (opened && _lastOpened is { } menu)
        {
            commandsTarget = true;
            foreach (var element in menu.Items)
            {
                if (element is not MenuItem item)
                {
                    continue;
                }

                _ = items.Length == 0 ? items.Append(item.Header) : items.Append(',').Append(item.Header);
                commandsTarget &= ReferenceEquals(item.CommandTarget, control);
            }
        }

        _lastOpened = null;

        window.Close();
        return new(opened, items.ToString(), commandsTarget);
    }

    /// <summary>What a click opened.</summary>
    /// <param name="Opened">Whether a menu surface opened.</param>
    /// <param name="Items">The headers of the items of the menu.</param>
    /// <param name="CommandsTarget">Whether every item targets the control.</param>
    private sealed record ClickResult(bool Opened, string Items, bool CommandsTarget);
}
