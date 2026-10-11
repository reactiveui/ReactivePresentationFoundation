// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the public WPF file-dialog contracts independently of native UI automation.</summary>
[NotInParallel]
public sealed class FileDialogTests
{
    /// <summary>The second filter, also used for two-file fixtures.</summary>
    private const int SecondFilter = 2;

    /// <summary>The ordinary text filter.</summary>
    private const string TextFilter = "Text|*.txt";

    /// <summary>The pre-dialog file-name state.</summary>
    private const string PreviousName = "previous";

    /// <summary>The tentative selected file name.</summary>
    private const string CandidateName = "candidate";

    /// <summary>Large filters retain WPF's pair validation without allocating one string per token.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LargeFilterValidationAvoidsTokenAllocations()
    {
        const int PairCount = 20_000;
        const int MaximumAllocation = 65_536;
        var dialog = new OpenFileDialog();
        var filter = $"{string.Concat(Enumerable.Repeat("Label|*.txt|", PairCount))}Last|*.txt";
        dialog.Filter = TextFilter;
        var before = GC.GetAllocatedBytesForCurrentThread();
        dialog.Filter = filter;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        await Assert.That(dialog.Filter).IsEqualTo(filter);
        await Assert.That(allocated < MaximumAllocation).IsTrue();

        var invalid = $"{filter}|extra";
        await Assert.That(() => dialog.Filter = invalid).Throws<ArgumentException>();
        await Assert.That(dialog.Filter).IsEqualTo(filter);
    }

    /// <summary>File-dialog exceptions use WPF's localized resource messages.</summary>
    /// <param name="culture">The requested user-interface culture.</param>
    /// <param name="fileMessage">The expected empty-file-name message.</param>
    /// <param name="indexMessage">The expected invalid-filter-index message.</param>
    /// <param name="filterPrefix">The beginning of the invalid-filter message.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("en-US", "Cannot access file because file name is null or empty.", "Filter index is not valid.", "Provided filter string is not valid.")]
    [Arguments("fr-FR", "Impossible d'accéder au fichier parce que le nom de fichier est vide ou a la valeur null.", "Index de filtre non valide.", "La chaîne de filtre fournie est non valide.")]
    [Arguments("fr-CA", "Impossible d'accéder au fichier parce que le nom de fichier est vide ou a la valeur null.", "Index de filtre non valide.", "La chaîne de filtre fournie est non valide.")]
    [Arguments("ja-JP", "ファイル名が NULL または空のため、ファイルにアクセスできません。", "フィルター インデックスが無効です。", "指定されたフィルター文字列は無効です。")]
    public async Task DiagnosticsUseWpfResources(string culture, string fileMessage, string indexMessage, string filterPrefix)
    {
        var previous = CultureInfo.CurrentUICulture;
        Exception openError;
        Exception opensError;
        Exception saveError;
        Exception filterError;
        Exception indexError;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var open = new OpenFileDialog { FileName = string.Empty };
            openError = Capture(() => open.OpenFile());
            opensError = Capture(() => open.OpenFiles());
            saveError = Capture(static () => new SaveFileDialog().OpenFile());
            filterError = Capture(() => open.Filter = "invalid");
            open.Filter = TextFilter;
            indexError = Capture(() => Accept(open, [CandidateName], SecondFilter));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }

        await Assert.That(openError is InvalidOperationException && openError.Message == fileMessage).IsTrue();
        await Assert.That(opensError is InvalidOperationException && opensError.Message == fileMessage).IsTrue();
        await Assert.That(saveError is InvalidOperationException && saveError.Message == fileMessage).IsTrue();
        await Assert.That(filterError is ArgumentException && filterError.Message.StartsWith(filterPrefix, StringComparison.Ordinal)).IsTrue();
        await Assert.That(indexError is InvalidOperationException && indexError.Message == indexMessage).IsTrue();
    }

    /// <summary>Save confirmations use the WPF resource text with the selected path.</summary>
    /// <param name="culture">The requested user-interface culture.</param>
    /// <param name="createTemplate">The expected creation message template.</param>
    /// <param name="overwriteTemplate">The expected overwrite message template.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("en-US", "'{0}' does not exist.\nDo you want to create it?", "'{0}' already exists.\nDo you want to replace it?")]
    [Arguments("fr-FR", "'{0}' n'existe pas.\nVoulez-vous le créer\u00A0?", "'{0}' existe déjà.\nVoulez-vous le remplacer\u00A0?")]
    public async Task SaveConfirmationsUseWpfResources(string culture, string createTemplate, string overwriteTemplate)
    {
        var directory = Directory.CreateTempSubdirectory("rpf-save-prompt-");
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            var missing = Path.Combine(directory.FullName, "new % {0}.txt");
            var existing = Path.Combine(directory.FullName, "existing % {0}.txt");
            await File.WriteAllTextAsync(existing, "unchanged");
            var save = new SaveFileDialog { CreatePrompt = true, OverwritePrompt = true, CreateTestFile = false };
            var prompts = new List<string>();
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var createAccepted = Accept(save, [missing], answer: false, onConfirm: prompts.Add);
            var overwriteAccepted = Accept(save, [existing], answer: false, onConfirm: prompts.Add);
            CultureInfo.CurrentUICulture = previous;
            await Assert.That(createAccepted).IsFalse();
            await Assert.That(overwriteAccepted).IsFalse();
            await Assert.That(prompts.Count).IsEqualTo(SecondFilter);
            await Assert.That(prompts[0]).IsEqualTo(string.Format(CultureInfo.InvariantCulture, createTemplate, missing));
            await Assert.That(prompts[1]).IsEqualTo(string.Format(CultureInfo.InvariantCulture, overwriteTemplate, existing));
            await Assert.That(File.Exists(missing)).IsFalse();
            await Assert.That(await File.ReadAllTextAsync(existing)).IsEqualTo("unchanged");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
            directory.Delete(recursive: true);
        }
    }

    /// <summary>A missing selected file uses WPF's warning and does not raise FileOk.</summary>
    /// <param name="culture">The requested user-interface culture.</param>
    /// <param name="template">The expected missing-file message template.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("en-US", "'{0}' does not exist.\nVerify that the file name is correct.")]
    [Arguments("fr-FR", "'{0}' n'existe pas.\nVérifiez que le nom de fichier est correct.")]
    public async Task MissingFileUsesWpfWarning(string culture, string template)
    {
        var directory = Directory.CreateTempSubdirectory("rpf-missing-warning-");
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            var missing = Path.Combine(directory.FullName, "missing % {0}.txt");
            var dialog = new OpenFileDialog { FileName = PreviousName, CheckFileExists = true };
            var messages = new List<string>();
            var attempts = 0;
            dialog.FileOk += (_, _) => attempts++;
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var accepted = Accept(dialog, [missing], onMessage: messages.Add);
            CultureInfo.CurrentUICulture = previous;
            await Assert.That(accepted).IsFalse();
            await Assert.That(dialog.FileName).IsEqualTo(PreviousName);
            await Assert.That(attempts).IsEqualTo(0);
            await Assert.That(messages.Count).IsEqualTo(1);
            await Assert.That(messages[0]).IsEqualTo(string.Format(CultureInfo.InvariantCulture, template, missing));
            dialog.CheckFileExists = false;
            messages.Clear();
            await Assert.That(Accept(dialog, [missing], onMessage: messages.Add)).IsTrue();
            await Assert.That(messages.Count).IsEqualTo(0);
            await Assert.That(attempts).IsEqualTo(1);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Defaults, reset behavior and retained read-only/create-prompt quirks match WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultsAndResetPreserveWpfContracts()
    {
        var open = new OpenFileDialog();
        var save = new SaveFileDialog();
        await Assert.That(open.CheckFileExists).IsTrue();
        await Assert.That(save.CheckFileExists).IsFalse();
        await Assert.That(save.OverwritePrompt).IsTrue();
        await Assert.That(save.CreateTestFile).IsTrue();
        await Assert.That(save.CreatePrompt).IsFalse();
        await Assert.That(open.Multiselect).IsFalse();
        await Assert.That(open.ForcePreviewPane).IsFalse();
        await Assert.That(open.ReadOnlyChecked).IsFalse();
        await Assert.That(open.ShowReadOnly).IsFalse();
        foreach (FileDialog dialog in new FileDialog[] { open, save })
        {
            await VerifyCommonDefaultsAndReset(dialog);
        }

        open.ReadOnlyChecked = true;
        open.ShowReadOnly = true;
        open.ForcePreviewPane = true;
        open.Multiselect = true;
        open.Reset();
        await Assert.That(open.ReadOnlyChecked).IsTrue();
        await Assert.That(open.ShowReadOnly).IsTrue();
        await Assert.That(open.ForcePreviewPane).IsFalse();
        await Assert.That(open.Multiselect).IsFalse();
        save.CreatePrompt = true;
        save.CreateTestFile = false;
        save.OverwritePrompt = false;
        save.Reset();
        await Assert.That(save.CreatePrompt).IsTrue();
        await Assert.That(save.CreateTestFile).IsTrue();
        await Assert.That(save.OverwritePrompt).IsTrue();
        await Assert.That(open.ToString()).IsEqualTo("Microsoft.Win32.OpenFileDialog: Title: , FileName: ");
        await Assert.That(save.ToString()).Contains("Microsoft.Win32.SaveFileDialog: Title:");
    }

    /// <summary>Properties retain source-compatible names, null rules and defensive copies.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NamesFiltersAndExtensionsHaveWpfPropertyBehavior()
    {
        var dialog = new OpenFileDialog();
        await Assert.That(dialog.OpenFiles().Length).IsEqualTo(0);
        await Assert.That(() => dialog.OpenFile()).Throws<InvalidOperationException>();
        await Assert.That(static () => new SaveFileDialog().OpenFile()).Throws<InvalidOperationException>();
        dialog.FileName = string.Empty;
        await Assert.That(dialog.FileNames.Length).IsEqualTo(1);
        await Assert.That(dialog.SafeFileName).IsEqualTo(string.Empty);
        await Assert.That(dialog.SafeFileNames[0]).IsEqualTo(string.Empty);
        await Assert.That(() => dialog.OpenFiles()).Throws<InvalidOperationException>();
        dialog.FileName = "/tmp/name with space.txt";
        var names = dialog.FileNames;
        names[0] = "changed";
        await Assert.That(dialog.FileName).IsEqualTo("/tmp/name with space.txt");
        await Assert.That(dialog.SafeFileName).IsEqualTo("name with space.txt");
        await Assert.That(dialog.SafeFileNames[0]).IsEqualTo("name with space.txt");
        dialog.FileName = null;
        await Assert.That(dialog.FileNames.Length).IsEqualTo(0);
        foreach (var value in new[] { null, string.Empty, ".", ".txt", "txt", "..tar" })
        {
            dialog.DefaultExt = value;
            var expected = value ?? string.Empty;
            if (expected.StartsWith('.'))
            {
                expected = expected[1..];
            }

            await Assert.That(dialog.DefaultExt).IsEqualTo(expected);
        }

        foreach (var value in new[] { null, string.Empty, "|", TextFilter, "Text|*.txt;*.TXT|All|*.*" })
        {
            dialog.Filter = value;
            dialog.Filter = value;
            await Assert.That(dialog.Filter).IsEqualTo(value ?? string.Empty);
        }

        var valid = dialog.Filter;
        foreach (var value in new[] { "broken", "Text|*.txt|broken" })
        {
            await Assert.That(() => dialog.Filter = value).Throws<ArgumentException>();
            await Assert.That(dialog.Filter).IsEqualTo(valid);
        }

        dialog.FilterIndex = int.MinValue;
        await Assert.That(dialog.FilterIndex).IsEqualTo(int.MinValue);
        await Assert.That(typeof(OpenFileDialog).BaseType).IsEqualTo(typeof(FileDialog));
        await Assert.That(typeof(FileDialog).BaseType).IsEqualTo(typeof(CommonItemDialog));
        await Assert.That(typeof(CommonItemDialog).BaseType).IsEqualTo(typeof(CommonDialog));
        await Assert.That(typeof(FileDialog).GetEvent(nameof(FileDialog.FileOk))!.EventHandlerType).IsEqualTo(typeof(CancelEventHandler));
    }

    /// <summary>Extension processing, validation bypasses and error paths use the public options.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectionValidationAndExtensionOrderAreCorrect()
    {
        var directory = Directory.CreateTempSubdirectory("rpf-dialog-unit-");
        try
        {
            var name = Path.Combine(directory.FullName, "document");
            await File.WriteAllTextAsync($"{name}.txt", "text");
            await File.WriteAllTextAsync($"{name}.csv", "csv");
            var dialog = new OpenFileDialog { Filter = "Text|*.missing;*.txt|CSV|*.csv", DefaultExt = ".csv" };
            await Assert.That(Accept(dialog, [name])).IsTrue();
            await Assert.That(dialog.FileName).IsEqualTo($"{name}.csv");
            dialog.DefaultExt = null;
            await Assert.That(Accept(dialog, [name])).IsTrue();
            await Assert.That(dialog.FileName).IsEqualTo($"{name}.txt");
            await Assert.That(Accept(dialog, [name], SecondFilter)).IsTrue();
            await Assert.That(dialog.FileName).IsEqualTo($"{name}.csv");
            dialog.Filter = "All|*.*;*.?";
            await Assert.That(Accept(dialog, [name])).IsFalse();
            await File.WriteAllTextAsync(name, "plain");
            await Assert.That(Accept(dialog, [name])).IsTrue();
            dialog.Filter = "All|*.?";
            await Assert.That(Accept(dialog, [name])).IsTrue();
            dialog.Filter = "All|*";
            await Assert.That(Accept(dialog, [name])).IsTrue();
            dialog.AddExtension = false;
            await Assert.That(Accept(dialog, [name])).IsTrue();
            await Assert.That(Accept(dialog, [$"{name}.absent"])).IsFalse();
            await Assert.That(Accept(dialog, [directory.FullName])).IsFalse();
            await Assert.That(Accept(dialog, ["bad\0name"])).IsFalse();
            await Assert.That(Accept(dialog, [])).IsFalse();
            dialog.CheckFileExists = false;
            await Assert.That(Accept(dialog, [$"{name}.new"])).IsTrue();
            await Assert.That(Accept(dialog, [Path.Combine(name, "missing", "file")])).IsFalse();
            dialog.CheckPathExists = false;
            await Assert.That(Accept(dialog, [Path.Combine(name, "missing", "file")])).IsTrue();
            dialog.ValidateNames = false;
            await Assert.That(Accept(dialog, ["literal\0name"])).IsTrue();
            await Assert.That(dialog.FileName).IsEqualTo("literal\0name");
            dialog.ValidateNames = true;
            dialog.Filter = "|";
            await Assert.That(() => Accept(dialog, [name])).Throws<InvalidOperationException>();
            dialog.Filter = TextFilter;
            await Assert.That(() => Accept(dialog, [name], SecondFilter)).Throws<InvalidOperationException>();
            await Assert.That(Accept(dialog, [name], 0)).IsTrue();
            dialog.DefaultExt = ".";
            dialog.AddExtension = true;
            await Assert.That(Accept(dialog, [name], 0)).IsTrue();
            await Assert.That(dialog.FileName).IsEqualTo($"{name}.");
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>FileOk sees tentative values and cancellation or exceptions restore the previous state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FileOkRollsBackCancelledAndThrowingHandlers()
    {
        var dialog = new OpenFileDialog { FileName = PreviousName, FilterIndex = SecondFilter, ValidateNames = false };
        CancelEventHandler reject = (sender, args) =>
        {
            if (!ReferenceEquals(sender, dialog) || dialog.FileName != CandidateName || dialog.FilterIndex != 1)
            {
                throw new InvalidOperationException("FileOk did not see the tentative state.");
            }

            args.Cancel = true;
        };
        dialog.FileOk += reject;
        await Assert.That(Accept(dialog, [CandidateName])).IsFalse();
        await Assert.That(dialog.FileName).IsEqualTo(PreviousName);
        await Assert.That(dialog.FilterIndex).IsEqualTo(SecondFilter);
        dialog.FileOk -= reject;
        CancelEventHandler throwing = static (_, _) => throw new IOException("handler failure");
        dialog.FileOk += throwing;
        await Assert.That(() => Accept(dialog, [CandidateName])).Throws<IOException>();
        await Assert.That(dialog.FileName).IsEqualTo(PreviousName);
        await Assert.That(dialog.FilterIndex).IsEqualTo(SecondFilter);
        dialog.FileOk -= throwing;
        await Assert.That(Accept(dialog, [CandidateName])).IsTrue();
    }

    /// <summary>A native FileOk handler failure closes the chooser after restoring its previous state.</summary>
    /// <param name="save">Whether to exercise a save dialog.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NativeFileOkFailureRestoresStateAndCloses(bool save)
    {
        const int HandlerFilterIndex = 17;
        FileDialog dialog = save ? new SaveFileDialog() : new OpenFileDialog();
        dialog.FileName = PreviousName;
        dialog.FilterIndex = SecondFilter;
        dialog.ValidateNames = false;
        var calls = 0;
        dialog.FileOk += (_, _) =>
        {
            calls++;
            dialog.FileName = "handler-change";
            dialog.FilterIndex = HandlerFilterIndex;
            throw new IOException("handler failure");
        };
        dialog.FileOk += (_, _) => calls++;
        var accept = typeof(FileDialog).GetMethod("TryAcceptFromNative", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var arguments = new object[] { new[] { CandidateName }, 1, (Func<string, bool>)(static _ => true), (Action<string>)(static _ => { }) };
        await Assert.That((bool)accept.Invoke(dialog, arguments)!).IsTrue();
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(dialog.FileName).IsEqualTo(PreviousName);
        await Assert.That(dialog.FilterIndex).IsEqualTo(SecondFilter);

        dialog.ValidateNames = true;
        dialog.Filter = TextFilter;
        arguments[1] = SecondFilter;
        await Assert.That((bool)accept.Invoke(dialog, arguments)!).IsTrue();
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(dialog.FileName).IsEqualTo(PreviousName);
        await Assert.That(dialog.FilterIndex).IsEqualTo(SecondFilter);
        await Assert.That(() => Accept(dialog, [CandidateName], SecondFilter)).Throws<InvalidOperationException>();
    }

    /// <summary>Stream methods access real files and clean up partially opened multi-file results.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StreamsAndSaveProbesDoNotTruncateUntilOpenFile()
    {
        var directory = Directory.CreateTempSubdirectory("rpf-dialog-streams-");
        try
        {
            var first = Path.Combine(directory.FullName, "one.txt");
            var second = Path.Combine(directory.FullName, "two.txt");
            await File.WriteAllTextAsync(first, "original");
            await File.WriteAllTextAsync(second, "second");
            var open = new OpenFileDialog { Multiselect = true };
            await Assert.That(Accept(open, [first, second])).IsTrue();
            await using (var stream = open.OpenFile())
            {
                await Assert.That(stream.CanRead).IsTrue();
                await Assert.That(stream.CanWrite).IsFalse();
            }

            foreach (var stream in open.OpenFiles())
            {
                stream.Dispose();
            }

            await Assert.That(open.FileNames.Length).IsEqualTo(SecondFilter);
            var save = new SaveFileDialog();
            await Assert.That(Accept(save, [first], answer: false)).IsFalse();
            await Assert.That(Accept(save, [first])).IsTrue();
            await Assert.That(await File.ReadAllTextAsync(first)).IsEqualTo("original");
            VerifyReadOnlyProbe(save, first);
            await using (var stream = save.OpenFile())
            {
                await Assert.That(stream.Length).IsEqualTo(0);
                await Assert.That(stream.CanRead).IsTrue();
                await Assert.That(stream.CanWrite).IsTrue();
            }

            save.CreatePrompt = true;
            var created = Path.Combine(directory.FullName, "created.txt");
            await Assert.That(Accept(save, [created], answer: false)).IsFalse();
            await Assert.That(Accept(save, [created])).IsTrue();
            await Assert.That(File.Exists(created)).IsFalse();
            await Assert.That(Directory.GetFiles(directory.FullName, ".rpf-*").Length).IsEqualTo(0);
            save.CreateTestFile = false;
            save.CreatePrompt = false;
            save.OverwritePrompt = false;
            await Assert.That(Accept(save, [created])).IsTrue();
            save.CreateTestFile = true;
            save.CheckPathExists = false;
            await Assert.That(Accept(save, [Path.Combine(created, "not-a-directory", "file")])).IsFalse();
            open.ValidateNames = false;
            await Assert.That(Accept(open, [first, created])).IsTrue();
            await Assert.That(() => open.OpenFiles()).Throws<FileNotFoundException>();
            await using var exclusive = new FileStream(first, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Link dereferencing follows the configured option.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SymbolicLinksRespectDereferenceOption()
    {
        var directory = Directory.CreateTempSubdirectory("rpf-dialog-links-");
        try
        {
            var target = Path.Combine(directory.FullName, "target.txt");
            var link = Path.Combine(directory.FullName, "link.txt");
            await File.WriteAllTextAsync(target, "target");
            try
            {
                _ = File.CreateSymbolicLink(link, target);
            }
            catch (IOException exception) when (OperatingSystem.IsWindows() && exception.HResult == unchecked((int)0x80070522))
            {
                Skip.Test("Creating symbolic links requires a privilege that is unavailable on this Windows host.");
            }

            var dialog = new OpenFileDialog();
            await Assert.That(Accept(dialog, [link])).IsTrue();
            await Assert.That(dialog.FileName).IsEqualTo(target);
            dialog.DereferenceLinks = false;
            await Assert.That(Accept(dialog, [link])).IsTrue();
            await Assert.That(dialog.FileName).IsEqualTo(link);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Checks a real Linux permission denial without changing file contents.</summary>
    /// <param name="save">The save options.</param>
    /// <param name="first">The owned temporary file.</param>
    private static void VerifyReadOnlyProbe(SaveFileDialog save, string first)
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        File.SetUnixFileMode(first, UnixFileMode.UserRead);
        if (Accept(save, [first]))
        {
            throw new InvalidOperationException("A read-only destination passed the write probe.");
        }

        File.SetUnixFileMode(first, UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }

    /// <summary>Checks options shared by the open and save dialogs.</summary>
    /// <param name="dialog">The dialog under test.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyCommonDefaultsAndReset(FileDialog dialog)
    {
        await Assert.That(dialog.AddExtension).IsTrue();
        await Assert.That(dialog.CheckPathExists).IsTrue();
        await Assert.That(dialog.AddToRecent).IsTrue();
        await Assert.That(dialog.DereferenceLinks).IsTrue();
        await Assert.That(dialog.ValidateNames).IsTrue();
        await Assert.That(dialog.ShowHiddenItems).IsFalse();
        await Assert.That(dialog.RestoreDirectory).IsFalse();
        await Assert.That(dialog.ClientGuid).IsNull();
        await Assert.That(dialog.CustomPlaces!.Count).IsEqualTo(0);
        foreach (var property in new[] { "Title", "InitialDirectory", "DefaultDirectory", "RootDirectory", "FileName", "DefaultExt", "Filter" })
        {
            var member = dialog.GetType().GetProperty(property)!;
            await Assert.That((string)member.GetValue(dialog)!).IsEqualTo(string.Empty);
            member.SetValue(dialog, property == "Filter" ? TextFilter : "changed");
            await Assert.That((string)member.GetValue(dialog)!).IsNotEqualTo(string.Empty);
        }

        var originalPlaces = dialog.CustomPlaces;
        dialog.CustomPlaces = [new("/tmp")];
        dialog.AddExtension = false;
        dialog.CheckFileExists = true;
        dialog.CheckPathExists = false;
        dialog.AddToRecent = false;
        dialog.DereferenceLinks = false;
        dialog.ValidateNames = false;
        dialog.ShowHiddenItems = true;
        dialog.RestoreDirectory = true;
        dialog.ClientGuid = Guid.NewGuid();
        dialog.Tag = "retained";
        dialog.FilterIndex = SecondFilter;
        dialog.Reset();
        await Assert.That(dialog.FilterIndex).IsEqualTo(1);
        await Assert.That(dialog.FileName).IsEqualTo(string.Empty);
        await Assert.That(dialog.CustomPlaces).IsNotSameReferenceAs(originalPlaces);
        await Assert.That(dialog.Tag).IsEqualTo("retained");
        await Assert.That(dialog.Title).IsEqualTo(string.Empty);
        await Assert.That(dialog.InitialDirectory).IsEqualTo(string.Empty);
        await Assert.That(dialog.DefaultDirectory).IsEqualTo(string.Empty);
        await Assert.That(dialog.RootDirectory).IsEqualTo(string.Empty);
        dialog.CustomPlaces = null;
        await Assert.That(dialog.CustomPlaces).IsNull();
        dialog.Reset();
    }

    /// <summary>Captures the exception from an operation expected to fail.</summary>
    /// <param name="operation">The operation to invoke.</param>
    /// <returns>The thrown exception.</returns>
    private static Exception Capture(Action operation)
    {
        try
        {
            operation();
        }
        catch (Exception exception)
        {
            return exception;
        }

        throw new InvalidOperationException("The expected exception was not thrown.");
    }

    /// <summary>Invokes the selection transaction without substituting a public platform API.</summary>
    /// <param name="dialog">The configured dialog.</param>
    /// <param name="names">The tentative selection.</param>
    /// <param name="filter">The selected filter.</param>
    /// <param name="answer">The simulated confirmation result.</param>
    /// <param name="onConfirm">An optional observer for confirmation text.</param>
    /// <param name="onMessage">An optional observer for validation warnings.</param>
    /// <returns>Whether the selection was accepted.</returns>
    private static bool Accept(FileDialog dialog, string[] names, int filter = 1, bool answer = true, Action<string>? onConfirm = null, Action<string>? onMessage = null)
    {
        try
        {
            bool Confirm(string message)
            {
                onConfirm?.Invoke(message);
                return answer;
            }

            return (bool)typeof(FileDialog).GetMethod("TryAccept", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(
                dialog,
                [names, filter, (Func<string, bool>)Confirm, onMessage ?? (Action<string>)(static _ => { })])!;
        }
        catch (TargetInvocationException exception)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException!).Throw();
            throw;
        }
    }
}
