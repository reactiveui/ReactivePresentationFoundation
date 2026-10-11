// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises a folder-name preview during delayed GTK startup.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>A reentrant edit supplied while startup is held.</summary>
    private const string EditedStartupName = "edited startup folder";

    /// <summary>Checks the original preview and a newer edit.</summary>
    /// <returns>The assertions.</returns>
    private static async Task VerifyStartupNameScenarios()
    {
        await VerifyStartupNameAfterNavigation(edit: false, select: false, editBeforeNavigation: false);
        await VerifyStartupNameAfterNavigation(edit: true, select: false, editBeforeNavigation: false);
        await VerifyStartupNameAfterNavigation(edit: true, select: false, editBeforeNavigation: true);
        await VerifyStartupNameAfterNavigation(edit: false, select: true, editBeforeNavigation: false);
    }

    /// <summary>Two startup navigation notifications do not replace the requested folder name.</summary>
    /// <param name="edit">Whether a later edit replaces the original name.</param>
    /// <param name="select">Whether a native child selection replaces the original name.</param>
    /// <param name="editBeforeNavigation">Whether the edit precedes the second folder change.</param>
    /// <returns>The assertions.</returns>
    private static async Task VerifyStartupNameAfterNavigation(bool edit, bool select, bool editBeforeNavigation)
    {
        var root = Directory.CreateTempSubdirectory("rpf-startup-name-");
        try
        {
            var first = Directory.CreateDirectory(Path.Combine(root.FullName, "first")).FullName;
            var initial = Directory.CreateDirectory(Path.Combine(root.FullName, "initial")).FullName;
            var expectedName = edit || select ? EditedStartupName : InitialHintName;
            var child = Directory.CreateDirectory(Path.Combine(initial, expectedName)).FullName;
            _ = Directory.CreateDirectory(Path.Combine(initial, InitialHintName));
            var observation = RunOnGtkWorker(() => ExerciseStartupNameNavigation(first, initial, edit, select, editBeforeNavigation));
            await Assert.That(observation.BeforeApplication).IsTrue();
            await Assert.That(observation.Submitted).IsTrue();
            await Assert.That(observation.EntryText).IsEqualTo(expectedName);
            await Assert.That(observation.Accepted).IsTrue();
            await Assert.That(observation.Names).IsEquivalentTo(new[] { child });
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Runs the delayed startup navigation on the GTK owner thread.</summary>
    /// <param name="first">The first folder.</param>
    /// <param name="initial">The resolved initial folder.</param>
    /// <param name="edit">Whether a later edit replaces the original name.</param>
    /// <param name="select">Whether a native child selection replaces the original name.</param>
    /// <param name="editBeforeNavigation">Whether the edit precedes the second folder change.</param>
    /// <returns>The navigation, entry and accepted selection observations.</returns>
    private static (bool BeforeApplication, bool Submitted, string? EntryText, bool Accepted, string[] Names) ExerciseStartupNameNavigation(
        string first,
        string initial,
        bool edit,
        bool select,
        bool editBeforeNavigation)
    {
        var gate = new InitialHintGate(Environment.CurrentManagedThreadId);
        var model = new OpenFolderDialog { InitialDirectory = initial, FolderName = InitialHintName, AddToRecent = false };
        Func<string, string?> resolver = gate.Resolve;
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null, resolver, null], null)!;
        var state = new StartupNameNavigation(first, initial, gate, backend, edit, select, editBeforeNavigation);
        try
        {
            var accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, state.Step);
            var names = (string[])Backend.GetProperty("FileNames", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            return (state.BeforeApplication, state.Submitted, state.EntryText, accepted, names);
        }
        finally
        {
            gate.Release();
            _ = gate.WaitForFinish();
        }
    }

    /// <summary>Drives two observed folder changes while startup resolution is held.</summary>
    /// <param name="first">The first folder.</param>
    /// <param name="initial">The resolved initial folder.</param>
    /// <param name="gate">The blocked resolver.</param>
    /// <param name="backend">The GTK dialog backend.</param>
    /// <param name="edit">Whether to edit the name before releasing startup.</param>
    /// <param name="select">Whether to select a child before releasing startup.</param>
    /// <param name="editBeforeNavigation">Whether the edit precedes the second folder change.</param>
    private sealed class StartupNameNavigation(string first, string initial, InitialHintGate gate, IDisposable backend, bool edit, bool select, bool editBeforeNavigation)
    {
        /// <summary>The stage after requesting the first folder.</summary>
        private const int FirstRequested = 1;

        /// <summary>The stage after requesting the initial folder.</summary>
        private const int InitialRequested = 2;

        /// <summary>The stage after releasing the resolver.</summary>
        private const int Released = 3;

        /// <summary>The stage after submitting the name.</summary>
        private const int Accepted = 4;

        /// <summary>The current automation stage.</summary>
        private int _stage;

        /// <summary>Gets whether both folder callbacks preceded final name application.</summary>
        internal bool BeforeApplication { get; private set; } = true;

        /// <summary>Gets whether the selection was submitted.</summary>
        internal bool Submitted => _stage == Accepted;

        /// <summary>Gets the entry text at submission.</summary>
        internal string? EntryText { get; private set; }

        /// <summary>Advances the native chooser on its owner thread.</summary>
        /// <param name="window">The GTK chooser.</param>
        /// <param name="message">Whether this is a message window.</param>
        /// <param name="tick">The automation tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            _ = tick;
            if (message || !gate.Started)
            {
                return;
            }

            var entryState = Backend.GetField("_folderNameEntry", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            var observed = (string?)entryState.GetType().GetField("_currentFolder", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(entryState);
            var applied = (bool)Backend.GetField("_folderInitialNameApplied", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            if (_stage == Released)
            {
                TrySubmit(window, applied);
                return;
            }

            AdvanceNavigation(window, observed, applied);
        }

        /// <summary>Moves through the two observed startup folders.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="observed">The folder observed by the entry.</param>
        /// <param name="applied">Whether the name has already been applied.</param>
        private void AdvanceNavigation(nint window, string? observed, bool applied)
        {
            if (_stage == 0)
            {
                _ = NativeMethods.SetCurrentFolder(window, first);
                _stage = FirstRequested;
            }
            else if (_stage == FirstRequested && CurrentFolder(window) == first && observed == first)
            {
                BeforeApplication &= !applied;
                if (editBeforeNavigation)
                {
                    _ = Call("SetEntryText", FindFolderNameEntry(window), EditedStartupName);
                }

                _ = NativeMethods.SetCurrentFolder(window, initial);
                _stage = InitialRequested;
            }
            else if (_stage == InitialRequested && CurrentFolder(window) == initial && observed == initial)
            {
                BeforeApplication &= !applied;
                if (!ApplyInteraction(window))
                {
                    return;
                }

                gate.Release();
                _stage = Released;
            }
        }

        /// <summary>Applies any newer input before the name is finalized.</summary>
        /// <param name="window">The chooser.</param>
        /// <returns>Whether the interaction has been observed.</returns>
        private bool ApplyInteraction(nint window)
        {
            if (select && (!SelectChild(window, Path.Combine(initial, EditedStartupName)) || !SelectionObserved()))
            {
                return false;
            }

            if (!edit || editBeforeNavigation)
            {
                return true;
            }

            _ = Call("SetEntryText", FindFolderNameEntry(window), EditedStartupName);
            return true;
        }

        /// <summary>Checks that the backend observed a meaningful native child selection.</summary>
        /// <returns>Whether the child-selection signal was processed.</returns>
        private bool SelectionObserved()
        {
            var entry = Backend.GetField("_folderNameEntry", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            return (long)entry.GetType().GetField("_meaningfulSelectionRevision", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(entry)! > 0;
        }

        /// <summary>Submits after startup has applied the initial hint.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="applied">Whether the name has been applied.</param>
        private void TrySubmit(nint window, bool applied)
        {
            if (!applied || CurrentFolder(window) != initial)
            {
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (entry == 0 || NativeMethods.InitialHintSensitive(entry) == 0)
            {
                return;
            }

            EntryText = FileDialogNativeTests.EntryText(entry);
            _stage = Accepted;
            ClickFolderSelect(window);
        }
    }
}
