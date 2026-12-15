// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using static RPF.Presentation.Tests.RichTextBoxStructuralKeyScenarios;

namespace RPF.Presentation.Tests;

/// <summary>
/// Pins what the keys that look up the paragraph of the caret do in documents with lists, tables, sections, figures, floaters, block containers, indented and
/// right to left paragraphs: Backspace, Delete, Tab, Enter, typing over a selection and the list and indentation commands, at every caret position, with and without a selection.
/// The recorded descriptions come from the whole document lookup that the keys used before the lookup was made local to the caret.
/// </summary>
[NotInParallel]
public sealed class RichTextBoxStructuralKeyTests
{
    /// <summary>The name of the environment variable that makes the tests write the recorded descriptions to a file instead of comparing them.</summary>
    private const string RecordVariable = "RPF_RECORD_STRUCTURAL";

    /// <summary>The number of differing cases that a failure lists.</summary>
    private const int ListedDifferences = 10;

    /// <summary>What every case did, as it was recorded.</summary>
    private static readonly Dictionary<string, string> Expected = ReadExpected();

    /// <summary>Gets the names of the sample documents.</summary>
    /// <returns>The names.</returns>
    public static IEnumerable<string> DocumentNames() => Documents;

    /// <summary>Every key and command at every caret position, and every key at every selection, does what was recorded for the document.</summary>
    /// <param name="name">The name of the document.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(DocumentNames))]
    public async Task EveryKeyDoesWhatWasRecorded(string name)
    {
        var lines = RunCases(name);
        if (Environment.GetEnvironmentVariable(RecordVariable) is { Length: > 0 } path)
        {
            await File.AppendAllLinesAsync(path, lines);
            return;
        }

        var differences = new List<string>();
        foreach (var line in lines)
        {
            var separator = line.IndexOf('\t', StringComparison.Ordinal);
            var key = line[..separator];
            if (!Expected.TryGetValue(key, out var recorded) || recorded != line[(separator + 1)..])
            {
                differences.Add(key);
            }
        }

        await Assert.That(differences.Count).IsEqualTo(0).Because(string.Join(", ", differences.GetRange(0, Math.Min(differences.Count, ListedDifferences))));
    }

    /// <summary>Every recorded case has a scenario that runs it, so that no recorded line goes unchecked.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryRecordedCaseIsRun()
    {
        var run = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in Documents)
        {
            foreach (var line in RunCases(name))
            {
                _ = run.Add(line[..line.IndexOf('\t', StringComparison.Ordinal)]);
            }
        }

        await Assert.That(run.Count).IsEqualTo(Expected.Count);
        foreach (var key in Expected.Keys)
        {
            await Assert.That(run.Contains(key)).IsTrue();
        }
    }

    /// <summary>Runs every case of a document.</summary>
    /// <param name="name">The name of the document.</param>
    /// <returns>One line for every case: its name, a tab and the hash of what the document held afterwards.</returns>
    private static List<string> RunCases(string name)
    {
        var lines = new List<string>();
        var count = PositionCount(name);
        for (var position = 0; position < count; position++)
        {
            foreach (var action in CollapsedActions)
            {
                lines.Add($"{name}|{position}-{position}|{action}\t{Run(name, position, position, action)}");
            }

            var ends = new HashSet<int>();
            foreach (var length in SelectionLengths)
            {
                var end = Math.Min(position + length, count - 1);
                if (end == position || !ends.Add(end))
                {
                    continue;
                }

                foreach (var action in SelectionActions)
                {
                    lines.Add($"{name}|{position}-{end}|{action}\t{Run(name, position, end, action)}");
                }
            }
        }

        return lines;
    }

    /// <summary>Reads what every case did.</summary>
    /// <returns>The hashes by the names of the cases.</returns>
    private static Dictionary<string, string> ReadExpected()
    {
        var expected = new Dictionary<string, string>(StringComparer.Ordinal);
        using var stream = typeof(RichTextBoxStructuralKeyTests).Assembly.GetManifestResourceStream("StructuralKeys.expected.txt");
        if (stream is null)
        {
            return expected;
        }

        using var reader = new StreamReader(stream);
        while (reader.ReadLine() is { } line)
        {
            var separator = line.IndexOf('\t', StringComparison.Ordinal);
            expected[line[..separator]] = line[(separator + 1)..];
        }

        return expected;
    }
}
