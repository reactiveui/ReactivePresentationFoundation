// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies a <see cref="TextBox"/> raises <c>TextChanged</c> after the caret and the selection are updated, as WPF does.</summary>
public sealed class TextBoxTextChangedOrderTests
{
    /// <summary>The caret position after typing "ab" into an empty box.</summary>
    private const int AfterTyped = 2;

    /// <summary>The length of the text typed and replaced in these tests.</summary>
    private const int Selected = 3;

    /// <summary>Verifies a handler sees the caret behind typed text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingRaisesTextChangedAfterTheCaretMoved()
    {
        var box = new TextBox();
        var seen = new List<(int Start, int Length, string Text)>();
        box.TextChanged += (_, _) => seen.Add((box.SelectionStart, box.SelectionLength, box.Text));

        Insert(box, "ab");

        await Assert.That(seen.Count).IsEqualTo(1);
        await Assert.That(seen[0]).IsEqualTo((AfterTyped, 0, "ab"));
    }

    /// <summary>Verifies a handler sees the caret behind text that replaced the selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacingTheSelectionRaisesTextChangedAfterTheCaretMoved()
    {
        var box = new TextBox { Text = "abc" };
        box.SelectAll();
        var seen = new List<(int Start, int Length, string Text)>();
        box.TextChanged += (_, _) => seen.Add((box.SelectionStart, box.SelectionLength, box.Text));

        box.SelectedText = "xy";

        await Assert.That(seen.Count).IsEqualTo(1);
        await Assert.That(seen[0]).IsEqualTo((AfterTyped, 0, "xy"));
    }

    /// <summary>Verifies a handler sees the caret where deleting left it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeletingRaisesTextChangedAfterTheCaretMoved()
    {
        var box = new TextBox { Text = "abc" };
        box.Select(AfterTyped, 0);
        var seen = new List<(int Start, int Length, string Text)>();
        box.TextChanged += (_, _) => seen.Add((box.SelectionStart, box.SelectionLength, box.Text));

        Press(box, System.Windows.Input.Key.Back);

        await Assert.That(seen.Count).IsEqualTo(1);
        await Assert.That(seen[0]).IsEqualTo((1, 0, "ac"));
    }

    /// <summary>Verifies undo and redo raise the event after the selection is restored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndoAndRedoRaiseTextChangedAfterTheSelectionIsRestored()
    {
        var box = new TextBox();
        Insert(box, "abc");
        var seen = new List<(int Start, int Length, string Text)>();
        box.TextChanged += (_, _) => seen.Add((box.SelectionStart, box.SelectionLength, box.Text));

        _ = box.Undo();
        _ = box.Redo();

        await Assert.That(seen.Count).IsEqualTo(AfterTyped);
        await Assert.That(seen[0]).IsEqualTo((0, 0, string.Empty));
        await Assert.That(seen[1].Text).IsEqualTo("abc");
        await Assert.That(seen[1].Start + seen[1].Length).IsEqualTo(Selected);
    }

    /// <summary>Verifies a programmatic text change raises the event once and with a valid caret.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProgrammaticTextRaisesTextChangedOnceWithAValidCaret()
    {
        var box = new TextBox { Text = "abcdef" };
        box.Select(Selected * AfterTyped, 0);
        var seen = new List<(int Start, int Length, string Text)>();
        box.TextChanged += (_, _) => seen.Add((box.SelectionStart, box.SelectionLength, box.Text));

        box.Text = "ab";

        await Assert.That(seen.Count).IsEqualTo(1);
        await Assert.That(seen[0]).IsEqualTo((AfterTyped, 0, "ab"));
    }

    /// <summary>Dispatches a physical key.</summary>
    /// <param name="box">The editing control.</param>
    /// <param name="key">The key.</param>
    private static void Press(TextBox box, System.Windows.Input.Key key) =>
        box.RaiseEvent(new System.Windows.Input.KeyEventArgs(key) { RoutedEvent = UIElement.KeyDownEvent });

    /// <summary>Dispatches committed text.</summary>
    /// <param name="box">The editing control.</param>
    /// <param name="text">The inserted text.</param>
    private static void Insert(TextBox box, string text) => box.RaiseEvent(new System.Windows.Input.TextCompositionEventArgs(text) { RoutedEvent = UIElement.TextInputEvent });
}
