// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.FileDialogManagedContract;

/// <summary>Exercises the same public open/save contract against WPF and RPF.</summary>
[NotInParallel]
public sealed class FileDialogContractTests
{
    /// <summary>A representative multi-entry filter.</summary>
    private const string StandardFilter = "Text|*.txt|All|*.*";

    /// <summary>The dialog defaults and retained reset properties match the WPF contract.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultsAndReset()
    {
        var open = new OpenFileDialog();
        var save = new SaveFileDialog();
        await Assert.That(open.CheckFileExists).IsTrue();
        await Assert.That(save.CheckFileExists).IsFalse();
        await Assert.That(save.OverwritePrompt).IsTrue();
        await Assert.That(save.CreateTestFile).IsTrue();
        open.ReadOnlyChecked = true;
        open.ShowReadOnly = true;
        open.Multiselect = true;
        open.ForcePreviewPane = true;
        open.Reset();
        await Assert.That(open.ReadOnlyChecked).IsTrue();
        await Assert.That(open.ShowReadOnly).IsTrue();
        await Assert.That(open.Multiselect).IsFalse();
        await Assert.That(open.ForcePreviewPane).IsFalse();
        save.CreatePrompt = true;
        save.CreateTestFile = false;
        save.OverwritePrompt = false;
        save.Reset();
        await Assert.That(save.CreatePrompt).IsTrue();
        await Assert.That(save.CreateTestFile).IsTrue();
        await Assert.That(save.OverwritePrompt).IsTrue();
    }

    /// <summary>Names and safe-name arrays preserve the caller's path and return defensive copies.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NamesAndSafeNames()
    {
        const string FileName = "file.txt";
        var path = Path.Combine("folder", FileName);
        var dialog = new OpenFileDialog { FileName = path };
        var names = dialog.FileNames;
        names[0] = "changed";
        var safe = dialog.SafeFileNames;
        safe[0] = "changed";
        await Assert.That(dialog.FileName).IsEqualTo(path);
        await Assert.That(dialog.SafeFileName).IsEqualTo(FileName);
        await Assert.That(dialog.SafeFileNames[0]).IsEqualTo(FileName);
        dialog.FileName = null;
        await Assert.That(dialog.FileName).IsEqualTo(string.Empty);
        await Assert.That(dialog.FileNames.Length).IsEqualTo(0);
    }

    /// <summary>Filter validation and default-extension normalization use the public WPF rules.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FiltersAndExtensions()
    {
        var dialog = new SaveFileDialog { Filter = StandardFilter, DefaultExt = ".txt" };
        await Assert.That(dialog.Filter).IsEqualTo(StandardFilter);
        await Assert.That(dialog.DefaultExt).IsEqualTo("txt");
        await Assert.That(() => dialog.Filter = "invalid").Throws<ArgumentException>();
        await Assert.That(dialog.Filter).IsEqualTo(StandardFilter);
        dialog.DefaultExt = ".";
        await Assert.That(dialog.DefaultExt).IsEqualTo(string.Empty);
        dialog.Filter = null;
        await Assert.That(dialog.Filter).IsEqualTo(string.Empty);
    }

    /// <summary>Empty file names and invalid filters report the WPF English messages.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnglishDiagnostics()
    {
        var previous = CultureInfo.CurrentUICulture;
        Exception openError;
        Exception saveError;
        Exception filterError;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
            openError = Capture(static () => new OpenFileDialog().OpenFile());
            saveError = Capture(static () => new SaveFileDialog().OpenFile());
            var dialog = new OpenFileDialog();
            filterError = Capture(() => dialog.Filter = "invalid");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }

        const string FileMessage = "Cannot access file because file name is null or empty.";
        await Assert.That(openError is InvalidOperationException && openError.Message == FileMessage).IsTrue();
        await Assert.That(saveError is InvalidOperationException && saveError.Message == FileMessage).IsTrue();
        await Assert.That(filterError is ArgumentException && filterError.Message.StartsWith("Provided filter string is not valid.", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Even empty filter fields form pairs and invalid updates leave the last value intact.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FilterPairsPreserveEmptyFieldsAndRejectUnmatchedFields()
    {
        foreach (FileDialog dialog in new FileDialog[] { new OpenFileDialog(), new SaveFileDialog() })
        {
            foreach (var filter in new[] { "|", "Name|", "|*.txt", "|||", "Name|*.txt|Other|*.md" })
            {
                dialog.Filter = filter;
                await Assert.That(dialog.Filter).IsEqualTo(filter);
            }

            var previous = dialog.Filter;
            await Assert.That(() => dialog.Filter = "Name|*.txt|unmatched").Throws<ArgumentException>();
            await Assert.That(dialog.Filter).IsEqualTo(previous);
            dialog.Filter = string.Empty;
            await Assert.That(dialog.Filter).IsEqualTo(string.Empty);
        }
    }

    /// <summary>FileOk subscribers survive reset and receive a shared cancellation argument.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FileOkSubscribersSurviveReset()
    {
        var dialog = new OpenFileDialog();
        var calls = new List<bool>();
        dialog.FileOk += (_, args) =>
        {
            calls.Add(args.Cancel);
            args.Cancel = true;
        };
        dialog.FileOk += (_, args) =>
        {
            calls.Add(args.Cancel);
            args.Cancel = false;
        };
        dialog.Reset();
        var eventArgs = new CancelEventArgs();
        _ = typeof(OpenFileDialog).GetMethod("OnItemOk", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(dialog, [eventArgs]);
        const int ExpectedCalls = 2;
        await Assert.That(calls.Count).IsEqualTo(ExpectedCalls);
        await Assert.That(calls[0]).IsFalse();
        await Assert.That(calls[1]).IsTrue();
        await Assert.That(eventArgs.Cancel).IsFalse();
    }

    /// <summary>Open and save stream APIs read and replace a private temporary file.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OpenAndSaveStreams()
    {
        var directory = Directory.CreateTempSubdirectory("rpf-file-contract-");
        try
        {
            var path = Path.Combine(directory.FullName, "example.txt");
            await File.WriteAllTextAsync(path, "original");
            var open = new OpenFileDialog { FileName = path };
            await using (var stream = open.OpenFile())
            using (var reader = new StreamReader(stream))
            {
                await Assert.That(await reader.ReadToEndAsync()).IsEqualTo("original");
            }

            var save = new SaveFileDialog { FileName = path };
            await using (var stream = save.OpenFile())
            await using (var writer = new StreamWriter(stream))
            {
                await writer.WriteAsync("replacement");
            }

            await Assert.That(await File.ReadAllTextAsync(path)).IsEqualTo("replacement");
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Captures an expected exception.</summary>
    /// <param name="action">The operation to execute.</param>
    /// <returns>The exception.</returns>
    private static Exception Capture(Action action)
    {
        try
        {
            action();
        }
        catch (Exception error)
        {
            return error;
        }

        throw new InvalidOperationException("The expected exception was not thrown.");
    }
}
