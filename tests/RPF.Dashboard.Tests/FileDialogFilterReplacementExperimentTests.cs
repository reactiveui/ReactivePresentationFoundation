// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Dashboard.Tests;

/// <summary>Checks the operator-driven experiment without native windows or timers.</summary>
public sealed class FileDialogFilterReplacementExperimentTests
{
    /// <summary>The callback count after a subsequent native event.</summary>
    private const int RepeatedCallbacks = 2;

    /// <summary>The single managed replacement expected from the experiment.</summary>
    private static readonly string[] ExpectedReplacement = [FileDialogFilterReplacementExperiment.ReplacementFilter];

    /// <summary>The retained selection used in result reports.</summary>
    private static readonly string[] RetainedNames = ["previous.txt"];

    /// <summary>The required native second filter changes once and vetoes the first valid callback.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SecondFilterReplacesOnceAndVetoes()
    {
        var experiment = new FileDialogFilterReplacementExperiment();
        var replacements = new List<string>();
        await Assert.That(experiment.HandleFileOk(FileDialogFilterReplacementExperiment.SecondFilter, replacements.Add)).IsTrue();
        await Assert.That(experiment.Applied).IsTrue();
        await Assert.That(experiment.Callbacks).IsEqualTo(1);
        await Assert.That(replacements).IsEquivalentTo(ExpectedReplacement);
        await Assert.That(experiment.Instruction.Contains("confirm again", StringComparison.Ordinal)).IsTrue();
        await Assert.That(experiment.HandleFileOk(FileDialogFilterReplacementExperiment.SecondFilter, replacements.Add)).IsFalse();
        await Assert.That(experiment.Callbacks).IsEqualTo(RepeatedCallbacks);
        await Assert.That(replacements.Count).IsEqualTo(1);
    }

    /// <summary>The first filter cannot accidentally turn the scenario into ordinary acceptance.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FirstFilterVetoesWithoutReplacing()
    {
        var experiment = new FileDialogFilterReplacementExperiment();
        var replacements = new List<string>();
        await Assert.That(experiment.HandleFileOk(1, replacements.Add)).IsTrue();
        await Assert.That(experiment.Applied).IsFalse();
        await Assert.That(replacements.Count).IsEqualTo(0);
        await Assert.That(experiment.Instruction.Contains("Select the second", StringComparison.Ordinal)).IsTrue();
        await Assert.That(experiment.HandleFileOk(FileDialogFilterReplacementExperiment.SecondFilter, replacements.Add)).IsTrue();
        await Assert.That(experiment.Applied).IsTrue();
        await Assert.That(replacements.Count).IsEqualTo(1);
    }

    /// <summary>Cancellation and completion both label retained paths without offering file operations.</summary>
    /// <param name="accepted">The native completion result.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CompletionReportsRetainedNamesAndDisabledActions(bool accepted)
    {
        var experiment = new FileDialogFilterReplacementExperiment();
        _ = experiment.HandleFileOk(FileDialogFilterReplacementExperiment.SecondFilter, static _ => { });
        var report = experiment.FormatResult(accepted, RetainedNames, FileDialogFilterReplacementExperiment.SecondFilter);
        await Assert.That(report.Contains($"result={accepted}", StringComparison.Ordinal)).IsTrue();
        await Assert.That(report.Contains("FileOk callbacks=1", StringComparison.Ordinal)).IsTrue();
        await Assert.That(report.Contains("previous.txt", StringComparison.Ordinal)).IsTrue();
        await Assert.That(report.Contains("not a new file selection", StringComparison.Ordinal)).IsTrue();
        await Assert.That(report.Contains("Read and write actions remain disabled", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Canceling before the first callback does not mutate filter state.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CancelBeforeCallbackRetainsUnmodifiedExperiment()
    {
        var experiment = new FileDialogFilterReplacementExperiment();
        var report = experiment.FormatResult(false, [], 1);
        await Assert.That(experiment.Applied).IsFalse();
        await Assert.That(experiment.Callbacks).IsEqualTo(0);
        await Assert.That(report.Contains("managed filter shortened=False", StringComparison.Ordinal)).IsTrue();
    }
}
