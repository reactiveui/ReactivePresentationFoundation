// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.OpenFolderManagedContract;

/// <summary>Compares Windows Shell multi-selection ordering with genuine WPF.</summary>
/// <remarks>
/// Opt in with RPF_FOLDER_MULTI_ORDER_ORACLE=1 and run on an interactive Windows desktop.
/// Run only this test in a dedicated process using its exact treenode filter. In the
/// titled chooser, use the ascending Name view. Click Alpha, press Ctrl+Down and
/// Ctrl+Space, then choose Select Folder. The first FolderOk is vetoed. Click Beta,
/// press Ctrl+Down and Ctrl+Space, then choose Select Folder again. Each run uses its
/// own empty temporary directories and removes them once the dialog returns. If the
/// test times out, close the isolated test process before removing the reported folder.
/// </remarks>
[NotInParallel]
public sealed class OpenFolderMultiSelectionOracleTests
{
    /// <summary>The bounded manual interaction period.</summary>
    private const int TimeoutMinutes = 2;

    /// <summary>The expected number of acceptance callbacks.</summary>
    private const int EventCount = 2;

    /// <summary>The opt-in test parameter.</summary>
    private const string OptIn = "RPF_FOLDER_MULTI_ORDER_ORACLE=1";

    /// <summary>The required filter for a dedicated test process.</summary>
    private const string IsolatedFilter = "/*/*/OpenFolderMultiSelectionOracleTests/VetoedAndAcceptedSelectionsKeepShellOrder";

    /// <summary>The dialog title used to identify this specific test.</summary>
    private const string DialogTitle = "RPF isolated folder order oracle";

    /// <summary>The first folder name.</summary>
    private const string Alpha = "Alpha";

    /// <summary>The second folder name.</summary>
    private const string Beta = "Beta";

    /// <summary>The third folder name.</summary>
    private const string Gamma = "Gamma";

    /// <summary>Checks ordered callbacks and result after a veto and changed selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task VetoedAndAcceptedSelectionsKeepShellOrder()
    {
        if (!OperatingSystem.IsWindows() ||
            (Environment.GetEnvironmentVariable("RPF_FOLDER_MULTI_ORDER_ORACLE") != "1" &&
             !Environment.GetCommandLineArgs().Contains(OptIn, StringComparer.Ordinal)))
        {
            Skip.Test("Requires an interactive Windows desktop and the multi-order oracle opt-in.");
            return;
        }

        if (!Environment.GetCommandLineArgs().Contains(IsolatedFilter, StringComparer.Ordinal))
        {
            throw new InvalidOperationException("Run the multi-order oracle alone using its exact treenode filter.");
        }

        var root = Directory.CreateTempSubdirectory("rpf-multi-order-");
        var folders = new[] { Path.Combine(root.FullName, Alpha), Path.Combine(root.FullName, Beta), Path.Combine(root.FullName, Gamma) };
        var completion = new TaskCompletionSource<Observation>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            foreach (var folder in folders)
            {
                _ = Directory.CreateDirectory(folder);
            }

            var thread = new Thread(() => ObserveSelections(root, folders, completion)) { IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }
        catch (Exception setupFailure)
        {
            try
            {
                Cleanup(root, folders);
            }
            catch (Exception cleanupFailure)
            {
                throw new AggregateException(setupFailure, cleanupFailure);
            }

            throw;
        }

        Observation observation;
        try
        {
            observation = await completion.Task.WaitAsync(TimeSpan.FromMinutes(TimeoutMinutes));
        }
        catch (TimeoutException exception) when (!completion.Task.IsCompleted)
        {
            throw new TimeoutException($"The isolated chooser did not finish. Close its test process before removing {root.FullName}.", exception);
        }

        await Assert.That(observation.Result == true).IsTrue();
        await Assert.That(observation.Events.Length).IsEqualTo(EventCount);
        await Assert.That(observation.Events[0].SequenceEqual([folders[0], folders[1]])).IsTrue();
        await Assert.That(observation.Events[1].SequenceEqual([folders[1], folders[2]])).IsTrue();
        await Assert.That(observation.Final.SequenceEqual(observation.Events[1])).IsTrue();
    }

    /// <summary>Preserves unexpected contents when cleanup cannot remove a candidate.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CleanupPreservesUnexpectedFiles()
    {
        var root = Directory.CreateTempSubdirectory("rpf-multi-cleanup-");
        var folder = Directory.CreateDirectory(Path.Combine(root.FullName, Alpha));
        var sentinel = Path.Combine(folder.FullName, "unexpected.txt");
        await File.WriteAllTextAsync(sentinel, "preserve");
        try
        {
            await Assert.That(() => Cleanup(root, [folder.FullName])).Throws<AggregateException>();
            await Assert.That(File.Exists(sentinel)).IsTrue();
        }
        finally
        {
            File.Delete(sentinel);
            folder.Delete();
            root.Delete();
        }
    }

    /// <summary>Removes the created portion of an incomplete setup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CleanupRemovesPartialSetup()
    {
        var root = Directory.CreateTempSubdirectory("rpf-multi-cleanup-");
        var first = Directory.CreateDirectory(Path.Combine(root.FullName, Alpha)).FullName;
        var missing = Path.Combine(root.FullName, Beta);
        Cleanup(root, [first, missing]);
        await Assert.That(Directory.Exists(root.FullName)).IsFalse();
    }

    /// <summary>Captures the two Shell callbacks on the dialog's STA owner thread.</summary>
    /// <param name="root">The owned directory containing the candidates.</param>
    /// <param name="folders">The exact candidate paths owned by this test.</param>
    /// <param name="completion">Receives the final result or exception.</param>
    private static void ObserveSelections(DirectoryInfo root, string[] folders, TaskCompletionSource<Observation> completion)
    {
        Observation? observation = null;
        Exception? failure = null;
        try
        {
            var dialog = new OpenFolderDialog { Title = DialogTitle, InitialDirectory = root.FullName, Multiselect = true, AddToRecent = false };
            var events = new List<string[]>();
            dialog.FolderOk += (_, args) =>
            {
                events.Add((string[])dialog.FolderNames.Clone());
                args.Cancel = events.Count == 1;
            };

            var result = dialog.ShowDialog();
            observation = new(result, dialog.FolderNames, [.. events]);
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        try
        {
            Cleanup(root, folders);
        }
        catch (Exception cleanupFailure)
        {
            failure = failure is null ? cleanupFailure : new AggregateException(failure, cleanupFailure);
        }

        if (failure is not null)
        {
            _ = completion.TrySetException(failure);
        }
        else
        {
            _ = completion.TrySetResult(observation!);
        }
    }

    /// <summary>Removes only this test's empty candidate directories and root.</summary>
    /// <param name="root">The uniquely created test root.</param>
    /// <param name="folders">The exact candidate paths.</param>
    private static void Cleanup(DirectoryInfo root, string[] folders)
    {
        List<Exception> failures = [];
        foreach (var folder in folders)
        {
            try
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder);
                }
            }
            catch (Exception failure)
            {
                failures.Add(failure);
            }
        }

        try
        {
            root.Delete();
        }
        catch (Exception failure)
        {
            failures.Add(failure);
        }

        if (failures.Count == 0)
        {
            return;
        }

        throw new AggregateException("The test could not remove all of its empty directories.", failures);
    }

    /// <summary>The final Shell result and callback snapshots.</summary>
    /// <param name="Result">Whether the second selection was accepted.</param>
    /// <param name="Final">The final selection.</param>
    /// <param name="Events">Selections observed by the callbacks.</param>
    private sealed record Observation(bool? Result, string[] Final, string[][] Events);
}
