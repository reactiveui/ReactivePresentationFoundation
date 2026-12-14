// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Lists the edits of the sample documents whose published text changes are pinned.</summary>
internal static partial class RichTextBoxTypingScenarios
{
    /// <summary>The column the selections that the scenarios replace start at, which is also the column in front of the first character that can be deleted.</summary>
    private const int SelectionStart = 1;

    /// <summary>The column the selections that the scenarios replace end at.</summary>
    private const int SelectionEnd = 3;

    /// <summary>The sample places: a document, the paragraph that is edited and the columns that the edits start at.</summary>
    private static readonly Spot[] Places =
    [
        new("plain", 1, 5, 2, 2),
        new("formatted", 0, 16, 3, 7),
        new("formatted", 1, 6, 3, 2),
        new("list", 1, 3, 1, 1),
        new("table", 2, 4, 2, 2),
    ];

    /// <summary>The edits that are described by what the editor published.</summary>
    private static readonly Definition[] Edits =
    [
        new("type-end", Anchor.End, static box => Type(box, "x")),
        new("type-inside", Anchor.Inside, static box => Type(box, "x")),
        new("type-start", Anchor.Start, static box => Type(box, "x")),
        new("type-boundary", Anchor.Boundary, static box => Type(box, "x")),
        new("type-three", Anchor.Inside, TypeThree),
        new("type-text", Anchor.Inside, static box => Type(box, "abc")),
        new("type-bold", Anchor.Inside, TypeBold),
        new("backspace-inside", Anchor.Inside, static box => Press(box, Key.Back)),
        new("backspace-boundary", Anchor.Boundary, static box => Press(box, Key.Back)),
        new("backspace-first", Anchor.First, static box => Press(box, Key.Back)),
        new("backspace-join", Anchor.Start, static box => Press(box, Key.Back)),
        new("backspace-three", Anchor.End, BackspaceThree),
        new("delete-inside", Anchor.Inside, static box => Press(box, Key.Delete)),
        new("delete-boundary", Anchor.Boundary, static box => Press(box, Key.Delete)),
        new("delete-join", Anchor.End, static box => Press(box, Key.Delete)),
        new("delete-start", Anchor.Start, static box => Press(box, Key.Delete)),
        new("enter-inside", Anchor.Inside, static box => Press(box, Key.Return)),
        new("enter-end", Anchor.End, static box => Press(box, Key.Return)),
        new("enter-start", Anchor.Start, static box => Press(box, Key.Return)),
        new("replace-selection", Anchor.Within, static box => Type(box, "X")),
        new("delete-selection", Anchor.Within, static box => Press(box, Key.Delete)),
        new("replace-across", Anchor.Across, static box => Type(box, "X")),
        new("delete-across", Anchor.Across, static box => Press(box, Key.Delete)),
        new("paste-text", Anchor.Inside, static box => PasteText(box, "pasted")),
        new("paste-lines", Anchor.Inside, static box => PasteText(box, "one\r\ntwo")),
        new("paste-over-selection", Anchor.Within, static box => PasteText(box, "pasted")),
    ];

    /// <summary>The edits that are undone and redone, and described by what the editor published for each step.</summary>
    private static readonly Definition[] UndoneEdits =
    [
        new("undo-redo-type", Anchor.Inside, static box => Type(box, "x")),
        new("undo-redo-typing-run", Anchor.Inside, TypeTwo),
        new("undo-redo-backspace", Anchor.Inside, static box => Press(box, Key.Back)),
        new("undo-redo-join", Anchor.Start, static box => Press(box, Key.Back)),
        new("undo-redo-delete-join", Anchor.End, static box => Press(box, Key.Delete)),
        new("undo-redo-enter", Anchor.Inside, static box => Press(box, Key.Return)),
        new("undo-redo-paste", Anchor.Inside, static box => PasteText(box, "one\r\ntwo")),
        new("undo-redo-replace", Anchor.Within, static box => Type(box, "X")),
    ];

    /// <summary>The names of the edits whose runs and paragraphs are described afterwards.</summary>
    private static readonly string[] StructureNames =
    [
        "type-inside", "type-three", "type-end", "backspace-inside", "backspace-join", "delete-join", "enter-inside",
    ];

    /// <summary>Where the caret or the selection is put before an edit.</summary>
    private enum Anchor
    {
        /// <summary>At the start of the paragraph.</summary>
        Start,

        /// <summary>Inside the first run or a run in the middle of the paragraph.</summary>
        Inside,

        /// <summary>On the boundary of two runs, or inside the only run.</summary>
        Boundary,

        /// <summary>At the end of the paragraph.</summary>
        End,

        /// <summary>After the first character of the paragraph.</summary>
        First,

        /// <summary>Selecting characters of the paragraph.</summary>
        Within,

        /// <summary>Selecting from the paragraph into the next one.</summary>
        Across,
    }

    /// <summary>Gets every scenario: its name and the action that describes what the editor published.</summary>
    /// <returns>The names and the actions.</returns>
    internal static IEnumerable<(string Name, Func<string> Run)> All()
    {
        foreach (var place in Places)
        {
            foreach (var edit in Edits)
            {
                var captured = edit;
                var spot = place;
                yield return ($"{place.Document}{place.Paragraph}-{edit.Name}", () => Describe(spot, captured));
            }

            foreach (var edit in UndoneEdits)
            {
                var captured = edit;
                var spot = place;
                yield return ($"{place.Document}{place.Paragraph}-{edit.Name}", () => DescribeUndone(spot, captured));
            }
        }
    }

    /// <summary>Gets the scenarios that describe the runs and the paragraphs that remain after an edit.</summary>
    /// <returns>The names and the actions.</returns>
    internal static IEnumerable<(string Name, Func<string> Run)> AllStructures()
    {
        foreach (var place in Places)
        {
            foreach (var edit in Edits)
            {
                if (Array.IndexOf(StructureNames, edit.Name) < 0)
                {
                    continue;
                }

                var captured = edit;
                var spot = place;
                yield return ($"{place.Document}{place.Paragraph}-{edit.Name}", () => DescribeStructure(spot, captured));
            }
        }
    }

    /// <summary>Runs one scenario of the list.</summary>
    /// <param name="name">The name of the scenario.</param>
    /// <returns>The description of what the editor published.</returns>
    internal static string Run(string name)
    {
        foreach (var scenario in All())
        {
            if (string.Equals(scenario.Name, name, StringComparison.Ordinal))
            {
                return scenario.Run();
            }
        }

        throw new ArgumentOutOfRangeException(nameof(name));
    }

    /// <summary>Gets what the editor published for the scenarios, as it was recorded.</summary>
    /// <returns>The descriptions by the names of the scenarios.</returns>
    internal static Dictionary<string, string> ReadExpected()
    {
        var expected = new Dictionary<string, string>(StringComparer.Ordinal);
        using var stream = typeof(RichTextBoxTypingScenarios).Assembly.GetManifestResourceStream("TypingScenarios.expected.txt")!;
        using var reader = new StreamReader(stream);
        while (reader.ReadLine() is { } line)
        {
            var separator = line.IndexOf('\t', StringComparison.Ordinal);
            expected.Add(line[..separator], line[(separator + 1)..]);
        }

        return expected;
    }

    /// <summary>Puts the caret or the selection where an edit starts.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="spot">The paragraph that is edited.</param>
    /// <param name="anchor">The anchor.</param>
    private static void Prepare(RichTextBox box, Spot spot, Anchor anchor)
    {
        if (anchor == Anchor.Within)
        {
            Select(box, spot.Paragraph, SelectionStart, spot.Paragraph, SelectionEnd);
        }
        else if (anchor == Anchor.Across)
        {
            Select(box, spot.Paragraph, SelectionStart, spot.Paragraph + 1, SelectionEnd);
        }
        else
        {
            Place(box, spot.Paragraph, anchor switch
            {
                Anchor.Inside => spot.Inside,
                Anchor.Boundary => spot.Boundary,
                Anchor.End => spot.Length,
                Anchor.First => SelectionStart,
                _ => 0,
            });
        }
    }

    /// <summary>Performs an edit on a fresh editor and describes what it published.</summary>
    /// <param name="spot">The paragraph that is edited.</param>
    /// <param name="edit">The edit.</param>
    /// <returns>The description.</returns>
    private static string Describe(Spot spot, Definition edit)
    {
        var box = Create(spot.Document);
        Prepare(box, spot, edit.Anchor);
        return Observe(box, () => edit.Run(box));
    }

    /// <summary>Performs an edit, undoes it and redoes it, and describes what each step published.</summary>
    /// <param name="spot">The paragraph that is edited.</param>
    /// <param name="edit">The edit.</param>
    /// <returns>The description of the edit, the undo and the redo.</returns>
    private static string DescribeUndone(Spot spot, Definition edit)
    {
        var box = Create(spot.Document);
        Prepare(box, spot, edit.Anchor);
        var edited = Observe(box, () => edit.Run(box));
        var undone = Observe(box, () => _ = box.Undo());
        var redone = Observe(box, () => _ = box.Redo());
        return $"{edited} | undo {undone} | redo {redone}";
    }

    /// <summary>Performs an edit on a fresh editor and describes the runs and the paragraphs afterwards.</summary>
    /// <param name="spot">The paragraph that is edited.</param>
    /// <param name="edit">The edit.</param>
    /// <returns>The structure.</returns>
    private static string DescribeStructure(Spot spot, Definition edit)
    {
        var box = Create(spot.Document);
        Prepare(box, spot, edit.Anchor);
        edit.Run(box);
        return Structure(box);
    }

    /// <summary>Types three characters.</summary>
    /// <param name="box">The editor.</param>
    private static void TypeThree(RichTextBox box)
    {
        Type(box, "x");
        Type(box, "y");
        Type(box, "z");
    }

    /// <summary>Types two characters.</summary>
    /// <param name="box">The editor.</param>
    private static void TypeTwo(RichTextBox box)
    {
        Type(box, "x");
        Type(box, "y");
    }

    /// <summary>Switches bold on for the caret and types a character.</summary>
    /// <param name="box">The editor.</param>
    private static void TypeBold(RichTextBox box)
    {
        EditingCommands.ToggleBold.Execute(null, box);
        Type(box, "x");
    }

    /// <summary>Presses Backspace three times.</summary>
    /// <param name="box">The editor.</param>
    private static void BackspaceThree(RichTextBox box)
    {
        Press(box, Key.Back);
        Press(box, Key.Back);
        Press(box, Key.Back);
    }

    /// <summary>Pastes plain text through the editor clipboard.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The text.</param>
    private static void PasteText(RichTextBox box, string text)
    {
        Clipboard.Backend = new MemoryClipboard();
        Clipboard.SetText(text);
        box.Paste();
    }

    /// <summary>Names a paragraph that is edited.</summary>
    /// <param name="Document">The name of the sample document.</param>
    /// <param name="Paragraph">The index of the paragraph.</param>
    /// <param name="Length">The number of characters of the paragraph.</param>
    /// <param name="Inside">A column inside the paragraph.</param>
    /// <param name="Boundary">A column on the boundary of two runs.</param>
    internal readonly record struct Spot(string Document, int Paragraph, int Length, int Inside, int Boundary);

    /// <summary>Names an edit and where it starts.</summary>
    /// <param name="Name">The name of the edit.</param>
    /// <param name="Anchor">Where the caret or the selection is put.</param>
    /// <param name="Run">The edit.</param>
    private readonly record struct Definition(string Name, Anchor Anchor, Action<RichTextBox> Run);

    /// <summary>Keeps the clipboard data in memory.</summary>
    private sealed class MemoryClipboard : IClipboardBackend
    {
        /// <summary>Stores the published representations.</summary>
        private IDataObject _data = new DataObject();

        /// <inheritdoc/>
        public IDataObject GetDataObject() => new DataObject(_data);

        /// <inheritdoc/>
        public void SetDataObject(IDataObject data, bool copy) => _data = new DataObject(data);

        /// <inheritdoc/>
        public void Clear() => _data = new DataObject();
    }
}
