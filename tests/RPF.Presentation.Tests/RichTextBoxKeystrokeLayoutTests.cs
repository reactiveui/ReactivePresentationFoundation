// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.RichTextBoxKeystrokeScenarios;
using static RPF.Presentation.Tests.RichTextBoxTypingScenarios;

namespace RPF.Presentation.Tests;

/// <summary>
/// Pins what an editor shows after every keystroke of series of edits in documents with wrapped lines, lists, tables, figures, floaters, block containers and
/// mixed formatting: the text, the selection, the caret, the scroll position, the extent, the rectangle of every character, what is drawn and what a grid of points hits.
/// The recorded descriptions come from the layout that is built from nothing after every edit, so a layout that is kept between edits has to show the same.
/// </summary>
[NotInParallel]
public sealed class RichTextBoxKeystrokeLayoutTests
{
    /// <summary>The name of the environment variable that makes the tests write the recorded descriptions to a file instead of comparing them.</summary>
    private const string RecordVariable = "RPF_RECORD_KEYSTROKES";

    /// <summary>What the editor showed for every step, as it was recorded.</summary>
    private static readonly Dictionary<string, string> Expected = ReadExpected();

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Gets the names of the scenarios.</summary>
    /// <returns>The names.</returns>
    public static IEnumerable<string> ScenarioNames() => Names();

    /// <summary>Installs deterministic character measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Every step of a scenario shows what was recorded for it.</summary>
    /// <param name="name">The name of the document.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(ScenarioNames))]
    public async Task EveryStepShowsTheRecordedLayoutCaretAndScrollPosition(string name)
    {
        var lines = RunSteps(name);
        if (Environment.GetEnvironmentVariable(RecordVariable) is { Length: > 0 } path)
        {
            await File.AppendAllLinesAsync(path, lines);
            return;
        }

        foreach (var line in lines)
        {
            var separator = line.IndexOf('\t', StringComparison.Ordinal);
            var key = line[..separator];
            await Assert.That(Expected.ContainsKey(key)).IsTrue();
            await Assert.That(line[(separator + 1)..]).IsEqualTo(Expected[key]);
        }
    }

    /// <summary>Every recorded step has a scenario that runs it, so that no recorded line goes unchecked.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryRecordedStepIsRun()
    {
        var run = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in Names())
        {
            foreach (var line in RunSteps(name))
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

    /// <summary>After every step the layout of the editor equals the layout that is built again from nothing for the same document.</summary>
    /// <param name="name">The name of the document.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(ScenarioNames))]
    public async Task EveryStepShowsTheSameLayoutAsALayoutBuiltFromNothing(string name)
    {
        var differences = new List<string>();
        _ = RunSteps(
            name,
            (box, line) =>
            {
                var before = DescribeGeometry(box, PlainText(box).Length);
                var offsetBefore = (box.VerticalOffset, box.HorizontalOffset);
                box.InvalidateMeasure();
                LayOut(box);
                var fresh = DescribeGeometry(box, PlainText(box).Length);
                if (before != fresh || offsetBefore != (box.VerticalOffset, box.HorizontalOffset))
                {
                    differences.Add($"{line[..line.IndexOf('\t', StringComparison.Ordinal)]}: kept {before} {offsetBefore}, fresh {fresh} {(box.VerticalOffset, box.HorizontalOffset)}");
                }
            });

        await Assert.That(differences.Count).IsEqualTo(0);
    }

    /// <summary>Reads what the editor showed for every step.</summary>
    /// <returns>The descriptions by the names of the steps.</returns>
    private static Dictionary<string, string> ReadExpected()
    {
        var expected = new Dictionary<string, string>(StringComparer.Ordinal);
        using var stream = typeof(RichTextBoxKeystrokeLayoutTests).Assembly.GetManifestResourceStream("KeystrokeLayout.expected.txt");
        if (stream is null)
        {
            return expected;
        }

        using var reader = new StreamReader(stream);
        while (reader.ReadLine() is { } line)
        {
            var separator = line.IndexOf('\t', StringComparison.Ordinal);
            expected.Add(line[..separator], line[(separator + 1)..]);
        }

        return expected;
    }
}
