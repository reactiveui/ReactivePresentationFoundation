// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Dashboard.Tests;

/// <summary>Checks the production file-workspace report independently of native dialog interaction.</summary>
public sealed class FileDialogResultReportTests
{
    /// <summary>The deliberately non-default selected filter.</summary>
    private const int SelectedFilter = 2;

    /// <summary>The first safe name contains whitespace and Unicode.</summary>
    private const string FirstName = "first report é.txt";

    /// <summary>The later safe name remains visible in the complete list.</summary>
    private const string SecondName = "second.csv";

    /// <summary>The first safe property and full ordered list are displayed independently.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectionReportsActualFirstSafeNameAndCompleteList()
    {
        const string FirstPath = "/reports/first report é.txt";
        const string SecondPath = "/exports/second.csv";
        var report = FileDialogResultReport.Format(true, [FirstPath, SecondPath], FirstName, [FirstName, SecondName], SelectedFilter);
        await Assert.That(report).Contains($"Selected files:{Environment.NewLine}{FirstPath}{Environment.NewLine}{SecondPath}");
        await Assert.That(report).Contains($"First safe name: {FirstName}{Environment.NewLine}Safe names:{Environment.NewLine}{FirstName}{Environment.NewLine}{SecondName}");
        await Assert.That(report).EndsWith($"Filter index: {SelectedFilter}");
    }

    /// <summary>An empty first safe property is not replaced with a later list entry.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EmptyFirstSafeNameKeepsLaterSafeNamesVisible()
    {
        var report = FileDialogResultReport.Format(true, [null, "/exports/second.csv"], string.Empty, [string.Empty, SecondName], SelectedFilter);
        await Assert.That(report).Contains($"First safe name: {Environment.NewLine}Safe names:{Environment.NewLine}{Environment.NewLine}{SecondName}");
        await Assert.That(report).EndsWith($"Filter index: {SelectedFilter}");
    }

    /// <summary>Cancellation never exposes retained selection values.</summary>
    /// <param name="result">The unsuccessful chooser result.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(null)]
    public async Task CancellationDoesNotReportRetainedSelection(bool? result)
    {
        var report = FileDialogResultReport.Format(result, [FirstName], FirstName, [FirstName], SelectedFilter);
        await Assert.That(report).IsEqualTo("Selection cancelled.");
        await Assert.That(FileDialogResultReport.Format(result)).IsEqualTo(report);
    }
}
