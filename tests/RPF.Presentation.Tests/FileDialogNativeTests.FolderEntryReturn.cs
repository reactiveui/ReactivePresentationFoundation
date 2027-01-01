// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks navigation from the GTK folder-name entry.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Runs the public GTK dialog through a real Return and subsequent Select.</summary>
    /// <param name="root">The existing initial folder.</param>
    /// <param name="child">The existing direct child folder.</param>
    /// <param name="validateNames">The validation setting for the chooser.</param>
    /// <param name="absolute">Whether the user enters a full path.</param>
    /// <param name="showHiddenItems">Whether to force hidden entries visible.</param>
    /// <returns>The input, navigation and final-selection observations.</returns>
    public static (bool Sent, bool Navigated, int EventsAtNavigation, bool? Result, int Events, string Actual) ObserveEntryReturn(
        string root,
        string child,
        bool validateNames,
        bool absolute,
        bool showHiddenItems)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = root, ValidateNames = validateNames, AddToRecent = false, ShowHiddenItems = showHiddenItems };
        var events = 0;
        dialog.FolderOk += (_, _) => events++;
        var prepared = false;
        var sent = false;
        var navigated = false;
        var eventsAtNavigation = -1;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (message || tick < SelectionTick)
            {
                return;
            }

            if (sent && CurrentFolder(window) == child)
            {
                navigated = true;
                eventsAtNavigation = events;
                ClickFolderSelect(window);
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (entry == 0 || sent || CurrentFolder(window) != root)
            {
                return;
            }

            if (!prepared)
            {
                _ = Call("SetEntryText", entry, absolute ? child : Path.GetFileName(child));
                NativeMethods.EscapeGrabFocus(entry);
                prepared = true;
                return;
            }

            sent = SendReturn(window);
        });
        return (sent, navigated, eventsAtNavigation, result, events, dialog.FolderName);
    }

    /// <summary>Return on an edited child navigates before the user accepts it.</summary>
    /// <param name="validateNames">The validation setting for the chooser.</param>
    /// <param name="absolute">Whether to type the full path or just its final component.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task NativeFolderEntryReturnNavigatesBeforeAcceptance(bool validateNames, bool absolute)
    {
        if (!EntryReturnEnabled())
        {
            Skip.Test("Requires an isolated X11 or nested Weston display and the focused native test flags.");
            return;
        }

        if (!EntryReturnHasIsolatedStorage())
        {
            Skip.Test("Set XDG_DATA_HOME and XDG_STATE_HOME to separate fresh rpf-dialog-test-* temporary directories.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-folder-return-");
        try
        {
            var child = Directory.CreateDirectory(Path.Combine(root.FullName, "child 日本語 100%")).FullName;
            var observed = ObserveEntryReturn(root.FullName, child, validateNames, absolute, showHiddenItems: false);
            await AssertEntryReturn(observed.Sent, observed.Navigated, observed.EventsAtNavigation, observed.Result, observed.Events, observed.Actual, child);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks that navigation precedes the later acceptance.</summary>
    /// <param name="sent">Whether Return was sent.</param>
    /// <param name="navigated">Whether the child became current.</param>
    /// <param name="eventsAtNavigation">The callback count before Select.</param>
    /// <param name="result">The dialog result.</param>
    /// <param name="events">The final callback count.</param>
    /// <param name="actual">The accepted folder.</param>
    /// <param name="expected">The requested child.</param>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task AssertEntryReturn(bool sent, bool navigated, int eventsAtNavigation, bool? result, int events, string actual, string expected)
    {
        await Assert.That(sent).IsTrue();
        await Assert.That(navigated).IsTrue();
        await Assert.That(eventsAtNavigation).IsEqualTo(0);
        await Assert.That(result).IsTrue();
        await Assert.That(events).IsEqualTo(1);
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>Checks the explicit opt-in and supported isolated keyboard environment.</summary>
    /// <returns>Whether the test may use the isolated native display.</returns>
    private static bool EntryReturnEnabled() => OperatingSystem.IsLinux() &&
        Environment.GetEnvironmentVariable("RPF_FILE_DIALOG_NATIVE_TESTS") == "1" &&
        Environment.GetEnvironmentVariable("RPF_FOLDER_ENTRY_RETURN_TESTS") == "1" &&
        (Environment.GetEnvironmentVariable("GDK_BACKEND") == "x11" ||
            (Environment.GetEnvironmentVariable("GDK_BACKEND") == "wayland" && Environment.GetEnvironmentVariable("RPF_NESTED_WESTON_PID") is not null));

    /// <summary>Checks the isolated recent-history directories for the focused test.</summary>
    /// <returns>Whether both directories are suitable for the test.</returns>
    private static bool EntryReturnHasIsolatedStorage()
    {
        var data = Environment.GetEnvironmentVariable(DataHomeVariable);
        var state = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
        return IsIsolatedRecentDirectory(data, Path.GetTempPath()) && GlibUsesRecentDirectory(data!) &&
            IsIsolatedRecentDirectory(state, Path.GetTempPath()) && !string.Equals(data, state, StringComparison.Ordinal);
    }
}
