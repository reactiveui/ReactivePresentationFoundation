// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace WpfEditedExistingFileOracle;

/// <summary>Observes edited existing files and folders through the genuine Windows Shell.</summary>
[NotInParallel]
public sealed class EditedExistingFileTests
{
    /// <summary>The scratch directory shared with the supervised test operator.</summary>
    private const string Scratch = @"C:\Temp\rpf-wpf-edited-existing-20261210";

    /// <summary>The maximum duration of one interactive case.</summary>
    private const int TimeoutSeconds = 120;

    /// <summary>The maximum caller-thread completion wait.</summary>
    private const int JoinSeconds = 5;

    /// <summary>The edited-file case with name validation enabled.</summary>
    private const string FileTrue = "file-true";

    /// <summary>Checks an edited file or folder with each name-validation setting.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task EditedExistingFileOrFolder()
    {
        const string filter = "/*/*/EditedExistingFileTests/EditedExistingFileOrFolder";
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal))
        {
            Skip.Test("Run only as an explicitly selected and supervised native Shell test.");
            return;
        }

        var selected = Environment.GetEnvironmentVariable("RPF_WPF_EDIT_CASE");
        var validate = selected is FileTrue or "folder-true";
        var file = selected is "file-false" or FileTrue;
        if (selected is not ("file-false" or FileTrue or "folder-false" or "folder-true"))
        {
            throw new InvalidOperationException("Select one supported supervised test case.");
        }

        var completion = new TaskCompletionSource<(bool? Result, int Calls, string Target, string[] EventNames, string[] Names)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = new Thread(() => RunCase(validate, file, completion)) { IsBackground = true };
        caller.SetApartmentState(ApartmentState.STA);
        caller.Start();
        var actual = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(caller.Join(TimeSpan.FromSeconds(JoinSeconds))).IsTrue();
        if (file)
        {
            await Assert.That(actual.Result).IsFalse();
            await Assert.That(actual.Calls).IsEqualTo(0);
        }
        else
        {
            await Assert.That(actual.Result).IsTrue();
            await Assert.That(actual.Calls).IsEqualTo(1);
            await Assert.That(actual.EventNames).IsEquivalentTo(new[] { actual.Target });
            await Assert.That(actual.Names).IsEquivalentTo(new[] { actual.Target });
        }
    }

    /// <summary>Runs one Shell chooser on its own STA thread.</summary>
    /// <param name="validate">The validation setting.</param>
    /// <param name="file">Whether to submit a file.</param>
    /// <param name="completion">The result returned to the test.</param>
    private static void RunCase(bool validate, bool file, TaskCompletionSource<(bool? Result, int Calls, string Target, string[] EventNames, string[] Names)> completion)
    {
        var root = Directory.CreateTempSubdirectory("rpf-wpf-edited-existing-");
        try
        {
            var existingFile = Path.Combine(root.FullName, "existing-file.txt");
            File.WriteAllText(existingFile, "folder chooser fixture");
            var existingFolder = Directory.CreateDirectory(Path.Combine(root.FullName, "existing-folder")).FullName;
            var target = file ? existingFile : existingFolder;
            var dialog = new OpenFolderDialog
            {
                Title = $"RPF WPF edited existing {(file ? "file" : "folder")} validate {validate}",
                InitialDirectory = root.FullName,
                ValidateNames = validate,
                AddToRecent = false,
            };
            var calls = 0;
            string[] eventNames = [];
            dialog.FolderOk += (_, _) =>
            {
                calls++;
                eventNames = dialog.FolderNames;
            };
            _ = Directory.CreateDirectory(Scratch);
            File.WriteAllText(Path.Combine(Scratch, "stage.txt"), $"{validate}|{file}|{target}");
            var result = dialog.ShowDialog();
            _ = completion.TrySetResult((result, calls, target, eventNames, dialog.FolderNames));
        }
        catch (Exception exception)
        {
            _ = completion.TrySetException(exception);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
