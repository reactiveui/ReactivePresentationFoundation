// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.FileDialogCallbackOracle;

/// <summary>Observes how genuine WPF handles a throwing FileOk handler.</summary>
[NotInParallel]
public sealed class FileDialogCallbackTests
{
    /// <summary>The initially configured filter.</summary>
    private const int InitialFilter = 2;

    /// <summary>A filter value written by the handler before it throws.</summary>
    private const int HandlerFilter = 17;

    /// <summary>A throwing handler is expected to close the chooser and restore the prior state.</summary>
    /// <param name="save">Whether to show a save dialog.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ThrowingFileOkRestoresPriorSelection(bool save)
    {
        if (Environment.GetEnvironmentVariable("RPF_WPF_FILE_CALLBACK_ORACLE") != "1")
        {
            Skip.Test("Requires an interactive Windows desktop and RPF_WPF_FILE_CALLBACK_ORACLE=1.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-wpf-file-callback-");
        try
        {
            var previous = Path.Combine(root.FullName, "previous.txt");
            var chosen = Path.Combine(root.FullName, save ? "new.txt" : "chosen.txt");
            await File.WriteAllTextAsync(previous, "previous");
            if (!save)
            {
                await File.WriteAllTextAsync(chosen, "chosen");
            }

            var observation = await ShowAsync(save, root.FullName, previous, chosen);
            await Assert.That(observation.Result).IsTrue();
            await Assert.That(observation.Calls).IsEqualTo(1);
            await Assert.That(observation.Observed).IsEqualTo(chosen);
            await Assert.That(observation.Name).IsEqualTo(previous);
            await Assert.That(observation.Filter).IsEqualTo(InitialFilter);
            await Assert.That(File.Exists(chosen)).IsEqualTo(!save);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Shows one genuine WPF file dialog on an STA thread.</summary>
    /// <param name="save">Whether to show a save dialog.</param>
    /// <param name="directory">The temporary directory.</param>
    /// <param name="previous">The initially configured name.</param>
    /// <param name="chosen">The path the operator should select.</param>
    /// <returns>The native result and managed callback observations.</returns>
    private static Task<(bool? Result, int Calls, string? Observed, string Name, int Filter)> ShowAsync(bool save, string directory, string previous, string chosen)
    {
        var completion = new TaskCompletionSource<(bool? Result, int Calls, string? Observed, string Name, int Filter)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                FileDialog dialog = save ? new SaveFileDialog { CreateTestFile = false, OverwritePrompt = false } : new OpenFileDialog();
                dialog.Title = $"Select {chosen}";
                dialog.InitialDirectory = directory;
                dialog.FileName = previous;
                dialog.Filter = "All files|*.*|Text files|*.txt";
                dialog.FilterIndex = InitialFilter;
                dialog.AddToRecent = false;
                var calls = 0;
                string? observed = null;
                dialog.FileOk += (_, _) =>
                {
                    calls++;
                    observed = dialog.FileName;
                    dialog.FileName = "handler-change";
                    dialog.FilterIndex = HandlerFilter;
                    throw new IOException("FileOk oracle failure");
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
