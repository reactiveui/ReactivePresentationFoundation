// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises the Windows Shell path on an interactive desktop.</summary>
[NotInParallel]
public sealed class WindowsFileDialogInteractiveTests
{
    /// <summary>The number of acceptances requested from the operator.</summary>
    private const int ExpectedCalls = 2;

    /// <summary>A veto keeps the native dialog open until the next acceptance.</summary>
    /// <param name="save">Whether to show the save dialog.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ShellDialogRetriesAfterVeto(bool save)
    {
        if (!OperatingSystem.IsWindows() || Environment.GetEnvironmentVariable("RPF_WINDOWS_FILE_DIALOG_TESTS") != "1")
        {
            Skip.Test("Requires an interactive Windows desktop and RPF_WINDOWS_FILE_DIALOG_TESTS=1.");
            return;
        }

        var directory = Directory.CreateTempSubdirectory("rpf-windows-file-dialog-");
        try
        {
            var selected = Path.Combine(directory.FullName, "chosen.txt");
            if (!save)
            {
                await File.WriteAllTextAsync(selected, "selected");
            }

            var observation = await ShowAsync(save, directory.FullName, selected);
            await Assert.That(observation.Result).IsTrue();
            await Assert.That(observation.Calls).IsEqualTo(ExpectedCalls);
            await Assert.That(observation.FirstName).IsEqualTo(selected);
            await Assert.That(observation.FinalName).IsEqualTo(selected);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Shows the Shell dialog on a dedicated STA thread.</summary>
    /// <param name="save">Whether to show a save dialog.</param>
    /// <param name="directory">The initial directory.</param>
    /// <param name="selected">The file the operator should select twice.</param>
    /// <returns>The dialog result and callback observations.</returns>
    [SupportedOSPlatform("windows")]
    private static Task<(bool? Result, int Calls, string? FirstName, string FinalName)> ShowAsync(bool save, string directory, string selected)
    {
        var completion = new TaskCompletionSource<(bool? Result, int Calls, string? FirstName, string FinalName)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                FileDialog dialog = save ? new SaveFileDialog { CreateTestFile = false, OverwritePrompt = false } : new OpenFileDialog();
                dialog.Title = "Accept chosen.txt twice (first acceptance is vetoed)";
                dialog.InitialDirectory = directory;
                dialog.FileName = selected;
                dialog.Filter = "Text files|*.txt";
                dialog.AddToRecent = false;
                var calls = 0;
                string? firstName = null;
                dialog.FileOk += (_, args) =>
                {
                    calls++;
                    firstName ??= dialog.FileName;
                    args.Cancel = calls == 1;
                };
                var result = dialog.ShowDialog();
                completion.SetResult((result, calls, firstName, dialog.FileName));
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
