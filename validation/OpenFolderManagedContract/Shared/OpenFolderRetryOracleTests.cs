// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.OpenFolderManagedContract;

/// <summary>Exercises native cancellation, retry and reuse of the same folder dialog.</summary>
/// <remarks>
/// Opt in on an interactive Windows desktop with RPF_FOLDER_RETRY_ORACLE=1, either as an
/// environment variable or a --test-parameter value. Filter to /*/*/OpenFolderRetryOracleTests/*.
/// The test creates %TEMP%/RPF-folder-retry-oracle/A and B. In the uniquely titled
/// "RPF retry oracle - veto A then accept B" chooser, use Alt+D to navigate to A, then
/// click Select Folder. The handler vetoes this first submission, so the chooser must stay
/// open. Navigate to B and click Select Folder. The same instance reopens with title
/// "RPF retry oracle - reopen accept A"; navigate to A and click Select Folder once.
/// A UI driver must wait for those titles, perform the same three submissions, and never
/// dismiss a chooser with Cancel. Only the first callback is vetoed. Existing folders are
/// retained so navigation and result paths remain deterministic and reviewable after a run.
/// This source is shared verbatim by the genuine WPF and RPF validation executables.
/// </remarks>
[NotInParallel]
public sealed class OpenFolderRetryOracleTests
{
    /// <summary>Vetoing A permits B in that invocation and A after reopening the same dialog.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task VetoThenRetryAndReopenPreservesResultsAndEvents()
    {
        if (!OperatingSystem.IsWindows() ||
            (Environment.GetEnvironmentVariable("RPF_FOLDER_RETRY_ORACLE") != "1" &&
             !Environment.GetCommandLineArgs().Contains("RPF_FOLDER_RETRY_ORACLE=1", StringComparer.Ordinal)))
        {
            Skip.Test("Requires an interactive Windows desktop and RPF_FOLDER_RETRY_ORACLE=1.");
            return;
        }

        const int timeoutMinutes = 3;
        const int acceptedInvocationEventCount = 2;
        var root = Path.Combine(Path.GetTempPath(), "RPF-folder-retry-oracle");
        var folderA = Directory.CreateDirectory(Path.Combine(root, "A")).FullName;
        var folderB = Directory.CreateDirectory(Path.Combine(root, "B")).FullName;
        var completion = new TaskCompletionSource<Observation>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = new Thread(() => ObserveDialog(root, completion)) { IsBackground = true };
        if (OperatingSystem.IsWindows())
        {
            caller.SetApartmentState(ApartmentState.STA);
        }

        caller.Start();
        var observed = await completion.Task.WaitAsync(TimeSpan.FromMinutes(timeoutMinutes));
        await Assert.That(observed.FirstResult).IsTrue();
        await Assert.That(observed.FirstName).IsEqualTo(folderB);
        await Assert.That(string.Join(';', observed.FirstNames)).IsEqualTo(folderB);
        await Assert.That(string.Join(';', observed.FirstSafeNames)).IsEqualTo("B");
        await Assert.That(observed.FirstEventCount).IsEqualTo(acceptedInvocationEventCount);
        await Assert.That(observed.SecondResult).IsTrue();
        await Assert.That(observed.SecondName).IsEqualTo(folderA);
        await Assert.That(string.Join(';', observed.SecondNames)).IsEqualTo(folderA);
        await Assert.That(string.Join(';', observed.SecondSafeNames)).IsEqualTo("A");
        await Assert.That(observed.SendersMatch).IsTrue();
        await Assert.That(string.Join('\n', observed.Events)).IsEqualTo(
            $"{folderA}|{folderA}|A|A|False\n{folderB}|{folderB}|B|B|False\n{folderA}|{folderA}|A|A|False");
    }

    /// <summary>Runs both dialog invocations on the caller thread.</summary>
    /// <param name="root">The folder containing the selection targets.</param>
    /// <param name="completion">Receives the dialog observations or failure.</param>
    private static void ObserveDialog(string root, TaskCompletionSource<Observation> completion)
    {
        try
        {
            var dialog = new OpenFolderDialog
            {
                Title = "RPF retry oracle - veto A then accept B",
                InitialDirectory = root,
                AddToRecent = false,
            };
            var events = new List<string>();
            var sendersMatch = true;
            dialog.FolderOk += (sender, args) =>
            {
                sendersMatch &= ReferenceEquals(sender, dialog);
                events.Add($"{dialog.FolderName}|{string.Join(';', dialog.FolderNames)}|{dialog.SafeFolderName}|{string.Join(';', dialog.SafeFolderNames)}|{args.Cancel}");
                args.Cancel = events.Count == 1;
            };

            var firstResult = dialog.ShowDialog();
            var firstName = dialog.FolderName;
            var firstNames = dialog.FolderNames;
            var firstSafeNames = dialog.SafeFolderNames;
            var firstEventCount = events.Count;
            dialog.Title = "RPF retry oracle - reopen accept A";
            var secondResult = dialog.ShowDialog();
            completion.SetResult(new(
                firstResult,
                firstName,
                firstNames,
                firstSafeNames,
                firstEventCount,
                secondResult,
                dialog.FolderName,
                dialog.FolderNames,
                dialog.SafeFolderNames,
                events.ToArray(),
                sendersMatch));
        }
        catch (Exception exception)
        {
            _ = completion.TrySetException(exception);
        }
    }

    /// <summary>Copies caller-thread observations before returning them to the assertion thread.</summary>
    /// <param name="FirstResult">The first invocation result.</param>
    /// <param name="FirstName">The first accepted folder path.</param>
    /// <param name="FirstNames">The first accepted folder paths.</param>
    /// <param name="FirstSafeNames">The first accepted folder names.</param>
    /// <param name="FirstEventCount">The first invocation callback count.</param>
    /// <param name="SecondResult">The second invocation result.</param>
    /// <param name="SecondName">The second accepted folder path.</param>
    /// <param name="SecondNames">The second accepted folder paths.</param>
    /// <param name="SecondSafeNames">The second accepted folder names.</param>
    /// <param name="Events">The callback observations.</param>
    /// <param name="SendersMatch">Whether every callback sender is the dialog.</param>
    private sealed record Observation(
        bool? FirstResult,
        string FirstName,
        string[] FirstNames,
        string[] FirstSafeNames,
        int FirstEventCount,
        bool? SecondResult,
        string SecondName,
        string[] SecondNames,
        string[] SecondSafeNames,
        string[] Events,
        bool SendersMatch);
}
