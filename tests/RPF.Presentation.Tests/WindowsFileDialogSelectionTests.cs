// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks the preparatory Windows Shell file-selection transaction.</summary>
public sealed class WindowsFileDialogSelectionTests
{
    /// <summary>The previous selected name.</summary>
    private const string PreviousName = "previous";

    /// <summary>The tentative selected name.</summary>
    private const string CandidateName = "candidate";

    /// <summary>The previous filter index.</summary>
    private const int PreviousIndex = 2;

    /// <summary>The filter index assigned during reentrant name retrieval.</summary>
    private const int ReentrantIndex = 3;

    /// <summary>The filter index assigned by a reentrant callback.</summary>
    private const int HandlerIndex = 9;

    /// <summary>The failing HRESULT returned by the synthetic Shell method.</summary>
    private const int Failure = unchecked((int)0x80004005);

    /// <summary>Result-reader failure retains reentrant selection changes before the acceptance transaction starts.</summary>
    /// <param name="save">Whether to exercise a save model.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FailedNameReadRetainsReentrantState(bool save)
    {
        FileDialog dialog = save ? new SaveFileDialog() : new OpenFileDialog();
        dialog.FileName = PreviousName;
        dialog.FilterIndex = PreviousIndex;
        var error = new IOException("result read failed");
        var filterReads = 0;
        var notifications = 0;
        dialog.FileOk += (_, _) => notifications++;
        var thrown = await Assert.That(() => Accept(
            dialog,
            () =>
            {
                dialog.FileName = CandidateName;
                dialog.FilterIndex = ReentrantIndex;
                throw error;
            },
            () => ++filterReads)).Throws<IOException>();

        await Assert.That(thrown).IsSameReferenceAs(error);
        await Assert.That(dialog.FileName).IsEqualTo(CandidateName);
        await Assert.That(dialog.FilterIndex).IsEqualTo(ReentrantIndex);
        await Assert.That(filterReads).IsEqualTo(0);
        await Assert.That(notifications).IsEqualTo(0);
    }

    /// <summary>A null Shell element fails configured extension processing and rolls the transaction back.</summary>
    /// <param name="save">Whether to use a save model.</param>
    /// <param name="filter">Whether extension candidates come from the filter.</param>
    /// <param name="nullIndex">The null element's position.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, 0)]
    [Arguments(false, false, 1)]
    [Arguments(false, false, 2)]
    [Arguments(false, true, 0)]
    [Arguments(false, true, 1)]
    [Arguments(false, true, 2)]
    [Arguments(true, false, 0)]
    [Arguments(true, true, 0)]
    public async Task NullNameWithExtensionsRestoresSelection(bool save, bool filter, int nullIndex)
    {
        FileDialog dialog = save ? new SaveFileDialog() : new OpenFileDialog();
        dialog.FileName = PreviousName;
        dialog.FilterIndex = PreviousIndex;
        dialog.CheckFileExists = false;
        dialog.DefaultExt = filter ? string.Empty : "txt";
        dialog.Filter = filter ? "Text|*.txt" : string.Empty;
        string?[] names = save ? [null] : ["first", "second", "third.bin"];
        names[nullIndex] = null;
        var notifications = 0;
        dialog.FileOk += (_, _) => notifications++;
        await Assert.That(() => Accept(dialog, () => names, static () => 1)).Throws<NullReferenceException>();
        await Assert.That(dialog.FileNames).IsEquivalentTo([PreviousName]);
        await Assert.That(dialog.FilterIndex).IsEqualTo(PreviousIndex);
        await Assert.That(notifications).IsEqualTo(0);
    }

    /// <summary>Shell names are processed without applying GTK path normalization.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AcceptedSelectionPublishesExtensionAndFilter()
    {
        var dialog = new OpenFileDialog { CheckFileExists = false, DefaultExt = "txt", FileName = PreviousName, FilterIndex = PreviousIndex };
        string? observed = null;
        var observedIndex = 0;
        dialog.FileOk += (_, _) =>
        {
            observed = dialog.FileName;
            observedIndex = dialog.FilterIndex;
        };

        var accepted = Accept(dialog, static () => ["relative"], static () => 1);
        await Assert.That(accepted).IsTrue();
        await Assert.That(observed).IsEqualTo("relative.txt");
        await Assert.That(observedIndex).IsEqualTo(1);
        await Assert.That(dialog.FileName).IsEqualTo("relative.txt");
    }

    /// <summary>A veto restores the previous name and the filter value sampled after reading names.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task VetoRestoresNamesAndReentrantFilterSnapshot()
    {
        var dialog = new OpenFileDialog { ValidateNames = false, FileName = PreviousName, FilterIndex = PreviousIndex };
        dialog.FileOk += (_, args) =>
        {
            dialog.FileName = "handler";
            dialog.FilterIndex = HandlerIndex;
            args.Cancel = true;
        };
        var accepted = Accept(
            dialog,
            () =>
            {
                dialog.FileName = "reentrant";
                dialog.FilterIndex = ReentrantIndex;
                return [CandidateName];
            },
            static () => 1);

        await Assert.That(accepted).IsFalse();
        await Assert.That(dialog.FileName).IsEqualTo(PreviousName);
        await Assert.That(dialog.FilterIndex).IsEqualTo(ReentrantIndex);
    }

    /// <summary>A failed index read restores the name and the last pre-read filter value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedIndexReadRestoresState()
    {
        var dialog = new OpenFileDialog { FileName = PreviousName, FilterIndex = PreviousIndex };
        var error = new IOException("filter read failed");
        var notifications = 0;
        dialog.FileOk += (_, _) => notifications++;
        var thrown = await Assert.That(() => Accept(
            dialog,
            () =>
            {
                dialog.FilterIndex = ReentrantIndex;
                return [CandidateName];
            },
            () =>
            {
                dialog.FilterIndex = HandlerIndex;
                throw error;
            })).Throws<IOException>();

        await Assert.That(thrown).IsSameReferenceAs(error);
        await Assert.That(dialog.FileName).IsEqualTo(PreviousName);
        await Assert.That(dialog.FilterIndex).IsEqualTo(ReentrantIndex);
        await Assert.That(notifications).IsEqualTo(0);
    }

    /// <summary>A handler exception propagates to the Shell callback after state rollback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingHandlerRestoresState()
    {
        var dialog = new SaveFileDialog { FileName = PreviousName, FilterIndex = PreviousIndex, ValidateNames = false };
        var error = new InvalidOperationException("handler failed");
        dialog.FileOk += (_, _) =>
        {
            dialog.FileName = "handler";
            dialog.FilterIndex = HandlerIndex;
            throw error;
        };
        var thrown = await Assert.That(() => Accept(dialog, static () => [CandidateName], static () => 1)).Throws<InvalidOperationException>();
        await Assert.That(thrown).IsSameReferenceAs(error);
        await Assert.That(dialog.FileName).IsEqualTo(PreviousName);
        await Assert.That(dialog.FilterIndex).IsEqualTo(PreviousIndex);
    }

    /// <summary>Disabling name validation bypasses extension and file checks but still raises FileOk.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisabledValidationPublishesRawSelection()
    {
        var dialog = new OpenFileDialog { ValidateNames = false, DefaultExt = "txt", CheckFileExists = true };
        var called = 0;
        dialog.FileOk += (_, _) => called++;
        var accepted = Accept(dialog, static () => ["missing"], static () => 1);
        await Assert.That(accepted).IsTrue();
        await Assert.That(dialog.FileName).IsEqualTo("missing");
        await Assert.That(called).IsEqualTo(1);
    }

    /// <summary>A missing file is rejected before FileOk and reports the selected name.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingFileWarnsAndRestoresState()
    {
        var directory = Directory.CreateTempSubdirectory("rpf-shell-missing-");
        try
        {
            var name = Path.Combine(directory.FullName, "missing.txt");
            var dialog = new OpenFileDialog { FileName = PreviousName, FilterIndex = PreviousIndex };
            var notifications = 0;
            var messages = new List<string>();
            dialog.FileOk += (_, _) => notifications++;
            var accepted = Accept(dialog, () => [name], static () => 1, message: messages.Add);
            await Assert.That(accepted).IsFalse();
            await Assert.That(notifications).IsEqualTo(0);
            await Assert.That(messages.Count).IsEqualTo(1);
            await Assert.That(messages[0].Contains(name, StringComparison.Ordinal)).IsTrue();
            await Assert.That(dialog.FileName).IsEqualTo(PreviousName);
            await Assert.That(dialog.FilterIndex).IsEqualTo(PreviousIndex);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>The Shell handles test-file creation; managed save processing only presents confirmation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SaveConfirmationDoesNotProbeOrCreateAFile()
    {
        var directory = Directory.CreateTempSubdirectory("rpf-shell-save-");
        try
        {
            var name = Path.Combine(directory.FullName, "missing-parent", "new.txt");
            var dialog = new SaveFileDialog { CreatePrompt = true, CreateTestFile = true };
            var prompts = new List<string>();
            var accepted = Accept(dialog, () => [name], static () => 1, text =>
            {
                prompts.Add(text);
                return true;
            });
            await Assert.That(accepted).IsTrue();
            await Assert.That(prompts.Count).IsEqualTo(1);
            await Assert.That(prompts[0].Contains(name, StringComparison.Ordinal)).IsTrue();
            await Assert.That(File.Exists(name)).IsFalse();
            await Assert.That(Directory.Exists(Path.GetDirectoryName(name))).IsFalse();
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Rejecting an overwrite keeps both the prior selection and existing file contents.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectingOverwriteRestoresPreviousSelection()
    {
        var directory = Directory.CreateTempSubdirectory("rpf-shell-overwrite-");
        try
        {
            var name = Path.Combine(directory.FullName, "existing.txt");
            await File.WriteAllTextAsync(name, "original");
            var dialog = new SaveFileDialog { FileName = PreviousName, FilterIndex = PreviousIndex };
            var notifications = 0;
            var prompts = 0;
            dialog.FileOk += (_, _) => notifications++;
            var accepted = Accept(dialog, () => [name], static () => 1, _ =>
            {
                prompts++;
                return false;
            });
            await Assert.That(accepted).IsFalse();
            await Assert.That(prompts).IsEqualTo(1);
            await Assert.That(notifications).IsEqualTo(0);
            await Assert.That(dialog.FileName).IsEqualTo(PreviousName);
            await Assert.That(dialog.FilterIndex).IsEqualTo(PreviousIndex);
            await Assert.That(await File.ReadAllTextAsync(name)).IsEqualTo("original");
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>The native filter index is converted without changing its bit pattern.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShellFilterIndexUsesUncheckedConversion()
    {
        var result = ReadFilterIndex(uint.MaxValue, 0);
        await Assert.That(result.Index).IsEqualTo(-1);
        await Assert.That(result.Error).IsNull();
        result = ReadFilterIndex(1, Failure);
        await Assert.That(result.Error?.HResult).IsEqualTo(Failure);
    }

    /// <summary>Invokes the nonpublic transaction without opening a chooser.</summary>
    /// <param name="dialog">The file-dialog model.</param>
    /// <param name="names">The Shell name reader.</param>
    /// <param name="index">The Shell filter reader.</param>
    /// <param name="confirm">The optional confirmation presenter.</param>
    /// <param name="message">The optional error presenter.</param>
    /// <returns>Whether the selection was accepted.</returns>
    private static bool Accept(FileDialog dialog, Func<string?[]> names, Func<int> index, Func<string, bool>? confirm = null, Action<string>? message = null)
    {
        var method = typeof(FileDialog).GetMethod("TryAcceptFromWindows", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var accept = method.CreateDelegate<Func<Func<string?[]>, Func<int>, Func<string, bool>, Action<string>, bool>>(dialog);
        return accept(names, index, confirm ?? (static _ => true), message ?? (static _ => { }));
    }

    /// <summary>Invokes the native filter-index reader against a fake COM interface.</summary>
    /// <param name="value">The index returned by the fake interface.</param>
    /// <param name="result">The HRESULT returned by the fake interface.</param>
    /// <returns>The index or the original failure.</returns>
    private static unsafe (int? Index, Exception? Error) ReadFilterIndex(uint value, int result)
    {
        const int IndexSlot = 6;
        Span<nint> slots = stackalloc nint[IndexSlot + 1];
        slots.Clear();
        slots[IndexSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint*, int>)&GetFileTypeIndex;
        fixed (nint* table = slots)
        {
            Span<nint> instance = [(nint)table, unchecked((nint)value), result];
            fixed (nint* pointer = instance)
            {
                var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.WindowsFolderDialog", throwOnError: true)!;
                try
                {
                    return ((int)type.GetMethod("ReadFileTypeIndex", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [(nint)pointer])!, null);
                }
                catch (TargetInvocationException exception)
                {
                    return (null, exception.InnerException);
                }
            }
        }
    }

    /// <summary>Returns the configured filter index and HRESULT.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="value">The index output.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int GetFileTypeIndex(nint instance, uint* value)
    {
        const int ResultField = 2;
        var fields = (nint*)instance;
        *value = unchecked((uint)fields[1]);
        return unchecked((int)fields[ResultField]);
    }
}
