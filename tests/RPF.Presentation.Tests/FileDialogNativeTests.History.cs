// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The maximum time to wait for the child history writer.</summary>
    private const int HistoryWriterTimeoutMilliseconds = 30_000;

    /// <summary>Writes a requested client directory when invoked as a child test.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WriteClientHistoryInChild()
    {
        var client = Environment.GetEnvironmentVariable("RPF_HISTORY_TEST_CLIENT");
        var directory = Environment.GetEnvironmentVariable("RPF_HISTORY_TEST_DIRECTORY");
        var stateRoot = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
        if (client is null || directory is null || stateRoot is null || !IsCanonicalRecentPath(stateRoot, Path.GetTempPath()))
        {
            Skip.Test("This test is invoked by the isolated native history scenario.");
            return;
        }

        WriteWithIndependentStore(Guid.Parse(client), directory);
        await Assert.That(Directory.Exists(directory)).IsTrue();
    }

    /// <summary>Exercises shared history and an independent writer while on the GTK thread.</summary>
    /// <param name="root">The test folder containing both selections.</param>
    /// <param name="first">The first folder.</param>
    /// <param name="second">The second folder.</param>
    /// <returns>The observed results and directory hints.</returns>
    private static (bool? FolderResult, string FileAfterFolder, bool? FileResult, string FolderAfterFile, bool? VetoResult,
        string FolderAfterVeto, bool? SaveResult, string FolderAfterSave, bool WriterResult, string FolderAfterWrite, string FileAfterWrite, string Initial)
        ExerciseSharedHistory(string root, string first, string second)
    {
        var client = Guid.NewGuid();
        var folder = SelectSingleFolder(root, first, client);
        var fileAfterFolder = InitialFile(client);
        var file = Path.Combine(second, "history.txt");
        File.Create(file).Dispose();

        var accepted = SelectHistoryFile(file, client, veto: false);
        var folderAfterFile = RememberedFolder(client);
        var vetoFile = Path.Combine(first, "veto.txt");
        File.Create(vetoFile).Dispose();

        var vetoed = SelectHistoryFile(vetoFile, client, veto: true);
        var folderAfterVeto = RememberedFolder(client);
        var save = new SaveFileDialog { FileName = vetoFile, InitialDirectory = first, ClientGuid = client, AddToRecent = false, OverwritePrompt = false };
        var saved = Drive(() => save.ShowDialog(), static (window, _, tick) => RespondWhenLoaded(window, tick));
        var folderAfterSave = RememberedFolder(client);
        var writerResult = WriteFromChildProcess(client, second);
        var initial = InitialFolder(new OpenFolderDialog { ClientGuid = client, InitialDirectory = first });
        return (folder.Result, fileAfterFolder, accepted, folderAfterFile, vetoed, folderAfterVeto, saved, folderAfterSave, writerResult,
            RememberedFolder(client), InitialFile(client), initial);
    }

    /// <summary>Accepts or vetoes a file selection using the same client identity.</summary>
    /// <param name="file">The existing file to select.</param>
    /// <param name="client">The explicit client identifier.</param>
    /// <param name="veto">Whether to reject the selection.</param>
    /// <returns>The dialog result.</returns>
    private static bool? SelectHistoryFile(string file, Guid client, bool veto)
    {
        var dialog = new OpenFileDialog { FileName = file, InitialDirectory = Path.GetDirectoryName(file)!, ClientGuid = client, AddToRecent = false };
        var rejected = false;
        dialog.FileOk += (_, args) =>
        {
            args.Cancel = veto;
            rejected = veto;
        };
        return Drive(() => dialog.ShowDialog(), (window, _, tick) => RespondWhenLoaded(window, tick, rejected ? Cancel : Accept));
    }

    /// <summary>Reads the file chooser's initial directory hint.</summary>
    /// <param name="client">The explicit client identifier.</param>
    /// <returns>The selected hint.</returns>
    private static string InitialFile(Guid client)
    {
        return RunOnGtkWorker(() =>
        {
            using var backend = CreateBackend(new OpenFileDialog { ClientGuid = client, AddToRecent = false });
            if (!(bool)InvokeBackend(backend, "WaitForFileInitialSelection")!)
            {
                throw new InvalidOperationException("The file chooser closed before its initial directory was resolved.");
            }

            return (string)Backend.GetField("_fileInitialDirectory", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
        });
    }

    /// <summary>Updates the isolated state through a separate store instance.</summary>
    /// <param name="client">The explicit client identifier.</param>
    /// <param name="directory">The replacement directory.</param>
    private static void WriteWithIndependentStore(Guid client, string directory)
    {
        var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.DialogClientStateStore", throwOnError: true)!;
        var store = Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.NonPublic, binder: null, args: [null, null], culture: null)!;
        _ = type.GetMethod("Write", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(store, [client, directory]);
    }

    /// <summary>Writes state in a separately launched test process.</summary>
    /// <param name="client">The explicit client identifier.</param>
    /// <param name="directory">The replacement directory.</param>
    /// <returns>Whether the child test completed successfully.</returns>
    private static bool WriteFromChildProcess(Guid client, string directory)
    {
        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("The test process path is unavailable.");
        var start = new ProcessStartInfo(executable) { UseShellExecute = false };
        if (string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            start.ArgumentList.Add(typeof(FileDialogNativeTests).Assembly.Location);
        }

        start.ArgumentList.Add("--treenode-filter");
        start.ArgumentList.Add("/*/*/FileDialogNativeTests/WriteClientHistoryInChild");
        start.ArgumentList.Add("--zero-tests-policy");
        start.ArgumentList.Add("strict");
        start.Environment["RPF_HISTORY_TEST_CLIENT"] = client.ToString("D");
        start.Environment["RPF_HISTORY_TEST_DIRECTORY"] = directory;
        var results = Directory.CreateTempSubdirectory("rpf-history-results-");
        try
        {
            start.ArgumentList.Add("--results-directory");
            start.ArgumentList.Add(results.FullName);
            using var process = Process.Start(start) ?? throw new InvalidOperationException("The history writer could not start.");
            if (!process.WaitForExit(HistoryWriterTimeoutMilliseconds))
            {
                process.Kill();
                process.WaitForExit();
                return false;
            }

#if NET11_0_OR_GREATER
            var status = process.WaitForExitStatus();
            return !status.Canceled && status.Signal is null && status.ExitCode == 0;
#else
            return process.ExitCode == 0;
#endif
        }
        finally
        {
            results.Delete(recursive: true);
        }
    }

    /// <summary>Checks shared history, veto behavior, refresh and explicit initial precedence.</summary>
    /// <param name="history">The observed results.</param>
    /// <param name="first">The first folder.</param>
    /// <param name="second">The second folder.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifySharedHistory(
        (bool? FolderResult, string FileAfterFolder, bool? FileResult, string FolderAfterFile, bool? VetoResult,
        string FolderAfterVeto, bool? SaveResult, string FolderAfterSave, bool WriterResult, string FolderAfterWrite, string FileAfterWrite, string Initial) history,
        string first,
        string second)
    {
        await Assert.That(history.FolderResult).IsTrue();
        await Assert.That(history.FileAfterFolder).IsEqualTo(first);
        await Assert.That(history.FileResult).IsTrue();
        await Assert.That(history.FolderAfterFile).IsEqualTo(second);
        await Assert.That(history.VetoResult).IsFalse();
        await Assert.That(history.FolderAfterVeto).IsEqualTo(second);
        await Assert.That(history.SaveResult).IsTrue();
        await Assert.That(history.FolderAfterSave).IsEqualTo(first);
        await Assert.That(history.WriterResult).IsTrue();
        await Assert.That(history.FolderAfterWrite).IsEqualTo(second);
        await Assert.That(history.FileAfterWrite).IsEqualTo(second);
        await Assert.That(history.Initial).IsEqualTo(first);
    }
}
