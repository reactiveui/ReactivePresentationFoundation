// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks that forced visibility does not replace the GTK preference on hide.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFolderHiddenPreference()
    {
        ResetFocusedHiddenPreference();
        var root = Directory.CreateTempSubdirectory("rpf-folder-hidden-preference-");
        try
        {
            var selected = Directory.CreateDirectory(Path.Combine(root.FullName, "selected")).FullName;
            var falsePreference = ObserveForcedHiddenPreference(root.FullName, false, null);
            var truePreference = ObserveForcedHiddenPreference(root.FullName, true, null);
            var changedToTrue = ObserveForcedHiddenPreference(root.FullName, false, true);
            var changedToFalse = ObserveForcedHiddenPreference(root.FullName, true, false);
            var accepted = ObserveForcedHiddenAcceptance(root.FullName, selected);
            var openFile = ObserveForcedFileHiddenPreference(root.FullName, saving: false, initial: false, replacement: null);
            var saveFile = ObserveForcedFileHiddenPreference(root.FullName, saving: true, initial: true, replacement: false);
            var acceptedOpenFile = ObserveForcedFileHiddenPreference(root.FullName, saving: false, initial: false, replacement: null, accept: true);
            var acceptedSaveFile = ObserveForcedFileHiddenPreference(root.FullName, saving: true, initial: false, replacement: null, accept: true);

            await Assert.That(falsePreference.Visible).IsTrue();
            await Assert.That(falsePreference.Result).IsFalse();
            await Assert.That(falsePreference.Persisted).IsFalse();
            await Assert.That(truePreference.Visible).IsTrue();
            await Assert.That(truePreference.Result).IsFalse();
            await Assert.That(truePreference.Persisted).IsTrue();
            await Assert.That(changedToTrue.Visible).IsTrue();
            await Assert.That(changedToTrue.BeforeChange).IsFalse();
            await Assert.That(changedToTrue.Changed).IsTrue();
            await Assert.That(changedToTrue.Result).IsFalse();
            await Assert.That(changedToTrue.Persisted).IsTrue();
            await Assert.That(changedToFalse.Visible).IsTrue();
            await Assert.That(changedToFalse.BeforeChange).IsTrue();
            await Assert.That(changedToFalse.Changed).IsTrue();
            await Assert.That(changedToFalse.Result).IsFalse();
            await Assert.That(changedToFalse.Persisted).IsFalse();
            await Assert.That(accepted.Visible).IsTrue();
            await Assert.That(accepted.Committed).IsTrue();
            await Assert.That(accepted.WroteHistory).IsTrue();
            await Assert.That(accepted.PreferenceDuringWrite).IsFalse();
            await Assert.That(accepted.Persisted).IsFalse();
            await Assert.That(openFile.Visible).IsTrue();
            await Assert.That(openFile.Result).IsFalse();
            await Assert.That(openFile.Persisted).IsFalse();
            await Assert.That(saveFile.Visible).IsTrue();
            await Assert.That(saveFile.Result).IsFalse();
            await Assert.That(saveFile.Persisted).IsFalse();
            await Assert.That(acceptedOpenFile.Visible).IsTrue();
            await Assert.That(acceptedOpenFile.Result).IsTrue();
            await Assert.That(acceptedOpenFile.Persisted).IsFalse();
            await Assert.That(acceptedSaveFile.Visible).IsTrue();
            await Assert.That(acceptedSaveFile.Result).IsTrue();
            await Assert.That(acceptedSaveFile.Persisted).IsFalse();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Shows a file chooser while observing the shared hidden-files preference.</summary>
    /// <param name="root">The initial directory.</param>
    /// <param name="saving">Whether to show the save chooser.</param>
    /// <param name="initial">The initial preference.</param>
    /// <param name="replacement">An optional external change while the chooser is visible.</param>
    /// <param name="accept">Whether to accept a file instead of cancelling.</param>
    /// <returns>The chooser and preference observations.</returns>
    private static (bool Visible, bool? Result, bool Persisted) ObserveForcedFileHiddenPreference(string root, bool saving, bool initial, bool? replacement, bool accept = false)
    {
        var settings = CreateHiddenPreference(initial);
        try
        {
            CommonItemDialog dialog = saving ? new SaveFileDialog() : new OpenFileDialog();
            dialog.InitialDirectory = root;
            dialog.ShowHiddenItems = true;
            dialog.AddToRecent = false;
            dialog.ClientGuid = accept ? Guid.NewGuid() : null;
            var path = Path.Combine(root, saving ? "new-file.txt" : "existing-file.txt");
            if (accept && !saving)
            {
                File.WriteAllText(path, "test");
            }
            else if (accept)
            {
                ((SaveFileDialog)dialog).FileName = Path.GetFileName(path);
            }

            var visible = false;
            var changed = false;
            var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                if (message || tick < SelectionTick)
                {
                    return;
                }

                visible |= NativeMethods.HiddenChooserGet(window) != 0;
                if (!visible)
                {
                    return;
                }

                if (replacement.HasValue && !changed)
                {
                    changed = NativeMethods.HiddenSettingsSet(settings, HiddenSetting, replacement.Value ? 1 : 0) != 0;
                    return;
                }

                if (accept && !saving)
                {
                    _ = Call("SetFileName", window, path);
                }

                NativeMethods.Respond(window, accept ? Accept : Cancel);
            });
            return (visible, result, NativeMethods.HiddenSettingsGet(settings, HiddenSetting) != 0);
        }
        finally
        {
            NativeMethods.HiddenSettingsUnref(settings);
        }
    }

    /// <summary>Shows and cancels a forced chooser, optionally changing the preference externally.</summary>
    /// <param name="root">The initial directory.</param>
    /// <param name="initial">The initial preference.</param>
    /// <param name="replacement">An external preference change, if any.</param>
    /// <returns>The chooser and preference observations.</returns>
    private static (bool Visible, bool BeforeChange, bool Changed, bool? Result, bool Persisted) ObserveForcedHiddenPreference(string root, bool initial, bool? replacement)
    {
        var settings = CreateHiddenPreference(initial);
        try
        {
            var dialog = new OpenFolderDialog { InitialDirectory = root, ShowHiddenItems = true, AddToRecent = false };
            var visible = false;
            var beforeChange = false;
            var changed = false;
            var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                if (message || tick < SelectionTick)
                {
                    return;
                }

                if (!visible)
                {
                    visible = NativeMethods.HiddenChooserGet(window) != 0;
                    if (!visible)
                    {
                        return;
                    }

                    if (replacement.HasValue)
                    {
                        beforeChange = NativeMethods.HiddenSettingsGet(settings, HiddenSetting) != 0;
                        changed = NativeMethods.HiddenSettingsSet(settings, HiddenSetting, replacement.Value ? 1 : 0) != 0 &&
                            (NativeMethods.HiddenSettingsGet(settings, HiddenSetting) != 0) == replacement.Value;
                        return;
                    }
                }

                NativeMethods.Respond(window, Cancel);
            });
            return (visible, beforeChange, changed, result, NativeMethods.HiddenSettingsGet(settings, HiddenSetting) != 0);
        }
        finally
        {
            NativeMethods.HiddenSettingsUnref(settings);
        }
    }

    /// <summary>Reads the preference while an accepted chooser is hidden for its history write.</summary>
    /// <param name="root">The initial directory.</param>
    /// <param name="selected">The folder to select.</param>
    /// <returns>The chooser, history and preference observations.</returns>
    private static (bool Visible, bool Committed, bool WroteHistory, bool PreferenceDuringWrite, bool Persisted) ObserveForcedHiddenAcceptance(string root, string selected)
    {
        var settings = CreateHiddenPreference(false);
        try
        {
            var visible = false;
            var wroteHistory = false;
            var preferenceDuringWrite = true;
            var model = new OpenFolderDialog { InitialDirectory = root, ClientGuid = Guid.NewGuid(), ShowHiddenItems = true, AddToRecent = false };
            using var backend = CreateFolderHistoryBackend(
                model,
                (_, _) =>
                {
                    preferenceDuringWrite = NativeMethods.HiddenSettingsGet(settings, HiddenSetting) != 0;
                    wroteHistory = true;
                },
                owner: null);
            var committed = DriveFolderHistoryCommit(backend, selected, window => visible |= NativeMethods.HiddenChooserGet(window) != 0);
            return (visible, committed, wroteHistory, preferenceDuringWrite, NativeMethods.HiddenSettingsGet(settings, HiddenSetting) != 0);
        }
        finally
        {
            NativeMethods.HiddenSettingsUnref(settings);
        }
    }

    /// <summary>Initializes a settings object using the isolated memory backend.</summary>
    /// <param name="value">The initial preference.</param>
    /// <returns>The owned settings object.</returns>
    private static nint CreateHiddenPreference(bool value)
    {
        var settings = NativeMethods.HiddenSettingsNew("org.gtk.Settings.FileChooser");
        if (settings == 0)
        {
            throw new InvalidOperationException("Could not open isolated GTK chooser settings.");
        }

        if (NativeMethods.HiddenSettingsSet(settings, HiddenSetting, value ? 1 : 0) != 0)
        {
            return settings;
        }

        NativeMethods.HiddenSettingsUnref(settings);
        throw new InvalidOperationException("Could not initialize isolated GTK chooser settings.");
    }
}
