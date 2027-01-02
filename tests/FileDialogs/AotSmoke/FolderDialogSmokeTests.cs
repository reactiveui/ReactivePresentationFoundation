// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.FileDialogs.AotSmoke;

/// <summary>Exercises the real GTK folder chooser in a Native AOT process.</summary>
public sealed class FolderDialogSmokeTests
{
    /// <summary>GTK automation cadence in milliseconds.</summary>
    private const int TickMilliseconds = 50;

    /// <summary>Number of ticks allowed for GTK selection.</summary>
    private const int MaximumTicks = 200;

    /// <summary>Tick after which selection can begin.</summary>
    private const int SelectionTick = 4;

    /// <summary>GTK cancel response.</summary>
    private const int Cancel = -6;

    /// <summary>Independent watchdog in seconds.</summary>
    private const int WatchdogSeconds = 20;

    /// <summary>The expected callbacks after one veto and one acceptance.</summary>
    private const int AcceptanceCallbacks = 2;

    /// <summary>Vetoes and then accepts an existing folder, observing both FolderOk calls.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task VetoesThenAcceptsFolderWithNativeAot()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FILE_DIALOG_NATIVE_TESTS") != "1")
        {
            Skip.Test("Requires Linux, a display, and RPF_FILE_DIALOG_NATIVE_TESTS=1.");
            return;
        }

        await Assert.That(RuntimeFeature.IsDynamicCodeSupported).IsFalse();
        var data = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        var state = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
        await Assert.That(IsFreshDirectory(data)).IsTrue();
        await Assert.That(IsFreshDirectory(state)).IsTrue();
        await Assert.That(string.Equals(data, state, StringComparison.Ordinal)).IsFalse();
        await Assert.That(Path.TrimEndingDirectorySeparator(Marshal.PtrToStringUTF8(NativeMethods.UserDataDirectory())!)).IsEqualTo(Path.TrimEndingDirectorySeparator(data!));

        var root = Directory.CreateTempSubdirectory("rpf-aot-folder-");
        var selected = Directory.CreateDirectory(Path.Combine(root.FullName, "selected 日本語 100%")).FullName;
        var loop = Path.Combine(root.FullName, "loop");
        _ = Directory.CreateSymbolicLink(loop, loop);
        Exception? failure = null;
        bool? result = null;
        string? observed = null;
        string? firstObserved = null;
        string? returned = null;
        var count = 0;
        var thread = new Thread(() =>
        {
            try
            {
                (result, count, firstObserved, observed, returned) = RunDialog(root.FullName, selected);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        thread.Start();
        var completed = thread.Join(TimeSpan.FromSeconds(WatchdogSeconds));
        if (completed)
        {
            root.Delete(recursive: true);
        }

        await Assert.That(completed).IsTrue();
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }

        await Assert.That(result == true).IsTrue();
        await Assert.That(count).IsEqualTo(AcceptanceCallbacks);
        await Assert.That(firstObserved).IsEqualTo(selected);
        await Assert.That(observed).IsEqualTo(selected);
        await Assert.That(returned).IsEqualTo(selected);
    }

    /// <summary>Runs the chooser and the automation timer on the same thread.</summary>
    /// <param name="root">Initial directory.</param>
    /// <param name="selected">Folder to select.</param>
    /// <returns>Dialog observations.</returns>
    private static (bool? Result, int Count, string? FirstObserved, string? Observed, string Returned) RunDialog(string root, string selected)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = selected, RootDirectory = root, AddToRecent = false };
        var count = 0;
        string? observed = null;
        string? firstObserved = null;
        dialog.FolderOk += (_, args) =>
        {
            count++;
            observed = dialog.FolderName;
            if (count != 1)
            {
                return;
            }

            firstObserved = observed;
            args.Cancel = true;
        };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        var ticks = 0;
        var prepared = false;
        timer.Tick += (_, _) =>
        {
            ticks++;
            var window = FindChooser(out var chooser);
            if (window == 0)
            {
                return;
            }

            if (ticks > MaximumTicks)
            {
                NativeMethods.Respond(window, Cancel);
            }
            else if (ticks >= SelectionTick && !prepared)
            {
                prepared = NativeMethods.SetFileName(chooser, selected) != 0;
            }
            else if (prepared && HasSelection(chooser, selected))
            {
                var button = NativeMethods.ResponseButton(window, 1);
                if (button != 0 && NativeMethods.Sensitive(button) != 0)
                {
                    NativeMethods.Click(button);
                }
            }
        };
        try
        {
            timer.Start();
            var result = dialog.ShowDialog();
            return (result, count, firstObserved, observed, dialog.FolderName);
        }
        finally
        {
            timer.Stop();
        }
    }

    /// <summary>Checks a fresh non-link directory under the temporary root.</summary>
    /// <param name="path">Proposed directory.</param>
    /// <returns>Whether it is safe for this process.</returns>
    private static bool IsFreshDirectory(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        try
        {
            if (!IsCanonicalPath(path))
            {
                return false;
            }

            var directory = new DirectoryInfo(path);
            if (!directory.Exists || directory.LinkTarget is not null)
            {
                return false;
            }

            using var entries = directory.EnumerateFileSystemInfos().GetEnumerator();
            return !entries.MoveNext();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    /// <summary>Checks the path spelling and its direct temporary parent.</summary>
    /// <param name="path">Proposed directory.</param>
    /// <returns>Whether the path is canonical.</returns>
    private static bool IsCanonicalPath(string path)
    {
        var canonical = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        var temporaryRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath()));
        return Path.IsPathFullyQualified(path) &&
            string.Equals(Path.TrimEndingDirectorySeparator(path), canonical, StringComparison.Ordinal) &&
            string.Equals(Path.GetDirectoryName(canonical), temporaryRoot, StringComparison.Ordinal) &&
            Path.GetFileName(canonical).StartsWith("rpf-dialog-test-", StringComparison.Ordinal);
    }

    /// <summary>Finds the visible GTK chooser.</summary>
    /// <param name="chooser">The borrowed file chooser embedded in the top-level dialog.</param>
    /// <returns>The borrowed window or zero.</returns>
    private static nint FindChooser(out nint chooser)
    {
        chooser = 0;
        var list = NativeMethods.Windows();
        try
        {
            for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var window = Marshal.ReadIntPtr(node);
                if (NativeMethods.Visible(window) == 0 || NativeMethods.IsInstance(window, NativeMethods.DialogType()) == 0)
                {
                    continue;
                }

                chooser = FindContentChooser(window);
                if (chooser != 0)
                {
                    return window;
                }
            }

            return 0;
        }
        finally
        {
            NativeMethods.FreeWindows(list);
        }
    }

    /// <summary>Locates the chooser packed into the dialog content box.</summary>
    /// <param name="window">The top-level GTK dialog.</param>
    /// <returns>The embedded chooser or zero.</returns>
    private static nint FindContentChooser(nint window)
    {
        var children = NativeMethods.Children(NativeMethods.Content(window));
        try
        {
            for (var node = children; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var child = Marshal.ReadIntPtr(node);
                if (NativeMethods.IsInstance(child, NativeMethods.ChooserType()) != 0 && NativeMethods.Sensitive(child) != 0)
                {
                    return child;
                }
            }

            return 0;
        }
        finally
        {
            NativeMethods.FreeWindows(children);
        }
    }

    /// <summary>Reads and frees the GTK selection list.</summary>
    /// <param name="chooser">The chooser.</param>
    /// <param name="expected">The expected filename.</param>
    /// <returns>Whether the expected path is selected.</returns>
    private static bool HasSelection(nint chooser, string expected)
    {
        var list = NativeMethods.GetFileNames(chooser);
        var found = false;
        for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
        {
            var value = Marshal.ReadIntPtr(node);
            found |= string.Equals(Marshal.PtrToStringUTF8(value), expected, StringComparison.Ordinal);
            NativeMethods.Free(value);
        }

        NativeMethods.FreeList(list);
        return found;
    }
}
