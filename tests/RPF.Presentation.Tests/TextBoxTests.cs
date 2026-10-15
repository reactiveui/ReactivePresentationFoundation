// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies Unicode-safe editing and selection.</summary>
public sealed class TextBoxTests
{
    /// <summary>Verifies selection setters and keyboard selection collapse.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NavigationCollapsesSelectionAndHonorsDocumentBoundaries()
    {
        var box = new TextBox { Text = "abc\nxyz" };
        box.SelectionStart = 1;
        box.SelectionLength = "bc".Length;
        var selected = box.SelectedText;
        Press(box, System.Windows.Input.Key.Left);
        var left = box.CaretIndex;
        box.Select(1, "bc".Length);
        Press(box, System.Windows.Input.Key.Right);
        var right = box.CaretIndex;
        Press(box, System.Windows.Input.Key.Home, System.Windows.Input.ModifierKeys.Control);
        var home = box.CaretIndex;
        Press(box, System.Windows.Input.Key.Down);
        var down = box.CaretIndex;
        Press(box, System.Windows.Input.Key.End, System.Windows.Input.ModifierKeys.Control);
        var end = box.CaretIndex;
        Press(box, System.Windows.Input.Key.Left);
        Press(box, System.Windows.Input.Key.Delete);
        var deleted = box.Text;
        await Assert.That(selected).IsEqualTo("bc");
        await Assert.That(left).IsEqualTo(1);
        await Assert.That(right).IsEqualTo("abc".Length);
        await Assert.That(home).IsEqualTo(0);
        await Assert.That(down).IsEqualTo("abc\n".Length);
        await Assert.That(end).IsEqualTo("abc\nxyz".Length);
        await Assert.That(deleted).IsEqualTo("abc\nxy");
    }

    /// <summary>Verifies unhandled keys and filtered input retain text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnacceptedInputRemainsUnhandled()
    {
        var box = new TextBox { Text = "a" };
        var escape = new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Escape) { RoutedEvent = UIElement.KeyDownEvent };
        box.RaiseEvent(escape);
        Insert(box, "\r\n\t");
        var unchanged = box.Text;
        box.SetValue(TextBox.TextProperty, null);
        var empty = box.Text;
        await Assert.That(escape.Handled).IsFalse();
        await Assert.That(unchanged).IsEqualTo("a");
        await Assert.That(empty).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies text-change routing and handler removal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextChangedBubblesAndRemovesTypedHandlers()
    {
        var parent = new Grid();
        var box = new TextBox();
        _ = parent.Children.Add(box);
        var ordinary = 0;
        TextChangedEventHandler handler = (_, _) => ordinary++;
        box.TextChanged += handler;
        var events = new List<RoutedEventArgs>();
        using var subscription = parent.ObserveEvent(TextBox.TextChangedEvent).Subscribe(new Observer<RoutedEventArgs>(events.Add));
        box.Text = "first";
        box.TextChanged -= handler;
        box.Text = "second";
        var source = events[0].Source;
        await Assert.That(ordinary).IsEqualTo(1);
        await Assert.That(events.Count).IsEqualTo("ab".Length);
        await Assert.That(source).IsEqualTo(box);
        await Assert.That(events[0]).IsTypeOf<TextChangedEventArgs>();
    }

    /// <summary>Verifies selection and deletion preserve a joined emoji.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectSnapsOffsetsToJoinedEmojiBoundaries()
    {
        const string family = "👨‍👩‍👧‍👦";
        var box = new TextBox { Text = $"a{family}b" };
        box.Select("ab".Length, 1);
        var selected = box.SelectedText;
        box.SelectedText = string.Empty;
        var remaining = box.Text;
        box.Text = "a😀b";
        box.CaretIndex = "ab".Length;
        var caret = box.CaretIndex;
        var selection = box.SelectionLength;
        await Assert.That(selected).IsEqualTo(family);
        await Assert.That(remaining).IsEqualTo("ab");
        await Assert.That(caret).IsEqualTo(1);
        await Assert.That(selection).IsEqualTo(0);
    }

    /// <summary>Verifies replacement and text notifications.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectedTextReplacementPublishesReactiveAndRoutedChanges()
    {
        var box = new TextBox { Text = "hello" };
        var count = 0;
        var changes = new List<ReactivePropertyChange<object?>>();
        box.TextChanged += (_, _) => count++;
        using var subscription = box.ObserveChanges(TextBox.TextProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(changes.Add));
        box.Select(1, "ell".Length);
        box.SelectedText = "i";
        var text = box.Text;
        var caret = box.CaretIndex;
        await Assert.That(text).IsEqualTo("hio");
        await Assert.That(caret).IsEqualTo("ab".Length);
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(changes.Count).IsEqualTo(1);
    }

    /// <summary>Verifies navigation and deletion preserve text elements.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyDownDeletesWholeEmojiAndCombiningTextElements()
    {
        var box = new TextBox { Text = "a😀e\u0301z" };
        box.CaretIndex = "a😀é".Length;
        Press(box, System.Windows.Input.Key.Back);
        var first = box.Text;
        Press(box, System.Windows.Input.Key.Back);
        var second = box.Text;
        await Assert.That(first).IsEqualTo("a😀z");
        await Assert.That(second).IsEqualTo("az");
    }

    /// <summary>Verifies shifted navigation selects whole graphemes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyDownShiftSelectsAndControlASelectsAll()
    {
        var box = new TextBox { Text = "a😀b" };
        box.CaretIndex = 1;
        Press(box, System.Windows.Input.Key.Right, System.Windows.Input.ModifierKeys.Shift);
        var selected = box.SelectedText;
        Press(box, System.Windows.Input.Key.A, System.Windows.Input.ModifierKeys.Control);
        var all = box.SelectedText;
        await Assert.That(selected).IsEqualTo("😀");
        await Assert.That(all).IsEqualTo("a😀b");
    }

    /// <summary>Verifies maximum length never truncates an emoji.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextInputMaxLengthRejectsPartialTextElements()
    {
        var box = new TextBox { MaxLength = "😀".Length };
        Insert(box, "a😀");
        var first = box.Text;
        box.SelectAll();
        Insert(box, "😀");
        var second = box.Text;
        await Assert.That(first).IsEqualTo("a");
        await Assert.That(second).IsEqualTo("😀");
    }

    /// <summary>Verifies read-only controls still permit selection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadOnlyRejectsInputButAllowsProgrammaticEdits()
    {
        var box = new TextBox { Text = "abc", IsReadOnly = true };
        box.SelectAll();
        Insert(box, "x");
        Press(box, System.Windows.Input.Key.Delete);
        var unchanged = box.Text;
        box.SelectedText = "new";
        var edited = box.Text;
        box.AppendText("!");
        var appended = box.Text;
        box.Clear();
        var cleared = box.Text;
        await Assert.That(unchanged).IsEqualTo("abc");
        await Assert.That(edited).IsEqualTo("new");
        await Assert.That(appended).IsEqualTo("new!");
        await Assert.That(cleared).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies return and tab input is opt-in.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextInputFiltersReturnAndTabsUnlessAccepted()
    {
        var box = new TextBox();
        Insert(box, "a\r\n\tb");
        var single = box.Text;
        box.AcceptsReturn = true;
        box.AcceptsTab = true;
        Press(box, System.Windows.Input.Key.Return);
        Press(box, System.Windows.Input.Key.Tab);
        Insert(box, "c");
        var multi = box.Text;
        Press(box, System.Windows.Input.Key.Home);
        var home = box.CaretIndex;
        Press(box, System.Windows.Input.Key.Up);
        var up = box.CaretIndex;
        await Assert.That(single).IsEqualTo("ab");
        await Assert.That(multi).IsEqualTo("ab\r\n\tc");
        await Assert.That(home).IsEqualTo("ab\r\n".Length);
        await Assert.That(up).IsEqualTo(0);
    }

    /// <summary>Dispatches a physical key.</summary>
    /// <param name="box">The editing control.</param>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The held modifiers.</param>
    private static void Press(TextBox box, System.Windows.Input.Key key, System.Windows.Input.ModifierKeys modifiers = System.Windows.Input.ModifierKeys.None) =>
        box.RaiseEvent(new System.Windows.Input.KeyEventArgs(key, modifiers) { RoutedEvent = UIElement.KeyDownEvent });

    /// <summary>Dispatches committed text.</summary>
    /// <param name="box">The editing control.</param>
    /// <param name="text">The inserted text.</param>
    private static void Insert(TextBox box, string text) => box.RaiseEvent(new System.Windows.Input.TextCompositionEventArgs(text) { RoutedEvent = UIElement.TextInputEvent });
}
