// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Pins what an editor publishes for typing, Backspace, Delete, paragraph breaks, paste, undo and redo in plain, formatted, list and table documents.</summary>
[NotInParallel]
public sealed class RichTextBoxTypingChangesTests
{
    /// <summary>What the editor published for each scenario, as it was recorded.</summary>
    private static readonly Dictionary<string, string> Expected = RichTextBoxTypingScenarios.ReadExpected();

    /// <summary>Gets the names of the scenarios.</summary>
    /// <returns>The names.</returns>
    public static IEnumerable<string> ScenarioNames()
    {
        foreach (var scenario in RichTextBoxTypingScenarios.All())
        {
            yield return scenario.Name;
        }
    }

    /// <summary>Every scenario publishes the text changes that were recorded for it.</summary>
    /// <param name="name">The name of the scenario.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(ScenarioNames))]
    public async Task EditPublishesTheRecordedChanges(string name)
    {
        var actual = RichTextBoxTypingScenarios.Run(name);

        await Assert.That(actual).IsEqualTo(Expected[name]);
    }

    /// <summary>Every scenario has a recorded description and every description has a scenario.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryScenarioIsRecorded()
    {
        var names = new List<string>(ScenarioNames());

        await Assert.That(Expected.Count).IsEqualTo(names.Count);
        foreach (var name in names)
        {
            await Assert.That(Expected.ContainsKey(name)).IsTrue();
        }
    }
}
