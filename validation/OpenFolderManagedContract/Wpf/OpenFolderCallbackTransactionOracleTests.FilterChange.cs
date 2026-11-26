// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.OpenFolderManagedContract;

/// <content>Observes native acceptance after managed filter replacement.</content>
public sealed partial class OpenFolderCallbackTransactionOracleTests
{
    /// <summary>The synthetic filter read that replaces two filters with one.</summary>
    private const int ShortenedFilterStage = 6;

    /// <summary>The synthetic filter read retaining both original filters.</summary>
    private const int RetainedFilterStage = 7;

    /// <summary>The native selection of the original second filter.</summary>
    private const int NativeSecondFilter = 2;

    /// <summary>The event mode that vetoes acceptance.</summary>
    private const int VetoEvent = 1;

    /// <summary>The event mode that throws during acceptance.</summary>
    private const int ThrowingEvent = 2;

    /// <summary>The original native filter configuration.</summary>
    private const string OriginalFilters = "Text|*.txt|Data|*.dat";

    /// <summary>The replacement filter configuration containing only the first pair.</summary>
    private const string ShortenedFilters = "Text|*.txt";

    /// <summary>Pre-event filter failures close with rollback, while ordinary success and veto remain distinct.</summary>
    /// <param name="save">Whether to use the save model.</param>
    /// <param name="shorten">Whether native filter retrieval reenters and shortens the managed filter.</param>
    /// <param name="validate">Whether managed selection processing is enabled.</param>
    /// <param name="eventMode">Zero for acceptance, one for veto, two for a throwing handler.</param>
    /// <returns>The genuine WPF callback assertions.</returns>
    [Test]
    [Arguments(false, true, true, 0)]
    [Arguments(true, true, true, 0)]
    [Arguments(false, true, false, 0)]
    [Arguments(true, true, false, 0)]
    [Arguments(false, false, true, 0)]
    [Arguments(true, false, true, 0)]
    [Arguments(false, false, true, 1)]
    [Arguments(true, false, true, 1)]
    [Arguments(false, false, true, 2)]
    [Arguments(true, false, true, 2)]
    public async Task NativeFilterReplacementPreservesCallbackBoundary(bool save, bool shorten, bool validate, int eventMode)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Requires genuine WPF 11 on Windows; no interactive desktop is needed.");
            return;
        }

        var model = CreateFilterChangeModel(save, validate);
        var result = InvokeConfiguredFileOk(model, shorten ? ShortenedFilterStage : RetainedFilterStage, eventMode == VetoEvent, true, eventMode == ThrowingEvent);
        var processingFailure = shorten && validate;
        var expected = ExpectedFilterChange(shorten, processingFailure, eventMode);
        await TestContext.Current!.OutputWriter.WriteLineAsync(
            $"FILTER-REPLACEMENT save={save} shorten={shorten} validate={validate} event={eventMode} " +
            $"hr={result.HResult} callbacks={result.Notifications} name={model.FileName} filterIndex={model.FilterIndex} filter={model.Filter}");
        await Assert.That(result.HResult).IsEqualTo(expected.HResult);
        await Assert.That(result.Notifications).IsEqualTo(processingFailure ? 0 : 1);
        await Assert.That(result.FilterReads).IsEqualTo(1);
        await Assert.That(result.FailureCalls).IsEqualTo(0);
        await Assert.That(result.Results).IsEqualTo(1);
        await Assert.That(result.Windows).IsEqualTo(1);
        await Assert.That(model.FileName).IsEqualTo(expected.Name);
        await Assert.That(model.FileNames).IsEquivalentTo(new[] { expected.Name });
        await Assert.That(model.FilterIndex).IsEqualTo(expected.FilterIndex);
        await Assert.That(model.Filter).IsEqualTo(expected.Filter);
        if (processingFailure)
        {
            return;
        }

        await Assert.That(result.ObservedName).IsEqualTo(SelectedName);
    }

    /// <summary>Configures a model without filesystem prompts or extension mutation.</summary>
    /// <param name="save">Whether to create the save model.</param>
    /// <param name="validate">Whether managed validation runs.</param>
    /// <returns>The configured genuine WPF model.</returns>
    private static FileDialog CreateFilterChangeModel(bool save, bool validate)
    {
        var model = (FileDialog)CreateModel(!save, validate, save);
        model.CheckFileExists = false;
        model.AddExtension = false;
        model.Filter = OriginalFilters;
        model.FilterIndex = InitialFilter;
        if (model is SaveFileDialog saving)
        {
            saving.OverwritePrompt = false;
            saving.CreatePrompt = false;
        }

        return model;
    }

    /// <summary>Describes the state expected after native completion and transaction rollback.</summary>
    /// <param name="shorten">Whether the filter was replaced.</param>
    /// <param name="processingFailure">Whether the native index exceeds the replacement filter.</param>
    /// <param name="eventMode">The handler behavior.</param>
    /// <returns>The expected completion and public state.</returns>
    private static (int HResult, string Name, int FilterIndex, string Filter) ExpectedFilterChange(bool shorten, bool processingFailure, int eventMode)
    {
        var rollback = processingFailure || eventMode != 0;
        return (!processingFailure && eventMode == VetoEvent ? 1 : 0,
            rollback ? WindowName : SelectedName,
            rollback ? ReentrantFilter : NativeSecondFilter,
            shorten ? ShortenedFilters : OriginalFilters);
    }

    /// <summary>Replaces the managed filter while retaining the native second-filter selection.</summary>
    /// <param name="self">The synthetic native interface.</param>
    /// <param name="index">The returned native filter index.</param>
    private static unsafe void ApplyFilterChange(nint self, uint* index)
    {
        var instance = (nint*)self;
        if (instance[FailureIndex] is not (ShortenedFilterStage or RetainedFilterStage))
        {
            return;
        }

        if (instance[FailureIndex] == ShortenedFilterStage)
        {
            ((FileDialog)GCHandle.FromIntPtr(instance[HandleIndex]).Target!).Filter = ShortenedFilters;
        }

        *index = NativeSecondFilter;
    }
}
