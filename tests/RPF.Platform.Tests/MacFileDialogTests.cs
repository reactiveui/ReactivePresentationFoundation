// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Checks the file panel mappings without loading AppKit.</summary>
public sealed class MacFileDialogTests
{
    /// <summary>Preserves filter order and treats a wildcard in any position as unrestricted.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParsesPatternsAndMapsMenuResults()
    {
        const int FilterCount = 4;
        const int Second = 2;
        const int Original = 7;
        var filters = MacFileFilter.Parse("Images|*.jpg; *.png|All|*.*|All|*.txt;*.*|Other|data?.csv");
        await Assert.That(filters.Length).IsEqualTo(FilterCount);
        await Assert.That(filters[0].Label).IsEqualTo("Images");
        await Assert.That(filters[0].Extensions.Length).IsEqualTo(Second);
        await Assert.That(filters[0].Extensions[0]).IsEqualTo("jpg");
        await Assert.That(filters[0].Extensions[1]).IsEqualTo("png");
        await Assert.That(filters[1].Extensions).IsEmpty();
        await Assert.That(filters[2].Extensions).IsEmpty();
        await Assert.That(filters[3].Extensions).IsEmpty();
        await Assert.That(MacFileFilter.Parse(string.Empty)).IsEmpty();
        await Assert.That(MacFileFilter.ResultIndex(1, 1)).IsEqualTo(Second);
        await Assert.That(MacFileFilter.ResultIndex(-1, Original)).IsEqualTo(Original);
    }

    /// <summary>Prevents native suffix insertion from overriding managed extension rules.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SaveExtensionPolicyRespectsValidationAndDefault()
    {
        var filter = MacFileFilter.Parse("Notes|*.txt;*.md")[0];
        var save = new SaveFileDialog { DefaultExt = ".md" };
        await Assert.That(filter.AllowedExtensions(save)).IsEmpty();
        save.DefaultExt = ".txt";
        await Assert.That(filter.AllowedExtensions(save)).IsEqualTo(filter.Extensions);
        save.AddExtension = false;
        await Assert.That(filter.AllowedExtensions(save)).IsEmpty();
        save.AddExtension = true;
        save.ValidateNames = false;
        await Assert.That(filter.AllowedExtensions(save)).IsEmpty();
        save.ValidateNames = true;
        save.CheckFileExists = true;
        await Assert.That(filter.AllowedExtensions(save)).IsEmpty();
        await Assert.That(filter.AllowedExtensions(new OpenFileDialog { AddExtension = false })).IsEqualTo(filter.Extensions);
    }

    /// <summary>An absolute file name takes priority over initial and fallback folders.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResolvesStartupDirectory()
    {
        var current = Environment.CurrentDirectory;
        var parent = Path.GetDirectoryName(current)!;
        var dialog = new OpenFileDialog { InitialDirectory = current, DefaultDirectory = parent, FileName = "note" };
        await Assert.That(MacFileFilter.StartDirectory(dialog)).IsEqualTo(current);
        dialog.FileName = Path.Combine(parent, "note");
        await Assert.That(MacFileFilter.StartDirectory(dialog)).IsEqualTo(parent);
        dialog.FileName = string.Empty;
        dialog.InitialDirectory = Path.Combine(current, Guid.NewGuid().ToString());
        await Assert.That(MacFileFilter.StartDirectory(dialog)).IsEqualTo(parent);
        dialog.DefaultDirectory = string.Empty;
        await Assert.That(MacFileFilter.StartDirectory(dialog)).IsNull();
    }

    /// <summary>FileOk sees all tentative values, and a veto or exception restores all three.</summary>
    /// <param name="fail">Whether to throw instead of vetoing.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RestoresSelection(bool fail)
    {
        const int SecondFilter = 2;
        var dialog = new OpenFileDialog { FileName = "previous", ShowReadOnly = true, ValidateNames = false, Multiselect = true };
        var observed = false;
        dialog.FileOk += (_, args) =>
        {
            observed = dialog.ReadOnlyChecked && dialog.FilterIndex == SecondFilter && dialog.SafeFileNames[1] == "second";
            if (fail)
            {
                throw new InvalidOperationException();
            }

            args.Cancel = true;
        };
        var close = AcceptPlatformSelection(dialog, ["first", "second"], SecondFilter, true, static _ => false, static _ => { });
        await Assert.That(close).IsEqualTo(fail);
        await Assert.That(observed).IsTrue();
        await Assert.That(dialog.FileName).IsEqualTo("previous");
        await Assert.That(dialog.ReadOnlyChecked).IsFalse();
        await Assert.That(dialog.FilterIndex).IsEqualTo(1);
    }

    /// <summary>Checks prompts against the final path and validates missing paths before FileOk.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PreparesSaveResult()
    {
        var dialog = new SaveFileDialog { Filter = "Text|*.txt;*.md", CreatePrompt = true, CreateTestFile = false, DefaultExt = ".log" };
        var name = Path.Combine(Environment.CurrentDirectory, Guid.NewGuid().ToString("N"));
        var prompts = 0;
        var warnings = 0;
        bool Submit(string path, bool answer) => AcceptPlatformSelection(
            dialog,
            [path],
            1,
            null,
            _ =>
            {
                prompts++;
                return answer;
            },
            _ => warnings++);
        await Assert.That(Submit(name, false)).IsFalse();
        await Assert.That(dialog.FileName).IsEmpty();
        await Assert.That(Submit(name, true)).IsTrue();
        await Assert.That(dialog.FileName).IsEqualTo($"{name}.log");
        dialog.DefaultExt = string.Empty;
        await Assert.That(Submit(name, true)).IsTrue();
        await Assert.That(dialog.FileName).IsEqualTo($"{name}.txt");
        await Assert.That(Submit(Path.Combine(name, "missing"), true)).IsFalse();
        dialog.CheckFileExists = true;
        await Assert.That(Submit(name, true)).IsFalse();
        await Assert.That(Submit(typeof(FileDialog).Assembly.Location, false)).IsFalse();
        const int ExpectedPrompts = 4;
        const int ExpectedWarnings = 2;
        await Assert.That(prompts).IsEqualTo(ExpectedPrompts);
        await Assert.That(warnings).IsEqualTo(ExpectedWarnings);
    }

    /// <summary>Invokes the same managed callback supplied to the native service.</summary>
    /// <param name="dialog">The model.</param>
    /// <param name="names">The selected paths.</param>
    /// <param name="index">The active filter.</param>
    /// <param name="readOnly">The checkbox state.</param>
    /// <param name="confirm">The confirmation handler.</param>
    /// <param name="message">The warning handler.</param>
    /// <returns>Whether to close the panel.</returns>
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "AcceptPlatformSelection")]
    private static extern bool AcceptPlatformSelection(FileDialog dialog, string[] names, int index, bool? readOnly, Func<string, bool> confirm, Action<string> message);
}
