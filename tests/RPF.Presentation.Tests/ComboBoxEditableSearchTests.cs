// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks the completion of the text typed into an editable combo box, as <c>ComboBox.TextUpdated</c> does in WPF.</summary>
[NotInParallel]
public sealed class ComboBoxEditableSearchTests
{
    /// <summary>The text of the first item.</summary>
    private const string Apple = "Apple";

    /// <summary>The text of the second item.</summary>
    private const string Apricot = "Apricot";

    /// <summary>The number of letters typed in the scenarios that type two.</summary>
    private const int TwoTyped = 2;

    /// <summary>The width of the space the combo boxes are measured in.</summary>
    private const double Space = 300;

    /// <summary>Typing completes the text with the first matching item, selects the completion and selects the item.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TypingCompletesTheTextWithTheMatchingItem()
    {
        var (combo, editor) = CreateCombo();

        Type(editor, "a");
        var afterFirst = (editor.Text, editor.SelectionStart, editor.SelectionLength, combo.SelectedIndex, combo.Text);
        Type(editor, "p");
        var afterSecond = (editor.Text, editor.SelectionStart, editor.SelectionLength, combo.SelectedIndex, combo.Text);
        Type(editor, "r");

        await Assert.That(afterFirst).IsEqualTo((Apple, 1, Apple.Length - 1, 0, Apple));
        await Assert.That(afterSecond).IsEqualTo((Apple, TwoTyped, Apple.Length - TwoTyped, 0, Apple));
        await Assert.That((editor.Text, combo.SelectedIndex, combo.Text)).IsEqualTo((Apricot, 1, Apricot));
    }

    /// <summary>With ShouldPreserveUserEnteredPrefix the completion keeps the letters the user typed instead of the case of the item.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PreservingThePrefixKeepsTheTypedLetters()
    {
        var (combo, editor) = CreateCombo();
        combo.ShouldPreserveUserEnteredPrefix = true;

        Type(editor, "a");
        Type(editor, "p");

        await Assert.That((editor.Text, editor.SelectionStart, editor.SelectionLength)).IsEqualTo(("apple", TwoTyped, Apple.Length - TwoTyped));
        await Assert.That((combo.Text, combo.SelectedIndex)).IsEqualTo(("apple", 0));
    }

    /// <summary>Text that matches no item clears the selection and stays as typed.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TextWithoutAMatchClearsTheSelection()
    {
        var (combo, editor) = CreateCombo();
        Type(editor, "a");

        Type(editor, "z");

        await Assert.That((editor.Text, combo.SelectedIndex, combo.Text)).IsEqualTo(("Az", -1, "Az"));
    }

    /// <summary>Without text search the typed text is not completed.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NoCompletionWithoutTextSearch()
    {
        var (combo, editor) = CreateCombo();
        combo.IsTextSearchEnabled = false;

        Type(editor, "a");

        await Assert.That((editor.Text, combo.SelectedIndex, combo.Text)).IsEqualTo(("a", -1, "a"));
    }

    /// <summary>Deleting text from the end does not complete it again.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DeletingDoesNotComplete()
    {
        var (_, editor) = CreateCombo();
        Type(editor, "a");
        Type(editor, "p");
        editor.Select(TwoTyped, Apple.Length - TwoTyped);

        editor.SelectedText = string.Empty;

        await Assert.That(editor.Text).IsEqualTo("Ap");
    }

    /// <summary>Creates a themed editable combo box with three items, laid out.</summary>
    /// <returns>The combo box and its text box.</returns>
    private static (ComboBox Combo, TextBox Editor) CreateCombo()
    {
        TextServices.Measurer ??= new BrowserTestTextMeasurer();
        var combo = new ComboBox { IsEditable = true };
        _ = combo.Items.Add(Apple);
        _ = combo.Items.Add(Apricot);
        _ = combo.Items.Add("Banana");
        _ = new StackPanel().Children.Add(combo);
        combo.Measure(new(Space, Space));
        return (combo, Aero2ButtonThemeTests.Part<TextBox>(combo, "PART_EditableTextBox"));
    }

    /// <summary>Types text into a text box at its selection.</summary>
    /// <param name="editor">The text box.</param>
    /// <param name="text">The text.</param>
    private static void Type(TextBox editor, string text) =>
        editor.RaiseEvent(new TextCompositionEventArgs(text) { RoutedEvent = UIElement.TextInputEvent });
}
#endif
