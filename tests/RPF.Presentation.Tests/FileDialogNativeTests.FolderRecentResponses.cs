// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The keyboard submission mode.</summary>
    private const string ReturnResponseMode = "return";

    /// <summary>Checks Select and Return using the isolated GTK recent database.</summary>
    /// <param name="dataDirectory">The isolated recent database directory.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyFolderRecentResponses(string dataDirectory)
    {
        var root = Directory.CreateTempSubdirectory("rpf-recent-responses-");
        try
        {
            var observations = new List<(string Path, string Mode, bool Enabled, bool Veto, bool? Result, string Selected, int Events, bool Sent)>();
            foreach (var mode in new[] { "select", ReturnResponseMode })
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
                await Assert.That(observation.Result).IsEqualTo(!observation.Veto);
                await Assert.That(observation.Events).IsEqualTo(1);
                if (!observation.Veto)
                {
                    await Assert.That(observation.Selected).IsEqualTo(observation.Path);
                }

                var expected = observation.Enabled && !observation.Veto ? "1" : null;
                await Assert.That(RecentApplicationCount(file, new Uri(observation.Path).AbsoluteUri)).IsEqualTo(expected);
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Submits a folder using a GTK button or keyboard.</summary>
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
        var sent = false;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (message || tick < SelectionTick)
            {
                return;
            }

            if (events != 0 && veto)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (entry == 0 || sent)
            {
                return;
            }

            if (!prepared)
            {
                if (mode == ReturnResponseMode)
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

            if (mode == ReturnResponseMode)
            {
                sent = SendReturn(window);
            }
            else
            {
                sent = true;
                ClickFolderSelect(window);
            }
        });
        return (result, dialog.FolderName, events, sent);
    }
}
