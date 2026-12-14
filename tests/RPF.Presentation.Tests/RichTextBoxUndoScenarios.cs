// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using static RPF.Presentation.Tests.RichTextBoxTypingScenarios;

namespace RPF.Presentation.Tests;

/// <summary>Builds the documents and the series of edits whose undo and redo the tests of the editor history walk through, and describes every state of the walk.</summary>
internal static class RichTextBoxUndoScenarios
{
    /// <summary>The number of paragraphs of the long document.</summary>
    internal const int LongParagraphs = 25;

    /// <summary>The number of characters that the paragraphs of the long document hold.</summary>
    internal const int LongLine = 7;

    /// <summary>The index of the paragraph in the middle of the long document, which the tests type in.</summary>
    internal const int TypedParagraph = 15;

    /// <summary>The name of the plain sample document.</summary>
    internal const string Plain = "plain";

    /// <summary>The name of the formatted sample document.</summary>
    internal const string Formatted = "formatted";

    /// <summary>The name of the sample document with a list.</summary>
    internal const string WithList = "list";

    /// <summary>The name of the sample document with a table.</summary>
    internal const string WithTable = "table";

    /// <summary>The name of the long document of numbered paragraphs.</summary>
    internal const string Long = "long";

    /// <summary>The name of the document that formatting is applied to between the keystrokes.</summary>
    internal const string Formatting = "formatting";

    /// <summary>The name of the document with an embedded element.</summary>
    internal const string Embedded = "embedded";

    /// <summary>The index of the second paragraph.</summary>
    private const int SecondParagraph = 2;

    /// <summary>A column inside a word.</summary>
    private const int SecondColumn = 2;

    /// <summary>A column further inside a word.</summary>
    private const int ThirdColumn = 3;

    /// <summary>The column after the first four characters of a paragraph.</summary>
    private const int FourthColumn = 4;

    /// <summary>The column after the two characters and the embedded element.</summary>
    private const int AfterEmbedded = 3;

    /// <summary>Gets the names of the documents whose series of edits are walked, except the one with the embedded element.</summary>
    internal static string[] Names { get; } = [Plain, Formatted, WithList, WithTable, Long, Formatting];

    /// <summary>Creates the editor of a walk.</summary>
    /// <param name="name">The name of the document.</param>
    /// <param name="child">Receives the embedded element of the embedded document, or null.</param>
    /// <returns>The editor, with undo enabled and no history.</returns>
    internal static RichTextBox CreateBox(string name, out Button? child)
    {
        child = null;
        if (name == Long)
        {
            return CreateLong();
        }

        if (name == Formatting)
        {
            return Create(Formatted);
        }

        if (name != Embedded)
        {
            return Create(name);
        }

        child = new();
        return CreateEmbedded(child);
    }

    /// <summary>Gets the series of edits of a document.</summary>
    /// <param name="name">The name of the document.</param>
    /// <returns>The steps.</returns>
    internal static Step[] StepsFor(string name) => name switch
    {
        Long => LongSteps(),
        Formatting => FormattingSteps(),
        Embedded => EmbeddedSteps(),
        _ => MixedSteps(),
    };

    /// <summary>Makes the steps, undoes them one by one and redoes them, and describes every state on the way.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="steps">The steps.</param>
    /// <returns>The states before and after every step, and the states after undoing and after redoing every step.</returns>
    internal static Journey Walk(RichTextBox box, Step[] steps)
    {
        var journey = new Journey(new State[steps.Length], new State[steps.Length], new State[steps.Length], new State[steps.Length]);
        for (var index = 0; index < steps.Length; index++)
        {
            steps[index].Prepare(box);
            journey.Before[index] = Describe(box);
            steps[index].Act(box);
            journey.After[index] = Describe(box);
        }

        for (var index = steps.Length - 1; index >= 0; index--)
        {
            _ = box.Undo();
            journey.Undone[index] = Describe(box);
        }

        for (var index = 0; index < steps.Length; index++)
        {
            _ = box.Redo();
            journey.Redone[index] = Describe(box);
        }

        return journey;
    }

    /// <summary>Describes the document of an editor: the blocks and the runs with their formatting, and the selection.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The description.</returns>
    internal static State Describe(RichTextBox box) =>
        new($"{box.Document.Blocks.Count}:{Structure(box)}", $"{Offset(box, box.Selection.Start)}-{Offset(box, box.Selection.End)}");

    /// <summary>Creates an editor of paragraphs with numbered text, with undo enabled and no history.</summary>
    /// <returns>The editor.</returns>
    internal static RichTextBox CreateLong()
    {
        var box = new RichTextBox { IsUndoEnabled = true };
        box.Document.Blocks.Clear();
        for (var index = 0; index < LongParagraphs; index++)
        {
            box.Document.Blocks.Add(new Paragraph(new Run($"Line {index:D2}")));
        }

        box.ClearUndo();
        return box;
    }

    /// <summary>Gets the index of the last paragraph of a document of plain paragraphs.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The index.</returns>
    private static int Last(RichTextBox box) => Paragraphs(box).Count - 1;

    /// <summary>Creates an editor of a paragraph that holds an embedded element between two runs, and a paragraph after it.</summary>
    /// <param name="child">The embedded element.</param>
    /// <returns>The editor.</returns>
    private static RichTextBox CreateEmbedded(Button child)
    {
        var box = new RichTextBox { IsUndoEnabled = true };
        box.Document.Blocks.Clear();
        var paragraph = new Paragraph();
        paragraph.Inlines.Add(new Run("ab"));
        paragraph.Inlines.Add(new InlineUIContainer(child));
        paragraph.Inlines.Add(new Run("cd"));
        box.Document.Blocks.Add(paragraph);
        box.Document.Blocks.Add(new Paragraph(new Run("Bravo")));
        box.ClearUndo();
        return box;
    }

    /// <summary>Lists the edits of the sample documents: typing inside and between paragraphs, Backspace, Delete, paragraph breaks and joins.</summary>
    /// <returns>The steps.</returns>
    private static Step[] MixedSteps() =>
    [
        new(static b => Place(b, 1, SecondColumn), static b => Type(b, "x")),
        new(static b => Place(b, 1, ThirdColumn), static b => Type(b, "y")),
        new(static b => Place(b, SecondParagraph, 1), static b => Type(b, "z")),
        new(static b => Place(b, 1, 1), static b => Press(b, Key.Back)),
        new(static b => Place(b, 1, SecondColumn), static b => Press(b, Key.Return)),
        new(static b => Place(b, SecondParagraph, 0), static b => Type(b, "w")),
        new(static b => Place(b, SecondParagraph, 0), static b => Press(b, Key.Back)),
        new(static b => Place(b, 1, 0), static b => Press(b, Key.Delete)),
    ];

    /// <summary>Lists the edits at the first and at the last paragraph of the long document, joins of the first and of the last two paragraphs, and edits in the middle.</summary>
    /// <returns>The steps.</returns>
    private static Step[] LongSteps() =>
    [
        new(static b => Place(b, 0, SecondColumn), static b => Type(b, "a")),
        new(static b => Place(b, 0, LongLine + 1), static b => Press(b, Key.Return)),
        new(static b => Place(b, Last(b), LongLine), static b => Type(b, "z")),
        new(static b => Place(b, Last(b), LongLine + 1), static b => Press(b, Key.Return)),
        new(static b => Place(b, 1, 0), static b => Press(b, Key.Back)),
        new(static b => Place(b, Last(b) - 1, 0), static b => Press(b, Key.Delete)),
        new(static b => Place(b, TypedParagraph, ThirdColumn), static b => Type(b, "m")),
        new(static b => Place(b, TypedParagraph, 0), static b => Press(b, Key.Back)),
        new(static b => Place(b, TypedParagraph, 1), static b => Press(b, Key.Return)),
    ];

    /// <summary>Lists edits of the formatted document with formatting applied between the keystrokes.</summary>
    /// <returns>The steps.</returns>
    private static Step[] FormattingSteps() =>
    [
        new(static b => Place(b, 1, SecondColumn), static b => Type(b, "x")),
        new(static b => Select(b, 0, 1, 0, FourthColumn), static b => b.Selection.ApplyPropertyValue(TextElement.FontWeightProperty, FontWeights.Bold)),
        new(static b => Place(b, 0, SecondColumn), static b => Type(b, "y")),
        new(static b => Select(b, SecondParagraph, 0, SecondParagraph, SecondColumn), static b => b.Selection.ApplyPropertyValue(TextElement.FontStyleProperty, FontStyles.Italic)),
        new(static b => Place(b, SecondParagraph, 1), static b => Type(b, "z")),
        new(static b => Place(b, 1, 1), static b => Press(b, Key.Back)),
    ];

    /// <summary>Lists edits next to an embedded element and in the paragraph after it.</summary>
    /// <returns>The steps.</returns>
    private static Step[] EmbeddedSteps() =>
    [
        new(static b => Place(b, 0, 0), static b => Type(b, "x")),
        new(static b => Place(b, 0, AfterEmbedded), static b => Type(b, "y")),
        new(static b => Place(b, 1, 1), static b => Type(b, "z")),
    ];

    /// <summary>Places the selection and then edits.</summary>
    /// <param name="Prepare">Places the selection.</param>
    /// <param name="Act">Makes the edit.</param>
    internal readonly record struct Step(Action<RichTextBox> Prepare, Action<RichTextBox> Act);

    /// <summary>Describes a state of an editor.</summary>
    /// <param name="Document">The blocks and runs.</param>
    /// <param name="Selection">The selection as offsets of its start and end.</param>
    internal readonly record struct State(string Document, string Selection);

    /// <summary>Holds the states of a walk through the edits of a document and back.</summary>
    /// <param name="Before">The states in front of every step, after the selection was placed.</param>
    /// <param name="After">The states after every step.</param>
    /// <param name="Undone">The states after undoing every step.</param>
    /// <param name="Redone">The states after redoing every step.</param>
    internal readonly record struct Journey(State[] Before, State[] After, State[] Undone, State[] Redone);
}
