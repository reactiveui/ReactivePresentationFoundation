// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace RPF.FileDialogCallbackOracle;

/// <summary>Shares the same interactive veto-and-cancel contract between WPF and RPF.</summary>
[NotInParallel]
public sealed class FileDialogVetoCancellationTests
{
    /// <summary>The filter index before the dialog is shown.</summary>
    private const int InitialFilter = 2;

    /// <summary>A filter index written by the vetoing callback.</summary>
    private const int HandlerFilter = 17;

    /// <summary>A veto followed by cancellation restores the prior file and filter.</summary>
    /// <param name="save">Whether to show a save dialog.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task VetoThenCancelRestoresPriorState(bool save)
    {
        if (!OperatingSystem.IsWindows() || Environment.GetEnvironmentVariable("RPF_WINDOWS_FILE_VETO_TESTS") != "1")
        {
            Skip.Test("Requires an interactive Windows desktop and RPF_WINDOWS_FILE_VETO_TESTS=1.");
            return;
        }

        var directory = Directory.CreateTempSubdirectory("rpf-file-veto-");
        try
        {
            var previous = Path.Combine(directory.FullName, "previous.txt");
            var selected = Path.Combine(directory.FullName, save ? "new.txt" : "chosen.txt");
            await File.WriteAllTextAsync(previous, "previous");
            if (!save)
            {
                await File.WriteAllTextAsync(selected, "chosen");
            }

            var observation = await ShowAsync(save, directory.FullName, previous, selected);
            await Assert.That(observation.Result).IsFalse();
            await Assert.That(observation.Calls).IsEqualTo(1);
            await Assert.That(observation.Observed).IsEqualTo(selected);
            await Assert.That(observation.Name).IsEqualTo(previous);
            await Assert.That(observation.Filter).IsEqualTo(InitialFilter);
            await Assert.That(File.Exists(selected)).IsEqualTo(!save);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Shows the dialog on an STA thread and observes the veto transaction.</summary>
    /// <param name="save">Whether to show a save dialog.</param>
    /// <param name="directory">The initial directory.</param>
    /// <param name="previous">The name set before showing the dialog.</param>
    /// <param name="selected">The name the operator should submit before cancelling.</param>
    /// <returns>The result and selection state after cancellation.</returns>
    [SupportedOSPlatform("windows")]
    private static Task<(bool? Result, int Calls, string? Observed, string Name, int Filter)> ShowAsync(bool save, string directory, string previous, string selected)
    {
        var completion = new TaskCompletionSource<(bool? Result, int Calls, string? Observed, string Name, int Filter)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                FileDialog dialog = save ? new SaveFileDialog { CreateTestFile = false, OverwritePrompt = false } : new OpenFileDialog();
                dialog.Title = $"Select {selected}, then cancel after veto";
                dialog.InitialDirectory = directory;
                dialog.FileName = previous;
                dialog.Filter = "All files|*.*|Text files|*.txt";
                dialog.FilterIndex = InitialFilter;
                dialog.AddToRecent = false;
                var calls = 0;
                string? observed = null;
                dialog.FileOk += (_, args) =>
                {
                    calls++;
                    observed = dialog.FileName;
                    dialog.FileName = "handler-change";
                    dialog.FilterIndex = HandlerFilter;
                    args.Cancel = true;
                };
                var result = dialog.ShowDialog();
                completion.SetResult((result, calls, observed, dialog.FileName, dialog.FilterIndex));
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }
}
