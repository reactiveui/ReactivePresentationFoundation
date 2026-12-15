// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Documents;
using System.Windows.Input;
using static RPF.Presentation.Tests.RichTextBoxTypingScenarios;

namespace RPF.Presentation.Tests;

/// <summary>Runs small scripts of edits on an editor, so that the tests of the cost of edits list their steps as text.</summary>
internal static class RichTextBoxEditScript
{
    /// <summary>The height of the editors.</summary>
    internal const double ViewHeight = 90;

    /// <summary>The divisor that finds the middle of a range.</summary>
    private const int Halves = 2;

    /// <summary>The separator of the commands of a script.</summary>
    private const char CommandSeparator = ';';

    /// <summary>The separator of the words of a command.</summary>
    private const char WordSeparator = ' ';

    /// <summary>The word that stands for the last paragraph.</summary>
    private const string LastWord = "last";

    /// <summary>The commands of a script by name.</summary>
    private static readonly Dictionary<string, Action<RichTextBox, string[], double>> Commands = new(StringComparer.Ordinal)
    {
        ["type"] = static (box, words, _) => TypeText(box, words),
        ["key"] = static (box, words, _) => Press(box, ParseKey(words[1])),
        ["place"] = static (box, words, _) => Place(box, ParseParagraph(box, words[1]), ParseNumber(words[2])),
        ["placeEnd"] = static (box, words, _) => PlaceEnd(box, ParseParagraph(box, words[1])),
        ["select"] = static (box, words, _) => SelectText(box, words),
        ["at"] = static (box, words, _) => PressAt(box, words),
        ["end"] = static (box, words, _) => PressAtEnd(box, words),
        ["wrap"] = TypeRepeatedly,
        ["backs"] = static (box, words, width) => Repeat(box, ParseNumber(words[1]), width, static (editor, key) => Press(editor, ParseKey(key)), nameof(Key.Back)),
        ["undo"] = static (box, _, _) => _ = box.Undo(),
        ["redo"] = static (box, _, _) => _ = box.Redo(),
    };

    /// <summary>Runs the commands of a script, which are separated by semicolons.</summary>
    /// <remarks>
    /// The commands are: <c>type TEXT</c>, <c>key KEY</c>, <c>place P C</c>, <c>placeEnd P</c>, <c>select P C P C</c>, <c>at P C KEY</c>, <c>end P KEY</c>,
    /// <c>wrap P N CHARACTER</c> which types a character N times at the end of a paragraph, <c>backs N</c> which presses Back N times, <c>undo</c> and <c>redo</c>.
    /// A paragraph is its index or the word <c>last</c>. The editor is laid out after every command and after every repetition.
    /// </remarks>
    /// <param name="box">The editor.</param>
    /// <param name="script">The script.</param>
    /// <param name="width">The width that the editor is laid out in.</param>
    internal static void Perform(RichTextBox box, string script, double width)
    {
        foreach (var command in script.Split(CommandSeparator))
        {
            RunCommand(box, command.Split(WordSeparator, StringSplitOptions.RemoveEmptyEntries), width);
            LayOut(box, width);
        }
    }

    /// <summary>Lays an editor out as the dispatcher does after an edit.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="width">The width.</param>
    internal static void LayOut(RichTextBox box, double width)
    {
        box.Measure(new(width, ViewHeight));
        box.Arrange(new(0, 0, width, ViewHeight));
    }

    /// <summary>Creates an editor of paragraphs of the same text and lays it out, with the caret at the end of the middle one.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <param name="text">The text of every paragraph.</param>
    /// <param name="width">The width that the editor is laid out in.</param>
    /// <returns>The editor.</returns>
    internal static RichTextBox CreateBox(int paragraphs, string text, double width)
    {
        var box = CreateEmptyBox(FlowLayoutTestSupport.FontSize);
        for (var index = 0; index < paragraphs; index++)
        {
            box.Document.Blocks.Add(new Paragraph(new Run(text)));
        }

        box.ClearUndo();
        Place(box, paragraphs / Halves, text.Length);
        LayOut(box, width);
        return box;
    }

    /// <summary>Creates an editor without blocks.</summary>
    /// <param name="fontSize">The font size of its document.</param>
    /// <returns>The editor.</returns>
    internal static RichTextBox CreateEmptyBox(double fontSize)
    {
        var box = new RichTextBox
        {
            IsUndoEnabled = true,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        };
        box.Document.Blocks.Clear();
        box.Document.FontSize = fontSize;
        return box;
    }

    /// <summary>Runs one command.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="words">The words of the command.</param>
    /// <param name="width">The width that the editor is laid out in.</param>
    private static void RunCommand(RichTextBox box, string[] words, double width)
    {
        if (!Commands.TryGetValue(words[0], out var command))
        {
            throw new ArgumentException($"Unknown command {words[0]}", nameof(words));
        }

        command(box, words, width);
    }

    /// <summary>Types the rest of the command.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="words">The words of the command.</param>
    private static void TypeText(RichTextBox box, string[] words) => Type(box, string.Join(WordSeparator, words.AsSpan(1)));

    /// <summary>Selects text between two places of paragraphs.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="words">The words of the command.</param>
    private static void SelectText(RichTextBox box, string[] words) =>
        Select(box, ParseParagraph(box, words[1]), ParseNumber(words[2]), ParseParagraph(box, words[3]), ParseNumber(words[4]));

    /// <summary>Puts the caret in a paragraph and presses a key.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="words">The words of the command.</param>
    private static void PressAt(RichTextBox box, string[] words)
    {
        Place(box, ParseParagraph(box, words[1]), ParseNumber(words[2]));
        Press(box, ParseKey(words[3]));
    }

    /// <summary>Puts the caret at the end of a paragraph and presses a key.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="words">The words of the command.</param>
    private static void PressAtEnd(RichTextBox box, string[] words)
    {
        PlaceEnd(box, ParseParagraph(box, words[1]));
        Press(box, ParseKey(words[2]));
    }

    /// <summary>Types a character several times at the end of a paragraph.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="words">The words of the command.</param>
    /// <param name="width">The width that the editor is laid out in.</param>
    private static void TypeRepeatedly(RichTextBox box, string[] words, double width)
    {
        PlaceEnd(box, ParseParagraph(box, words[1]));
        Repeat(box, ParseNumber(words[2]), width, Type, words[3]);
    }

    /// <summary>Runs an action several times, laying the editor out after each time.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="count">The number of times.</param>
    /// <param name="width">The width that the editor is laid out in.</param>
    /// <param name="action">The action.</param>
    /// <param name="state">The text that the action gets.</param>
    private static void Repeat(RichTextBox box, int count, double width, Action<RichTextBox, string> action, string state)
    {
        for (var index = 0; index < count; index++)
        {
            action(box, state);
            LayOut(box, width);
        }
    }

    /// <summary>Puts the caret at the end of a paragraph.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="paragraph">The index of the paragraph.</param>
    private static void PlaceEnd(RichTextBox box, int paragraph)
    {
        var position = Paragraphs(box)[paragraph].ContentEnd.GetInsertionPosition(LogicalDirection.Backward);
        box.Selection.Select(position, position);
    }

    /// <summary>Reads the index of a paragraph.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="word">The index, or the word for the last paragraph.</param>
    /// <returns>The index, which is at most that of the last paragraph.</returns>
    private static int ParseParagraph(RichTextBox box, string word) =>
        word == LastWord ? Paragraphs(box).Count - 1 : Math.Min(ParseNumber(word), Paragraphs(box).Count - 1);

    /// <summary>Reads a number.</summary>
    /// <param name="word">The digits.</param>
    /// <returns>The number.</returns>
    private static int ParseNumber(string word) => int.Parse(word, CultureInfo.InvariantCulture);

    /// <summary>Reads a key.</summary>
    /// <param name="word">The name of the key.</param>
    /// <returns>The key.</returns>
    private static Key ParseKey(string word) => Enum.Parse<Key>(word);
}
