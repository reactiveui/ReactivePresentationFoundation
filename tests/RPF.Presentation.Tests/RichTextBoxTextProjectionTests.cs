// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;
using static RPF.Presentation.Tests.RichTextBoxKeystrokeScenarios;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies that reading the text length, a unit of the text and the text element boundary of an offset from the symbols of the document gives what the text of the document gives,
/// in every document and after every step of the keystroke scenarios.
/// </summary>
[NotInParallel]
public sealed class RichTextBoxTextProjectionTests
{
    /// <summary>The flags that find a member whatever its visibility.</summary>
    private const BindingFlags AnyMember = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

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
        TextServices.Measurer = new FlowLayoutTestSupport.CharacterMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The length of the text and every offset that the symbols resolve are the ones that the text gives, after every step of a scenario.</summary>
    /// <param name="name">The name of the document.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(ScenarioNames))]
    public async Task TheSymbolsGiveTheLengthAndTheBoundariesThatTheTextGives(string name)
    {
        var mismatches = new List<string>();
        _ = RunSteps(name, (box, line) => Compare(box, line, mismatches));

        await Assert.That(mismatches).IsEmpty();
    }

    /// <summary>Compares what the symbols and the text give for every offset of an editor.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="line">The description of the step.</param>
    /// <param name="mismatches">Receives the differences.</param>
    private static void Compare(RichTextBox box, string line, List<string> mismatches)
    {
        var text = (string)typeof(RichTextBox).GetProperty("Text", AnyMember)!.GetValue(box)!;
        var length = (int)typeof(RichTextBox).GetProperty("TextLength", AnyMember)!.GetValue(box)!;
        var snapshot = typeof(FlowDocument).GetMethod("GetSymbolSnapshot", AnyMember)!.Invoke(box.Document, null)!;
        var project = snapshot.GetType().GetMethod("TryGetProjectedCharacter", AnyMember)!;
        var boundary = typeof(RichTextBox).Assembly.GetType("System.Windows.Controls.TextElementBoundary")!;
        var tryFind = boundary.GetMethod("TryFind", AnyMember)!;
        var find = boundary.GetMethod("Find", AnyMember)!;
        var step = line[..line.IndexOf('\t', StringComparison.Ordinal)];
        if (length != text.Length)
        {
            mismatches.Add($"{step}: length {length} versus {text.Length}");
        }

        for (var offset = 0; offset <= text.Length; offset++)
        {
            var arguments = new object?[] { snapshot, offset, 0 };
            if (!(bool)tryFind.Invoke(null, arguments)!)
            {
                continue;
            }

            var backward = (int)find.Invoke(null, [text, offset, false])!;
            var forward = (int)find.Invoke(null, [text, offset, true])!;
            if ((int)arguments[2]! != backward || backward != forward)
            {
                mismatches.Add($"{step}: offset {offset} resolved to {arguments[2]}, text gives {backward} and {forward}");
            }
        }

        for (var offset = 0; offset < text.Length; offset++)
        {
            var arguments = new object?[] { offset, default(char) };
            if (!(bool)project.Invoke(snapshot, arguments)! || (char)arguments[1]! != text[offset])
            {
                mismatches.Add($"{step}: unit {offset} is {(int)(char)arguments[1]!} versus {(int)text[offset]}");
            }
        }
    }
}
