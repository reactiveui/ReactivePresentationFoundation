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

    /// <summary>The existing directory input case.</summary>
    private const string FolderCase = "folder";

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

        var selected = Environment.GetEnvironmentVariable("RPF_WPF_EDIT_CASE")?.Split('-');
        if (selected is not [_, "true" or "false"])
        {
            throw new InvalidOperationException("Select one supported supervised test case.");
        }

        var validate = selected[1] == "true";
        var kind = selected[0];
        var reject = kind is "file" or "missing" or "invalid" or "match" or "question";
        var completion = new TaskCompletionSource<(bool? Result, int Calls, string Target, string[] EventNames, string[] Names)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = new Thread(() => RunCase(validate, kind, completion)) { IsBackground = true };
        caller.SetApartmentState(ApartmentState.STA);
        caller.Start();
        var actual = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(caller.Join(TimeSpan.FromSeconds(JoinSeconds))).IsTrue();
        if (reject)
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
    /// <param name="kind">The type of path to submit.</param>
    /// <param name="completion">The result returned to the test.</param>
    private static void RunCase(bool validate, string kind, TaskCompletionSource<(bool? Result, int Calls, string Target, string[] EventNames, string[] Names)> completion)
    {
        var root = Directory.CreateTempSubdirectory("rpf-wpf-edited-existing-");
        try
        {
            var existingFile = Path.Combine(root.FullName, "existing-file.txt");
            File.WriteAllText(existingFile, "folder chooser fixture");
            var existingFolder = Directory.CreateDirectory(Path.Combine(root.FullName, "existing-folder")).FullName;
            var target = kind switch
            {
                "file" => existingFile,
                FolderCase => existingFolder,
                "missing" => Path.Combine(root.FullName, "missing-folder"),
                "invalid" => Path.Combine(root.FullName, "invalid<name>"),
                "wildcard" => Path.Combine(root.FullName, "missing*"),
                "pattern" => Path.Combine(existingFolder, "missing*"),
                "question" => "missing?",
                "match" => "existing*",
                "trailing" => existingFolder + Path.DirectorySeparatorChar,
                "relative" => Path.GetFileName(existingFolder),
                "quoted" => $"\"{existingFolder}\"",
                _ => throw new ArgumentOutOfRangeException(nameof(kind)),
            };
            var dialog = new OpenFolderDialog
            {
                Title = $"RPF WPF edited existing {kind} validate {validate}",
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
            File.WriteAllText(Path.Combine(Scratch, "stage.txt"), $"{validate}|{kind == "file"}|{target}");
            var result = dialog.ShowDialog();
            var expected = kind == "wildcard" ? root.FullName : existingFolder;
            _ = completion.TrySetResult((result, calls, expected, eventNames, dialog.FolderNames));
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
