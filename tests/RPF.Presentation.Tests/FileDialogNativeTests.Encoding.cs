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
    /// <summary>Checks a Unicode shortcut's label and target under the configured filename encoding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyCustomPlaceEncoding()
    {
        const string name = "é-lambda-λ %";
        var root = Directory.CreateTempSubdirectory("rpf-place-encoding-");
        var target = Directory.CreateDirectory(Path.Combine(root.FullName, name)).FullName;
        try
        {
            var dialog = new OpenFolderDialog { InitialDirectory = root.FullName, AddToRecent = false };
            dialog.CustomPlaces.Add(new(target));
            string? callback = null;
            var observation = new CustomPlaceEncodingObservation(target);
            dialog.FolderOk += (_, _) => callback = dialog.FolderName;
            var result = Drive(() => dialog.ShowDialog(), observation.Step);

            await Assert.That(result).IsTrue();
            await Assert.That(callback).IsEqualTo(target);
            await Assert.That(dialog.FolderName).IsEqualTo(target);
            await Assert.That(observation.Label).IsEqualTo(name);
        }
        finally
        {
            Directory.Delete(target);
            root.Delete();
        }
    }

    /// <summary>Finds and activates the isolated custom-place row.</summary>
    /// <param name="target">The expected absolute folder path.</param>
    private sealed class CustomPlaceEncodingObservation(string target)
    {
        /// <summary>Whether the shortcut row was activated.</summary>
        private bool _activated;

        /// <summary>Whether the folder was submitted.</summary>
        private bool _submitted;

        /// <summary>Gets the native row's displayed label.</summary>
        internal string? Label { get; private set; }

        /// <summary>Advances the native chooser when its controls are ready.</summary>
        /// <param name="window">The chooser window.</param>
        /// <param name="message">Whether the window is a message.</param>
        /// <param name="tick">The driver tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            var entry = FindFolderNameEntry(window);
            if (message || tick < SelectionTick || entry == 0 || NativeMethods.CustomPlaceSensitive(entry) == 0)
            {
                return;
            }

            if (_activated)
            {
                if (!_submitted && CurrentFolder(window) == target)
                {
                    _submitted = true;
                    ClickFolderSelect(window);
                }

                return;
            }

            var sidebar = FindPlaceWidget(window, NativeMethods.MixedSidebarType());
            var list = FindPlaceWidget(sidebar, NativeMethods.MixedListBoxType());
            if (list == 0)
            {
                return;
            }

            var rows = ReadMixedPlaceRows(list, [target]);
            if (rows.Count != 1)
            {
                return;
            }

            NativeMethods.MixedStringProperty(rows[0].Row, "label", out var value, 0);
            try
            {
                Label = Marshal.PtrToStringUTF8(value);
            }
            finally
            {
                _ = Call("Free", value);
            }

            _activated = true;
            NativeMethods.MixedSelectRow(list, rows[0].Row);
            NativeMethods.MixedActivateRow(list, "row-activated", rows[0].Row);
        }
    }
}
