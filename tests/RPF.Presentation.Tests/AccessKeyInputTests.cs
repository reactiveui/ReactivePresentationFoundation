// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that typed access keys, Enter and Escape reach the elements registered for them, as in WPF.</summary>
[NotInParallel]
public sealed class AccessKeyInputTests
{
    /// <summary>The space the trees are laid out in.</summary>
    private const double Surface = 400;

    /// <summary>Stores the previous global text measurement provider.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Supplies deterministic text dimensions and clears focus.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new TestTextMeasurer();
        _ = Keyboard.Focus(null);
    }

    /// <summary>Restores the text measurement provider and clears focus.</summary>
    [After(Test)]
    public void AfterTest()
    {
        _ = Keyboard.Focus(null);
        TextServices.Measurer = _previousMeasurer;
    }

    /// <summary>A character typed with Alt is system text: the text box does not insert it and the button with that access key is clicked.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AltLetterClicksTheButtonWithThatAccessKey()
    {
        var editor = new TextBox();
        var save = new Button { Content = new AccessText { Text = "_Save" } };
        var clicks = 0;
        save.Click += (_, _) => clicks++;
        _ = Layout(editor, save);
        _ = editor.Focus();

        _ = TypeSystemText(editor, "s");

        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(editor.Text).IsEqualTo(string.Empty);
    }

    /// <summary>Text the text box inserts is handled there, so it never reaches an access key.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextTypedIntoATextBoxDoesNotInvokeAnAccessKey()
    {
        var editor = new TextBox();
        var save = new Button { Content = new AccessText { Text = "_Save" } };
        var clicks = 0;
        save.Click += (_, _) => clicks++;
        _ = Layout(editor, save);
        _ = editor.Focus();

        _ = InputManager.Current.ProcessInput(new TextCompositionEventArgs(Keyboard.PrimaryDevice, new TextComposition(InputManager.Current, editor, "s"))
        {
            RoutedEvent = UIElement.PreviewTextInputEvent,
            Source = editor,
        });

        await Assert.That(clicks).IsEqualTo(0);
        await Assert.That(editor.Text).IsEqualTo("s");
    }

    /// <summary>A letter typed while a button has focus invokes the access key without Alt, as WPF does in the default scope.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LetterTypedOnAButtonInvokesAnotherButtonsAccessKey()
    {
        var other = new Button { Content = "Other" };
        var open = new Button { Content = new AccessText { Text = "_Open" } };
        var clicks = 0;
        open.Click += (_, _) => clicks++;
        _ = Layout(other, open);
        _ = other.Focus();

        _ = InputManager.Current.ProcessInput(new TextCompositionEventArgs(Keyboard.PrimaryDevice, new TextComposition(InputManager.Current, other, "o"))
        {
            RoutedEvent = UIElement.PreviewTextInputEvent,
            Source = other,
        });

        await Assert.That(clicks).IsEqualTo(1);
    }

    /// <summary>The access key of a label focuses the label's target.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LabelAccessKeyFocusesItsTarget()
    {
        var first = new TextBox();
        var name = new TextBox();
        var label = new Label { Content = new AccessText { Text = "_Name" }, Target = name };
        _ = Layout(first, label, name);
        _ = first.Focus();

        _ = TypeSystemText(first, "n");

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(name);
        await Assert.That(name.Text).IsEqualTo(string.Empty);
    }

    /// <summary>Enter clicks the default button when the focused element does not accept Enter itself.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnterClicksTheDefaultButton()
    {
        var editor = new TextBox();
        var ok = new Button { Content = "OK", IsDefault = true };
        var clicks = 0;
        ok.Click += (_, _) => clicks++;
        _ = Layout(editor, ok);
        _ = editor.Focus();
        var defaulted = ok.IsDefaulted;

        var args = PressKey(editor, Key.Enter);

        await Assert.That(defaulted).IsTrue();
        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(args.Handled).IsTrue();
    }

    /// <summary>A text box that accepts Enter keeps it, and the default button is not defaulted while it has focus.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ATextBoxThatAcceptsEnterKeepsIt()
    {
        var editor = new TextBox { AcceptsReturn = true };
        var ok = new Button { Content = "OK", IsDefault = true };
        var clicks = 0;
        ok.Click += (_, _) => clicks++;
        _ = Layout(editor, ok);
        _ = editor.Focus();

        _ = PressKey(editor, Key.Enter);

        await Assert.That(ok.IsDefaulted).IsFalse();
        await Assert.That(clicks).IsEqualTo(0);
        await Assert.That(KeyboardNavigation.GetAcceptsReturn(editor)).IsTrue();
    }

    /// <summary>IsDefaulted follows focus, the enabled state and IsDefault.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IsDefaultedFollowsFocusEnabledStateAndIsDefault()
    {
        var editor = new TextBox();
        var ok = new Button { Content = "OK", IsDefault = true };
        _ = Layout(editor, ok);
        var unfocused = ok.IsDefaulted;
        _ = editor.Focus();
        var focused = ok.IsDefaulted;
        ok.IsEnabled = false;
        var disabled = ok.IsDefaulted;
        ok.IsEnabled = true;
        var enabled = ok.IsDefaulted;
        ok.IsDefault = false;

        await Assert.That(unfocused).IsFalse();
        await Assert.That(focused).IsTrue();
        await Assert.That(disabled).IsFalse();
        await Assert.That(enabled).IsTrue();
        await Assert.That(ok.IsDefaulted).IsFalse();
    }

    /// <summary>Escape clicks the cancel button; a disabled cancel button does not take it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EscapeClicksTheCancelButton()
    {
        var editor = new TextBox();
        var cancel = new Button { Content = "Cancel", IsCancel = true };
        var clicks = 0;
        cancel.Click += (_, _) => clicks++;
        _ = Layout(editor, cancel);
        _ = editor.Focus();

        var first = PressKey(editor, Key.Escape);
        cancel.IsEnabled = false;
        var second = PressKey(editor, Key.Escape);

        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(first.Handled).IsTrue();
        await Assert.That(second.Handled).IsFalse();
    }

    /// <summary>When two elements share a key, each press focuses the next one instead of clicking it, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASharedAccessKeyCyclesFocusWithoutClicking()
    {
        var editor = new TextBox();
        var first = new Button { Content = new AccessText { Text = "_Apply" } };
        var second = new Button { Content = new AccessText { Text = "_All" } };
        var clicks = 0;
        first.Click += (_, _) => clicks++;
        second.Click += (_, _) => clicks++;
        _ = Layout(editor, first, second);
        _ = editor.Focus();

        _ = TypeSystemText(editor, "a");
        var afterFirst = Keyboard.FocusedElement;
        _ = TypeSystemText(first, "a");
        var afterSecond = Keyboard.FocusedElement;

        await Assert.That(clicks).IsEqualTo(0);
        await Assert.That(afterFirst).IsSameReferenceAs(first);
        await Assert.That(afterSecond).IsSameReferenceAs(second);
    }

    /// <summary>Hidden and disabled elements are not targets of their access keys.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HiddenOrDisabledButtonsAreNotTargets()
    {
        var editor = new TextBox();
        var hidden = new Button { Content = new AccessText { Text = "_Hidden" } };
        var disabled = new Button { Content = new AccessText { Text = "_Disabled" }, IsEnabled = false };
        var clicks = 0;
        hidden.Click += (_, _) => clicks++;
        disabled.Click += (_, _) => clicks++;
        _ = Layout(editor, hidden, disabled);
        hidden.Visibility = Visibility.Collapsed;
        _ = editor.Focus();

        _ = TypeSystemText(editor, "h");
        _ = TypeSystemText(editor, "d");

        await Assert.That(clicks).IsEqualTo(0);
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(editor);
    }

    /// <summary>The access keys of a tab that is not selected are scoped to the tab, so they are not invoked from outside it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AccessKeysInsideATabThatIsNotSelectedAreNotInvoked()
    {
        var inside = new Button { Content = new AccessText { Text = "_Run" } };
        var tabs = new TabControl();
        _ = tabs.Items.Add(new TabItem { Header = "First", Content = new TextBlock { Text = "first" } });
        var second = new TabItem { Header = "Second", Content = inside };
        _ = tabs.Items.Add(second);
        var editor = new TextBox();
        var clicks = 0;
        inside.Click += (_, _) => clicks++;
        _ = Layout(editor, tabs);
        _ = editor.Focus();
        var scope = new AccessKeyPressedEventArgs("R");
        inside.RaiseEvent(scope);

        _ = TypeSystemText(editor, "r");

        await Assert.That(second.IsSelected).IsFalse();
        await Assert.That(scope.Scope).IsSameReferenceAs(second);
        await Assert.That(clicks).IsEqualTo(0);
    }

    /// <summary>Lays out elements in a stack panel that is the root of the tree.</summary>
    /// <param name="children">The elements.</param>
    /// <returns>The panel.</returns>
    private static StackPanel Layout(params UIElement[] children)
    {
        var root = new StackPanel();
        foreach (var child in children)
        {
            _ = root.Children.Add(child);
        }

        root.Measure(new(Surface, Surface));
        root.Arrange(new(0, 0, Surface, Surface));
        return root;
    }

    /// <summary>Types a character with Alt held on an element through the input manager.</summary>
    /// <param name="source">The element with focus.</param>
    /// <param name="text">The character.</param>
    /// <returns>The preview event that was staged.</returns>
    private static TextCompositionEventArgs TypeSystemText(UIElement source, string text)
    {
        var args = new TextCompositionEventArgs(Keyboard.PrimaryDevice, new SystemComposition(source, text))
        {
            RoutedEvent = UIElement.PreviewTextInputEvent,
            Source = source,
        };
        _ = InputManager.Current.ProcessInput(args);
        return args;
    }

    /// <summary>Presses a key on an element through the input manager.</summary>
    /// <param name="source">The element with focus.</param>
    /// <param name="key">The key.</param>
    /// <returns>The key down event.</returns>
    private static KeyEventArgs PressKey(UIElement source, Key key)
    {
        var down = new KeyEventArgs(key) { RoutedEvent = Keyboard.KeyDownEvent, Source = source };
        _ = InputManager.Current.ProcessInput(down);
        _ = InputManager.Current.ProcessInput(new KeyEventArgs(key) { RoutedEvent = Keyboard.KeyUpEvent, Source = source });
        return down;
    }

    /// <summary>Supplies text dimensions proportional to the text length.</summary>
    private sealed class TestTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }

    /// <summary>A composition whose character was typed with Alt, which WPF reports as system text.</summary>
    private sealed class SystemComposition : TextComposition
    {
        /// <summary>Initializes a new instance of the <see cref="SystemComposition"/> class.</summary>
        /// <param name="source">The element the text goes to.</param>
        /// <param name="text">The character.</param>
        public SystemComposition(IInputElement source, string text)
            : base(InputManager.Current, source, text)
        {
            SystemText = text;
            Text = string.Empty;
        }
    }
}
