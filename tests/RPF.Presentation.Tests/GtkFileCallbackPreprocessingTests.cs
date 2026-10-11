// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks the GTK file callback boundary independently of native selection automation.</summary>
public sealed class GtkFileCallbackPreprocessingTests
{
    /// <summary>The selection retained when native acceptance fails.</summary>
    private const string PreviousName = "previous.txt";

    /// <summary>The tentative native selection.</summary>
    private const string CandidateName = "candidate.txt";

    /// <summary>The native filter index invalidated by the current one-pair filter.</summary>
    private const int NativeFilter = 2;

    /// <summary>The original filter index restored after rejection or failure.</summary>
    private const int PreviousFilter = 3;

    /// <summary>The event mode that throws.</summary>
    private const int ThrowingEvent = 2;

    /// <summary>Preprocessing failure closes with rollback; disabled validation, veto and handler failure remain distinct.</summary>
    /// <param name="save">Whether to exercise the save model.</param>
    /// <param name="validate">Whether managed preprocessing is enabled.</param>
    /// <param name="invalidFilter">Whether preprocessing encounters an invalid selected filter.</param>
    /// <param name="eventMode">Zero accepts, one vetoes and two throws.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, true, true, 0)]
    [Arguments(true, true, true, 0)]
    [Arguments(false, false, true, 0)]
    [Arguments(true, false, true, 0)]
    [Arguments(false, true, false, 0)]
    [Arguments(true, true, false, 0)]
    [Arguments(false, true, false, 1)]
    [Arguments(true, true, false, 1)]
    [Arguments(false, true, false, 2)]
    [Arguments(true, true, false, 2)]
    public async Task NativePreprocessingUsesTheCallbackFailureBoundary(bool save, bool validate, bool invalidFilter, int eventMode)
    {
        FileDialog dialog = save ? new SaveFileDialog { OverwritePrompt = false } : new OpenFileDialog();
        dialog.FileName = PreviousName;
        dialog.FilterIndex = PreviousFilter;
        dialog.Filter = invalidFilter ? "Text|*.txt" : "Text|*.txt|Data|*.dat";
        dialog.ValidateNames = validate;
        dialog.CheckFileExists = false;
        dialog.CheckPathExists = false;
        dialog.AddExtension = false;
        var candidateName = System.IO.Path.GetFullPath(CandidateName);
        var callbacks = 0;
        string? observedName = null;
        dialog.FileOk += (_, args) =>
        {
            callbacks++;
            observedName = dialog.FileName;
            args.Cancel = eventMode == 1;
            if (eventMode != ThrowingEvent)
            {
                return;
            }

            dialog.FileName = "changed-by-handler";
            throw new InvalidOperationException("file callback failure");
        };
        var method = typeof(FileDialog).GetMethod("TryAcceptFromNative", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var accept = method.CreateDelegate<Func<string[], int, Func<string, bool>, Action<string>, bool>>(dialog);
        var result = accept([candidateName], NativeFilter, static _ => true, static _ => { });
        var processingFailure = validate && invalidFilter;
        var rollback = processingFailure || eventMode != 0;
        await Assert.That(result).IsEqualTo(eventMode != 1);
        await Assert.That(callbacks).IsEqualTo(processingFailure ? 0 : 1);
        await Assert.That(observedName).IsEqualTo(processingFailure ? null : candidateName);
        await Assert.That(dialog.FileName).IsEqualTo(rollback ? PreviousName : candidateName);
        await Assert.That(dialog.FileNames).IsEquivalentTo(new[] { rollback ? PreviousName : candidateName });
        await Assert.That(dialog.FilterIndex).IsEqualTo(rollback ? PreviousFilter : NativeFilter);
    }
}
