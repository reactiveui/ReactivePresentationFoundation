// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The keyboard submission mode.</summary>
    private const string ReturnResponseMode = "return";

    /// <summary>The native location-entry submission mode.</summary>
    private const string RecentLocationResponseMode = "location";

    /// <summary>The cancellation submission mode.</summary>
    private const string RecentCancelResponseMode = "cancel";

    /// <summary>Checks tested button, keyboard, synthetic response and cancellation routes against isolated history.</summary>
    /// <param name="dataDirectory">The isolated recent database directory.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyFolderRecentResponses(string dataDirectory)
    {
        var root = Directory.CreateTempSubdirectory("rpf-recent-responses-");
        try
        {
            var observations = new List<(string Path, string Mode, bool Enabled, bool Veto, bool? Result, string Selected, int Events, bool Sent)>();
            foreach (var mode in new[] { "select", ReturnResponseMode, RecentLocationResponseMode, "stock", "activate", RecentCancelResponseMode })
            {
                foreach (var option in new[] { (Enabled: true, Veto: false), (Enabled: false, Veto: false), (Enabled: true, Veto: true) })
                {
                    var path = Directory.CreateDirectory(Path.Combine(root.FullName, $"{mode}-{option.Enabled}-{option.Veto}")).FullName;
                    var result = ExerciseRecentResponse(root.FullName, path, mode, option.Enabled, option.Veto);
                    observations.Add((path, mode, option.Enabled, option.Veto, result.Result, result.Selected, result.Events, result.Sent));
                }
            }

            var file = Path.Combine(dataDirectory, "recently-used.xbel");
            var manager = NativeMethods.DefaultRecentManager();
            _ = WaitForRecentItem(manager, new Uri(Path.Combine(root.FullName, "unselected")).AbsoluteUri, expectItem: false);
            _ = ObservePersistedBookmarks(file);
            foreach (var observation in observations)
            {
                await Assert.That(observation.Sent).IsTrue();
                var accepts = !observation.Veto && observation.Mode != RecentCancelResponseMode;
                await Assert.That(observation.Result).IsEqualTo(accepts);
                await Assert.That(observation.Events).IsEqualTo(observation.Mode == RecentCancelResponseMode ? 0 : 1);
                if (accepts)
                {
                    await Assert.That(observation.Selected).IsEqualTo(observation.Path);
                }

                var expected = observation.Enabled && accepts ? "1" : null;
                await Assert.That(RecentApplicationCount(file, new Uri(observation.Path).AbsoluteUri)).IsEqualTo(expected);
                if (observation.Mode == RecentLocationResponseMode)
                {
                    await Assert.That(RecentApplicationCount(file, new Uri($"{observation.Path}-prior").AbsoluteUri)).IsNull();
                }
            }

            await Assert.That(RecentApplicationCount(file, new Uri(root.FullName).AbsoluteUri)).IsNull();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Submits or cancels a folder through the native GTK response routes.</summary>
    /// <param name="root">The initial chooser folder.</param>
    /// <param name="path">The folder to accept.</param>
    /// <param name="mode">The submission mechanism.</param>
    /// <param name="enabled">Whether RPF records the accepted selection.</param>
    /// <param name="veto">Whether the application vetoes acceptance.</param>
    /// <returns>The dialog result and submission observations.</returns>
    private static (bool? Result, string Selected, int Events, bool Sent) ExerciseRecentResponse(string root, string path, string mode, bool enabled, bool veto)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = root, AddToRecent = enabled };
        var events = 0;
        dialog.FolderOk += (_, args) =>
        {
            events++;
            args.Cancel = veto;
        };
        var prepared = false;
        var previous = mode == RecentLocationResponseMode ? Directory.CreateDirectory($"{path}-prior").FullName : null;
        var previousSelected = previous is null;
        var sent = false;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (message || tick < SelectionTick)
            {
                return;
            }

            if (CompleteRecentResponse(window, path, mode, sent, veto, events))
            {
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (entry == 0 || sent)
            {
                return;
            }

            if (!prepared)
            {
                if (!previousSelected)
                {
                    _ = Call(SetFileNameMethod, window, previous!);
                    previousSelected = SelectedNames(window).Contains(previous!, StringComparer.Ordinal);
                    return;
                }

                if (mode == RecentLocationResponseMode)
                {
                    NativeMethods.RecentLocationPopup(FileChooser(window), "location-popup", path);
                    prepared = true;
                }
                else if (mode == ReturnResponseMode)
                {
                    _ = Call("SetEntryText", entry, Path.GetFileName(path));
                    NativeMethods.EscapeGrabFocus(entry);
                    prepared = true;
                }
                else
                {
                    _ = Call("SetFileName", window, path);
                    prepared = SelectedNames(window).Contains(path, StringComparer.Ordinal);
                }

                return;
            }

            sent = SendRecentResponse(window, mode);
        });
        return (result, dialog.FolderName, events, sent);
    }

    /// <summary>Completes a veto or a navigation started by Return.</summary>
    /// <param name="window">The composed chooser.</param>
    /// <param name="path">The folder to accept.</param>
    /// <param name="mode">The submission mechanism.</param>
    /// <param name="sent">Whether submission was sent.</param>
    /// <param name="veto">Whether acceptance is vetoed.</param>
    /// <param name="events">The acceptance event count.</param>
    /// <returns>Whether the current tick was handled.</returns>
    private static bool CompleteRecentResponse(nint window, string path, string mode, bool sent, bool veto, int events)
    {
        if (events != 0 && veto)
        {
            NativeMethods.Respond(window, Cancel);
            return true;
        }

        if (!sent || mode != ReturnResponseMode || CurrentFolder(window) != path)
        {
            return false;
        }

        ClickFolderSelect(window);
        return true;
    }

    /// <summary>Delivers the requested native submission route.</summary>
    /// <param name="window">The composed dialog.</param>
    /// <param name="mode">The submission route.</param>
    /// <returns>Whether input was sent.</returns>
    private static bool SendRecentResponse(nint window, string mode)
    {
        if (mode is ReturnResponseMode or RecentLocationResponseMode)
        {
            return SendReturn(window);
        }

        if (mode == "stock")
        {
            NativeMethods.Respond(window, Accept);
            return true;
        }

        if (mode == "activate")
        {
            NativeMethods.HiddenEmitAction(FileChooser(window), "file-activated");
            return true;
        }

        if (mode == RecentCancelResponseMode)
        {
            NativeMethods.Respond(window, Cancel);
            return true;
        }

        ClickFolderSelect(window);
        return true;
    }

    /// <summary>Declares GTK location-entry automation operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Opens the chooser's own location entry with a requested path.</summary>
        /// <param name="chooser">The embedded chooser.</param>
        /// <param name="signal">The location-popup action signal.</param>
        /// <param name="path">The entered path.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_signal_emit_by_name", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial void RecentLocationPopup(nint chooser, string signal, string path);
    }
}
