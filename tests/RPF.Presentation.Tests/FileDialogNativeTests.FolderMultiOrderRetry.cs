// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The bounded wait for the isolated native dialog worker.</summary>
    private const int MultiOrderTimeoutSeconds = 50;

    /// <summary>The expected number of acceptance callbacks.</summary>
    private const int MultiOrderCallbackCount = 2;

    /// <summary>The ordered retry input stages.</summary>
    private enum FolderMultiOrderStage
    {
        /// <summary>Focus and select the first row.</summary>
        FocusFirst,

        /// <summary>Extend Alpha to Beta.</summary>
        SelectFirstRange,

        /// <summary>Observe and submit Alpha and Beta.</summary>
        SubmitFirst,

        /// <summary>Wait for the first callback to veto.</summary>
        WaitVeto,

        /// <summary>Replace the selection with Beta.</summary>
        FocusRetry,

        /// <summary>Extend Beta to Gamma.</summary>
        SelectRetryRange,

        /// <summary>Observe and submit Beta and Gamma.</summary>
        SubmitRetry,

        /// <summary>Wait for the accepted chooser to close.</summary>
        Complete,
    }

    /// <summary>Matches the WPF ordered multiselection snapshots across a veto and replacement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeFolderMultiSelectionOrderSurvivesVetoRetry()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FILE_DIALOG_NATIVE_TESTS") != "1" ||
            Environment.GetEnvironmentVariable("RPF_FOLDER_MULTI_ORDER_RETRY_TESTS") != "1")
        {
            Skip.Test("Run on an isolated Linux display with RPF_FILE_DIALOG_NATIVE_TESTS=1 and " +
                "RPF_FOLDER_MULTI_ORDER_RETRY_TESTS=1.");
            return;
        }

        var dataDirectory = Environment.GetEnvironmentVariable(DataHomeVariable);
        var stateDirectory = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
        if (!IsIsolatedRecentDirectory(dataDirectory, Path.GetTempPath()) || !GlibUsesRecentDirectory(dataDirectory!) ||
            !IsIsolatedRecentDirectory(stateDirectory, Path.GetTempPath()) ||
            string.Equals(dataDirectory, stateDirectory, StringComparison.Ordinal))
        {
            Skip.Test("Set XDG_DATA_HOME and XDG_STATE_HOME to separate fresh, empty " +
                "rpf-dialog-test-* directories directly under the temporary directory.");
            return;
        }

        Exception? failure = null;
        FolderMultiOrderObservation? observation = null;
        var thread = new Thread(() =>
        {
            try
            {
                observation = ExerciseFolderMultiOrderRetry();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(MultiOrderTimeoutSeconds)))
        {
            throw new TimeoutException("The isolated GTK multi-selection oracle did not finish.");
        }

        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }

        await AssertFolderMultiOrderObservation(observation);
    }

    /// <summary>Checks native sets and ordered managed snapshots.</summary>
    /// <param name="observation">The completed observation.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertFolderMultiOrderObservation(FolderMultiOrderObservation? observation)
    {
        await Assert.That(observation).IsNotNull();
        var actual = observation!;
        string[] first = [actual.Paths[0], actual.Paths[1]];
        string[] retry = [actual.Paths[1], actual.Paths[MultiOrderCallbackCount]];
        await Assert.That(actual.Result).IsTrue();
        await Assert.That(actual.Callbacks.Length).IsEqualTo(MultiOrderCallbackCount);
        await Assert.That(actual.NativeSelections.Length).IsEqualTo(MultiOrderCallbackCount);
        await Assert.That(actual.Callbacks[0].SequenceEqual(first, StringComparer.Ordinal)).IsTrue();
        await Assert.That(actual.Callbacks[1].SequenceEqual(retry, StringComparer.Ordinal)).IsTrue();
        await Assert.That(actual.FinalNames.SequenceEqual(retry, StringComparer.Ordinal)).IsTrue();
        await Assert.That(actual.NativeSelections[0]).IsEquivalentTo(first);
        await Assert.That(actual.NativeSelections[1]).IsEquivalentTo(retry);
        await Assert.That(actual.SameChooser).IsTrue();
    }

    /// <summary>Records the native retry and removes the fixture.</summary>
    /// <returns>The observations for assertions outside the native loop.</returns>
    private static FolderMultiOrderObservation ExerciseFolderMultiOrderRetry()
    {
        var root = Directory.CreateTempSubdirectory("rpf-folder-multi-order-");
        Exception? failure = null;
        FolderMultiOrderObservation? observation = null;
        try
        {
            observation = ObserveFolderMultiOrderRetry(root);
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        try
        {
            DeleteFolderMultiOrderDirectories(root);
        }
        catch (Exception cleanupFailure) when (failure is not null)
        {
            throw new AggregateException(failure, cleanupFailure);
        }

        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return observation!;
    }

    /// <summary>Observes the native retry before cleaning the fixture.</summary>
    /// <param name="root">The temporary fixture directory.</param>
    /// <returns>The observed selections.</returns>
    private static FolderMultiOrderObservation ObserveFolderMultiOrderRetry(DirectoryInfo root)
    {
        string[] paths =
        [
            root.CreateSubdirectory("Alpha").FullName,
            root.CreateSubdirectory("Beta").FullName,
            root.CreateSubdirectory("Gamma").FullName,
        ];
        var dialog = new OpenFolderDialog { InitialDirectory = root.FullName, Multiselect = true, AddToRecent = false };
        var callbacks = new List<string[]>();
        var selections = new List<string[]>();
        var completedCallbacks = 0;
        dialog.FolderOk += (_, args) =>
        {
            callbacks.Add(dialog.FolderNames);
            args.Cancel = callbacks.Count == 1;
            Volatile.Write(ref completedCallbacks, callbacks.Count);
        };
        var stage = FolderMultiOrderStage.FocusFirst;
        nint firstChooser = 0;
        var sameChooser = false;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            CheckFolderMultiOrderProgress(window, message, tick, stage, Volatile.Read(ref completedCallbacks));
            if (tick < SelectionTick || !FolderChooserReady(window) || CurrentFolder(window) != root.FullName)
            {
                return;
            }

            stage = AdvanceFolderMultiOrderRetry(window, stage, paths, Volatile.Read(ref completedCallbacks), selections);
            if (stage == FolderMultiOrderStage.WaitVeto && firstChooser == 0)
            {
                firstChooser = window;
            }

            if (stage == FolderMultiOrderStage.FocusRetry)
            {
                sameChooser = window == firstChooser;
            }

            sameChooser &= stage != FolderMultiOrderStage.Complete || window == firstChooser;
        });
        return new(result, paths, [.. callbacks], [.. selections], dialog.FolderNames, sameChooser);
    }

    /// <summary>Checks bounded progress and unexpected messages.</summary>
    /// <param name="window">The chooser window.</param>
    /// <param name="message">Whether a message is visible.</param>
    /// <param name="tick">The current tick.</param>
    /// <param name="stage">The current stage.</param>
    /// <param name="callbacks">The completed callbacks.</param>
    private static void CheckFolderMultiOrderProgress(nint window, bool message, int tick, FolderMultiOrderStage stage, int callbacks)
    {
        if (message)
        {
            throw new InvalidOperationException("Unexpected message while selecting ordered folders.");
        }

        if (tick != MaximumTicks - 1)
        {
            return;
        }

        throw new InvalidOperationException($"Ordered retry stalled: stage={stage}, callbacks={callbacks}, " +
            $"folder={CurrentFolder(window)}, selected={string.Join(';', SelectedNames(window))}");
    }

    /// <summary>Removes the known empty fixture directories.</summary>
    /// <param name="root">The fixture directory.</param>
    private static void DeleteFolderMultiOrderDirectories(DirectoryInfo root)
    {
        foreach (var name in new[] { "Alpha", "Beta", "Gamma" })
        {
            var path = Path.Combine(root.FullName, name);
            if (Directory.Exists(path))
            {
                Directory.Delete(path);
            }
        }

        root.Delete();
    }

    /// <summary>Advances one bounded native input stage after observing the preceding selection.</summary>
    /// <param name="window">The chooser window.</param>
    /// <param name="stage">The current stage.</param>
    /// <param name="paths">The three ascending folder paths.</param>
    /// <param name="callbacks">The completed callback count.</param>
    /// <param name="selections">Raw selections captured immediately before each acceptance.</param>
    /// <returns>The next stage.</returns>
    private static FolderMultiOrderStage AdvanceFolderMultiOrderRetry(nint window, FolderMultiOrderStage stage, string[] paths, int callbacks, List<string[]> selections)
    {
        var selected = SelectedNames(window);
        return stage switch
        {
            FolderMultiOrderStage.FocusFirst => FocusFolderMultiOrderSelection(window, stage, retry: false),
            FolderMultiOrderStage.SelectFirstRange =>
                ExtendFolderMultiOrderSelection(window, selected, paths[0], stage),
            FolderMultiOrderStage.SubmitFirst =>
                SubmitFolderMultiOrderSelection(window, selected, paths, 0, selections, stage),
            FolderMultiOrderStage.WaitVeto => callbacks == 1 ? FolderMultiOrderStage.FocusRetry : stage,
            FolderMultiOrderStage.FocusRetry => FocusFolderMultiOrderSelection(window, stage, retry: true),
            FolderMultiOrderStage.SelectRetryRange =>
                ExtendFolderMultiOrderSelection(window, selected, paths[1], stage),
            FolderMultiOrderStage.SubmitRetry =>
                SubmitFolderMultiOrderSelection(window, selected, paths, 1, selections, stage),
            FolderMultiOrderStage.Complete => stage,
            _ => stage,
        };
    }

    /// <summary>Focuses and selects the first or replacement folder.</summary>
    /// <param name="window">The chooser window.</param>
    /// <param name="stage">The current stage.</param>
    /// <param name="retry">Whether to select the replacement folder.</param>
    /// <returns>The next stage.</returns>
    private static FolderMultiOrderStage FocusFolderMultiOrderSelection(nint window, FolderMultiOrderStage stage, bool retry)
    {
        if (retry)
        {
            return SendFolderListRowClick(window, FindMultipleFileList(window), 1)
                ? FolderMultiOrderStage.SelectRetryRange
                : stage;
        }

        var (focused, sent) = BeginFileListSelection(window, FindMultipleFileList(window));
        if (!focused || !sent)
        {
            return stage;
        }

        RequireFolderMultiOrderInput(SendFileListToggleKey(window));
        return FolderMultiOrderStage.SelectFirstRange;
    }

    /// <summary>Extends an observed single folder to the next folder.</summary>
    /// <param name="window">The chooser window.</param>
    /// <param name="selected">The raw selection.</param>
    /// <param name="expected">The expected single folder.</param>
    /// <param name="stage">The current stage.</param>
    /// <returns>The next stage.</returns>
    private static FolderMultiOrderStage ExtendFolderMultiOrderSelection(nint window, string[] selected, string expected, FolderMultiOrderStage stage)
    {
        if (!selected.SequenceEqual([expected], StringComparer.Ordinal))
        {
            return stage;
        }

        RequireFolderMultiOrderInput(SendFileListMultipleKeys(window, all: false));
        return stage == FolderMultiOrderStage.SelectFirstRange
            ? FolderMultiOrderStage.SubmitFirst
            : FolderMultiOrderStage.SubmitRetry;
    }

    /// <summary>Submits the expected pair without modifying the captured native ordering.</summary>
    /// <param name="window">The chooser window.</param>
    /// <param name="selected">The raw selection.</param>
    /// <param name="paths">The fixture paths.</param>
    /// <param name="offset">The first expected path index.</param>
    /// <param name="selections">The observed native snapshots.</param>
    /// <param name="stage">The current stage.</param>
    /// <returns>The next stage.</returns>
    private static FolderMultiOrderStage SubmitFolderMultiOrderSelection(
        nint window,
        string[] selected,
        string[] paths,
        int offset,
        List<string[]> selections,
        FolderMultiOrderStage stage)
    {
        var sorted = (string[])selected.Clone();
        Array.Sort(sorted, StringComparer.Ordinal);
        string[] expected = [paths[offset], paths[offset + 1]];
        if (!sorted.SequenceEqual(expected, StringComparer.Ordinal))
        {
            return stage;
        }

        selections.Add(selected);
        ClickFolderSelect(window);
        return stage == FolderMultiOrderStage.SubmitFirst
            ? FolderMultiOrderStage.WaitVeto
            : FolderMultiOrderStage.Complete;
    }

    /// <summary>Fails immediately when native keyboard input could not be submitted.</summary>
    /// <param name="sent">Whether every transition was submitted.</param>
    private static void RequireFolderMultiOrderInput(bool sent)
    {
        if (sent)
        {
            return;
        }

        throw new InvalidOperationException("Native ordered folder selection keyboard input failed.");
    }

    /// <summary>The native and managed ordered retry observations.</summary>
    /// <param name="Result">The accepted retry result.</param>
    /// <param name="Paths">The ascending Alpha, Beta and Gamma paths.</param>
    /// <param name="Callbacks">The exact ordered FolderOk snapshots.</param>
    /// <param name="NativeSelections">The raw native selected paths before acceptance.</param>
    /// <param name="FinalNames">The exact ordered final managed selection.</param>
    /// <param name="SameChooser">Whether veto retry retained the chooser.</param>
    private sealed record FolderMultiOrderObservation(
        bool? Result,
        string[] Paths,
        string[][] Callbacks,
        string[][] NativeSelections,
        string[] FinalNames,
        bool SameChooser);
}
