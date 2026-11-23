// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The hidden file used by the open chooser.</summary>
    private const string ExistingHiddenFileName = ".existing-file.txt";

    /// <summary>Identifies the ordered chooser and preference operations in the round-trip probe.</summary>
    private enum HiddenRoundTripStage
    {
        /// <summary>Turn chooser visibility off.</summary>
        FirstToggle,
        /// <summary>Turn chooser visibility back on.</summary>
        SecondToggle,
        /// <summary>Set the shared preference to true.</summary>
        ExternalTrue,
        /// <summary>Set the shared preference to false.</summary>
        ExternalFalse,
        /// <summary>Wait until the last external value is visible.</summary>
        Complete,
        /// <summary>Cancel the chooser.</summary>
        Cancelled,
    }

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
            var accepted = RunOnGtkWorker(() => ObserveForcedHiddenAcceptance(root.FullName, selected));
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
            await Assert.That(acceptedOpenFile.Selected).IsEqualTo(Path.Combine(root.FullName, ExistingHiddenFileName));
            await Assert.That(acceptedOpenFile.Persisted).IsFalse();
            await Assert.That(acceptedSaveFile.Visible).IsTrue();
            await Assert.That(acceptedSaveFile.Result).IsTrue();
            await Assert.That(acceptedSaveFile.Selected).IsEqualTo(Path.Combine(root.FullName, ".new-file.txt"));
            await Assert.That(acceptedSaveFile.Persisted).IsFalse();
            await VerifyHiddenFileRetry(root.FullName);
            await VerifyHiddenUserChoice(root.FullName);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks whether a chooser action preserves a user's hidden-files choice.</summary>
    /// <param name="root">The temporary directory.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyHiddenUserChoice(string root)
    {
        var ordinary = ObserveHiddenUserChoice(root, static () => new OpenFolderDialog(), forced: false, initial: true, toggleTwice: false);
        var forced = ObserveHiddenUserChoice(root, static () => new OpenFolderDialog(), forced: true, initial: true, toggleTwice: false);
        var forcedTwice = ObserveHiddenUserChoice(root, static () => new OpenFolderDialog(), forced: true, initial: false, toggleTwice: true);
        var open = ObserveHiddenUserChoice(root, static () => new OpenFileDialog(), forced: true, initial: true, toggleTwice: false);
        var save = ObserveHiddenUserChoice(root, static () => new SaveFileDialog(), forced: true, initial: true, toggleTwice: false);
        var repeated = ObserveRepeatedHiddenVisibility(root);
        var external = ObserveHiddenChoiceAndExternalChange(root, static () => new OpenFolderDialog(), externalFirst: false);
        var userLast = ObserveHiddenChoiceAndExternalChange(root, static () => new OpenFolderDialog(), externalFirst: true);
        var openExternal = ObserveHiddenChoiceAndExternalChange(root, static () => new OpenFileDialog(), externalFirst: false);
        var saveExternal = ObserveHiddenChoiceAndExternalChange(root, static () => new SaveFileDialog(), externalFirst: false);
        var roundTrip = ObserveHiddenPreferenceRoundTrip(root);
        await Assert.That(ordinary.Toggled).IsTrue();
        await Assert.That(ordinary.Persisted).IsFalse();
        await Assert.That(forced.Toggled).IsTrue();
        await Assert.That(forced.Persisted).IsFalse();
        await Assert.That(forcedTwice.Toggled).IsTrue();
        await Assert.That(forcedTwice.Persisted).IsTrue();
        await Assert.That(open.Toggled).IsTrue();
        await Assert.That(open.Persisted).IsFalse();
        await Assert.That(save.Toggled).IsTrue();
        await Assert.That(save.Persisted).IsFalse();
        await Assert.That(repeated).IsFalse();
        await Assert.That(external.Toggled).IsTrue();
        await Assert.That(external.Changed).IsTrue();
        await Assert.That(external.Persisted).IsTrue();
        await Assert.That(userLast.Toggled && userLast.Changed).IsTrue();
        await Assert.That(userLast.Persisted).IsFalse();
        await Assert.That(openExternal.Toggled && openExternal.Changed && openExternal.Persisted).IsTrue();
        await Assert.That(saveExternal.Toggled && saveExternal.Changed && saveExternal.Persisted).IsTrue();
        await Assert.That(roundTrip.Completed).IsTrue();
        await Assert.That(roundTrip.Persisted).IsFalse();
        await VerifyHiddenObserverEdges(root);
    }

    /// <summary>Observes two external changes returning to the preference captured at the last chooser toggle.</summary>
    /// <param name="root">The initial directory.</param>
    /// <returns>Whether all changes completed and the final preference.</returns>
    private static (bool Completed, bool Persisted) ObserveHiddenPreferenceRoundTrip(string root)
    {
        var settings = CreateHiddenPreference(false);
        try
        {
            var dialog = new OpenFolderDialog { InitialDirectory = root, ShowHiddenItems = true, AddToRecent = false };
            var stage = HiddenRoundTripStage.FirstToggle;
            _ = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                if (message || tick < SelectionTick)
                {
                    return;
                }

                if (stage == HiddenRoundTripStage.FirstToggle && NativeMethods.HiddenChooserGet(window) != 0)
                {
                    ToggleHiddenAction(window);
                    stage = HiddenRoundTripStage.SecondToggle;
                }
                else if (stage == HiddenRoundTripStage.SecondToggle && NativeMethods.HiddenChooserGet(window) == 0)
                {
                    ToggleHiddenAction(window);
                    stage = HiddenRoundTripStage.ExternalTrue;
                }
                else if (stage == HiddenRoundTripStage.ExternalTrue && NativeMethods.HiddenChooserGet(window) != 0 &&
                    NativeMethods.HiddenSettingsSet(settings, HiddenSetting, 1) != 0)
                {
                    stage = HiddenRoundTripStage.ExternalFalse;
                }
                else if (stage == HiddenRoundTripStage.ExternalFalse && NativeMethods.HiddenSettingsGet(settings, HiddenSetting) != 0 &&
                    NativeMethods.HiddenSettingsSet(settings, HiddenSetting, 0) != 0)
                {
                    stage = HiddenRoundTripStage.Complete;
                }
                else if (stage == HiddenRoundTripStage.Complete && NativeMethods.HiddenSettingsGet(settings, HiddenSetting) == 0)
                {
                    stage = HiddenRoundTripStage.Cancelled;
                    NativeMethods.Respond(window, Cancel);
                }
            });
            return (stage == HiddenRoundTripStage.Cancelled, NativeMethods.HiddenSettingsGet(settings, HiddenSetting) != 0);
        }
        finally
        {
            NativeMethods.HiddenSettingsUnref(settings);
        }
    }

    /// <summary>Observes ordered external preference and chooser visibility changes.</summary>
    /// <param name="root">The initial directory.</param>
    /// <param name="createDialog">Creates the item dialog.</param>
    /// <param name="externalFirst">Whether to change the shared preference before the chooser.</param>
    /// <returns>The observed chooser action, external write and final preference.</returns>
    private static (bool Toggled, bool Changed, bool Persisted) ObserveHiddenChoiceAndExternalChange(string root, Func<CommonItemDialog> createDialog, bool externalFirst)
    {
        var settings = CreateHiddenPreference(false);
        try
        {
            var dialog = createDialog();
            dialog.InitialDirectory = root;
            dialog.ShowHiddenItems = true;
            dialog.AddToRecent = false;
            var requested = false;
            var toggled = false;
            var changed = false;
            _ = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                if (message || tick < SelectionTick)
                {
                    return;
                }

                if (externalFirst && !changed)
                {
                    changed = NativeMethods.HiddenSettingsSet(settings, HiddenSetting, 1) != 0;
                }
                else if (!requested && NativeMethods.HiddenChooserGet(window) != 0)
                {
                    ToggleHiddenAction(window);
                    requested = true;
                }
                else if (requested && !toggled && NativeMethods.HiddenChooserGet(window) == 0)
                {
                    toggled = true;
                    if (!externalFirst)
                    {
                        changed = NativeMethods.HiddenSettingsSet(settings, HiddenSetting, 1) != 0;
                    }
                }
                else if (toggled && changed)
                {
                    NativeMethods.Respond(window, Cancel);
                }
            });
            return (toggled, changed, NativeMethods.HiddenSettingsGet(settings, HiddenSetting) != 0);
        }
        finally
        {
            NativeMethods.HiddenSettingsUnref(settings);
        }
    }

    /// <summary>Repeats the already forced visibility without making a different user choice.</summary>
    /// <param name="root">The initial directory.</param>
    /// <returns>The persisted hidden-file preference.</returns>
    private static bool ObserveRepeatedHiddenVisibility(string root)
    {
        var settings = CreateHiddenPreference(false);
        try
        {
            var dialog = new OpenFolderDialog { InitialDirectory = root, ShowHiddenItems = true, AddToRecent = false };
            _ = Drive(() => dialog.ShowDialog(), static (window, message, tick) =>
            {
                if (message || tick < SelectionTick || NativeMethods.HiddenChooserGet(window) == 0)
                {
                    return;
                }

                NativeMethods.HiddenChooserSet(window, 1);
                NativeMethods.Respond(window, Cancel);
            });
            return NativeMethods.HiddenSettingsGet(settings, HiddenSetting) != 0;
        }
        finally
        {
            NativeMethods.HiddenSettingsUnref(settings);
        }
    }

    /// <summary>Turns hidden files off using the chooser's own action and then cancels.</summary>
    /// <param name="root">The initial directory.</param>
    /// <param name="createDialog">Creates the chooser under test.</param>
    /// <param name="forced">Whether the dialog requests hidden entries initially.</param>
    /// <param name="initial">The existing shared preference.</param>
    /// <param name="toggleTwice">Whether the user changes the choice twice.</param>
    /// <returns>Whether the action changed the chooser and the resulting preference.</returns>
    private static (bool Toggled, bool Persisted) ObserveHiddenUserChoice(string root, Func<CommonItemDialog> createDialog, bool forced, bool initial, bool toggleTwice)
    {
        var settings = CreateHiddenPreference(initial);
        try
        {
            var dialog = createDialog();
            dialog.InitialDirectory = root;
            dialog.ShowHiddenItems = forced;
            dialog.AddToRecent = false;
            var requested = false;
            var requestedSecond = false;
            var toggled = false;
            _ = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                if (message || tick < SelectionTick)
                {
                    return;
                }

                if (!requested && NativeMethods.HiddenChooserGet(window) != 0)
                {
                    ToggleHiddenAction(window);
                    requested = true;
                }
                else if (requested && NativeMethods.HiddenChooserGet(window) == 0)
                {
                    if (toggleTwice && !requestedSecond)
                    {
                        ToggleHiddenAction(window);
                        requestedSecond = true;
                        return;
                    }

                    if (toggleTwice)
                    {
                        return;
                    }

                    toggled = true;
                    NativeMethods.Respond(window, Cancel);
                }
                else if (requestedSecond && NativeMethods.HiddenChooserGet(window) != 0)
                {
                    toggled = true;
                    NativeMethods.Respond(window, Cancel);
                }
            });
            return (toggled, NativeMethods.HiddenSettingsGet(settings, HiddenSetting) != 0);
        }
        finally
        {
            NativeMethods.HiddenSettingsUnref(settings);
        }
    }

    /// <summary>Checks a veto and retry of a hidden file before preference restoration.</summary>
    /// <param name="root">The temporary directory.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyHiddenFileRetry(string root)
    {
        const int ExpectedAcceptanceCount = 2;
        var result = ObserveForcedFileHiddenPreference(root, saving: false, initial: false, replacement: null, accept: true, vetoOnce: true);
        await Assert.That(result.Result).IsTrue();
        await Assert.That(result.Selected).IsEqualTo(Path.Combine(root, ExistingHiddenFileName));
        await Assert.That(result.AcceptanceCount).IsEqualTo(ExpectedAcceptanceCount);
        await Assert.That(result.Persisted).IsFalse();
    }

    /// <summary>Shows a file chooser while observing the shared hidden-files preference.</summary>
    /// <param name="root">The initial directory.</param>
    /// <param name="saving">Whether to show the save chooser.</param>
    /// <param name="initial">The initial preference.</param>
    /// <param name="replacement">An optional external change while the chooser is visible.</param>
    /// <param name="accept">Whether to accept a file instead of cancelling.</param>
    /// <param name="vetoOnce">Whether to veto the first acceptance.</param>
    /// <returns>The chooser and preference observations.</returns>
    private static (bool Visible, bool? Result, bool Persisted, string Selected, int AcceptanceCount) ObserveForcedFileHiddenPreference(
        string root,
        bool saving,
        bool initial,
        bool? replacement,
        bool accept = false,
        bool vetoOnce = false)
    {
        var settings = CreateHiddenPreference(initial);
        try
        {
            CommonItemDialog dialog = saving ? new SaveFileDialog() : new OpenFileDialog();
            dialog.InitialDirectory = root;
            dialog.ShowHiddenItems = true;
            dialog.AddToRecent = false;
            dialog.ClientGuid = accept ? Guid.NewGuid() : null;
            var acceptanceCount = 0;
            ((FileDialog)dialog).FileOk += (_, args) =>
            {
                acceptanceCount++;
                args.Cancel = vetoOnce && acceptanceCount == 1;
            };
            var path = Path.Combine(root, saving ? ".new-file.txt" : ExistingHiddenFileName);
            PrepareHiddenFile(dialog, path, saving, accept);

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
            return (visible, result, NativeMethods.HiddenSettingsGet(settings, HiddenSetting) != 0, ((FileDialog)dialog).FileName, acceptanceCount);
        }
        finally
        {
            NativeMethods.HiddenSettingsUnref(settings);
        }
    }

    /// <summary>Prepares the selected hidden file without creating a save destination.</summary>
    /// <param name="dialog">The file chooser.</param>
    /// <param name="path">The desired file.</param>
    /// <param name="saving">Whether the chooser saves.</param>
    /// <param name="accept">Whether the chooser will accept.</param>
    private static void PrepareHiddenFile(CommonItemDialog dialog, string path, bool saving, bool accept)
    {
        if (accept && !saving)
        {
            File.WriteAllText(path, "test");
        }
        else if (accept)
        {
            ((SaveFileDialog)dialog).FileName = Path.GetFileName(path);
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
