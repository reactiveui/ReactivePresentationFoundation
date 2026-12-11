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
    /// <summary>The native filename-selection method.</summary>
    private const string SetFileNameMethod = "SetFileName";

    /// <summary>Runs the name-entry scenarios independently of other native chooser scenarios.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFocusedFolderNames()
    {
        var root = Directory.CreateTempSubdirectory("rpf-native-folder-names-");
        try
        {
            var initialName = Directory.CreateDirectory(Path.Combine(root.FullName, "initial folder")).FullName;
            var initialDirectory = Directory.CreateDirectory(Path.Combine(root.FullName, "displayed folder")).FullName;
            var names = VerifyFolderNameEntry(root.FullName, initialName, initialDirectory);
            var multipleNames = VerifyFolderMultiName(root.FullName);
            var delayed = VerifyDelayedFolderNameEvents(root.FullName);
            var pending = VerifyPendingFolderNavigation(root.FullName);
            var relative = VerifyRelativeInitialFolders(root.FullName);
            var trailingLink = VerifyTrailingFolderLink(root.FullName);
            var ancestorLink = VerifyAncestorFolderLink(root.FullName);
            var parentLink = VerifyParentAfterFolderLink(root.FullName);
            var retry = VerifyMissingFolderRetry(root.FullName);
            var editNavigation = VerifyFolderEditThenNavigate(root.FullName);
            await VerifyInaccessibleFolderAcceptance(root.FullName);
            var ownerWrite = VerifyOwnerWriteDuringFolderAcceptance(root.FullName);
            await names;
            await multipleNames;
            await delayed;
            await pending;
            await relative;
            await trailingLink;
            await ancestorLink;
            await parentLink;
            await retry;
            await editNavigation;
            await ownerWrite;
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks that a validation error leaves the chooser usable for a later valid selection.</summary>
    /// <param name="root">The fixture directory.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyMissingFolderRetry(string root)
    {
        var valid = Directory.CreateDirectory(Path.Combine(root, "retry-valid")).FullName;
        var missing = Path.Combine(root, "retry-missing");
        var dialog = new OpenFolderDialog { InitialDirectory = root, FolderName = missing, AddToRecent = false };
        var eventCount = 0;
        string? observed = null;
        dialog.FolderOk += (_, _) =>
        {
            eventCount++;
            observed = dialog.FolderName;
        };
        var attempted = false;
        var messageShown = false;
        var retried = false;
        var eventsAtError = -1;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (message)
            {
                messageShown = true;
                eventsAtError = eventCount;
                NativeMethods.Respond(window, Okay);
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (entry == 0 || tick < SelectionTick || CurrentFolder(window) != root)
            {
                return;
            }

            if (messageShown && !retried)
            {
                retried = true;
                _ = Call(EntrySetterName, entry, valid);
                ClickFolderSelect(window);
            }
            else if (!attempted)
            {
                attempted = true;
                ClickFolderSelect(window);
            }
        });

        await Assert.That(messageShown).IsTrue();
        await Assert.That(eventsAtError).IsEqualTo(0);
        await Assert.That(retried).IsTrue();
        await Assert.That(result).IsTrue();
        await Assert.That(eventCount).IsEqualTo(1);
        await Assert.That(observed).IsEqualTo(valid);
        await Assert.That(dialog.FolderName).IsEqualTo(valid);
    }

    /// <summary>Runs inaccessible folder acceptance independently on an isolated display.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFocusedInaccessibleFolder()
    {
        var root = Directory.CreateTempSubdirectory("rpf-native-folder-access-");
        try
        {
            await VerifyInaccessibleFolderAcceptance(root.FullName);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A GTK chooser accepts an existing unreadable folder for either validation setting.</summary>
    /// <param name="root">The parent directory.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyInaccessibleFolderAcceptance(string root)
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var child = Directory.CreateDirectory(Path.Combine(root, "inaccessible"));
        try
        {
            var link = Path.Combine(root, "inaccessible-link");
            _ = Directory.CreateSymbolicLink(link, child.FullName);
            File.SetUnixFileMode(child.FullName, UnixFileMode.None);
            try
            {
                _ = Directory.GetFileSystemEntries(child.FullName);
                return;
            }
            catch (UnauthorizedAccessException)
            {
                // Elevated processes may bypass the test permissions.
            }

            await Assert.That(() => Directory.GetFileSystemEntries(child.FullName)).Throws<UnauthorizedAccessException>();
            foreach (var validate in new[] { false, true })
            {
                foreach (var dereference in new[] { false, true })
                {
                    foreach (var path in new[] { child.FullName, link })
                    {
                        var result = ExerciseMissingFolderName(path, root, validate, dereference);
                        await Assert.That(result.Result).IsTrue();
                        await Assert.That(result.MessageShown).IsFalse();
                        await Assert.That(result.Name).IsEqualTo(dereference && path == link ? child.FullName : path);
                        await Assert.That(result.EventCount).IsEqualTo(1);
                    }
                }
            }
        }
        finally
        {
            File.SetUnixFileMode(child.FullName, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    /// <summary>An explicit owner write in FolderOk survives the fallback owner scope.</summary>
    /// <param name="directory">The existing folder to accept.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyOwnerWriteDuringFolderAcceptance(string directory)
    {
        bool? result = null;
        var callback = false;
        var beforeWrite = true;
        var finalEnabled = true;
        FileDialogOwnerTests.WithApplicationOwner(owner =>
        {
            var dialog = new OpenFolderDialog { InitialDirectory = directory, FolderName = directory, AddToRecent = false };
            dialog.FolderOk += (_, _) =>
            {
                callback = true;
                beforeWrite = owner.IsEnabled;
                owner.IsEnabled = false;
            };
            result = Drive(() => dialog.ShowDialog(owner), (window, message, tick) => SelectOwnedFolderWhenReady(window, message, tick, directory));
            finalEnabled = owner.IsEnabled;
        });

        await Assert.That(result).IsTrue();
        await Assert.That(callback).IsTrue();
        await Assert.That(beforeWrite).IsFalse();
        await Assert.That(finalEnabled).IsFalse();
    }

    /// <summary>Accepts an owned folder chooser only when its target is loaded.</summary>
    /// <param name="window">The native chooser.</param>
    /// <param name="message">Whether this is a validation message.</param>
    /// <param name="tick">The automation timer tick.</param>
    /// <param name="directory">The expected target folder.</param>
    private static void SelectOwnedFolderWhenReady(nint window, bool message, int tick, string directory)
    {
        if (message || tick < SelectionTick || CurrentFolder(window) != directory)
        {
            return;
        }

        ClickFolderSelect(window);
    }

    /// <summary>Checks parent traversal through a link in the real GTK folder-name entry.</summary>
    /// <param name="root">The temporary root.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyParentAfterFolderLink(string root)
    {
        var physical = Directory.CreateDirectory(Path.Combine(root, "parent traversal physical")).FullName;
        var deep = Directory.CreateDirectory(Path.Combine(physical, "deep")).FullName;
        var target = Directory.CreateDirectory(Path.Combine(physical, "destination")).FullName;
        var decoy = Directory.CreateDirectory(Path.Combine(root, "destination")).FullName;
        _ = Directory.CreateSymbolicLink(Path.Combine(root, "parent traversal alias"), deep);
        _ = Directory.CreateSymbolicLink(Path.Combine(root, "destination link"), decoy);
        var leaf = Path.Combine(physical, "destination link");
        _ = Directory.CreateSymbolicLink(leaf, target);
        const string Typed = "parent traversal alias/../destination link";
        var resolved = ExerciseTypedFolderName(string.Empty, root, Typed, enter: false);
        var retained = ExerciseTypedFolderName(string.Empty, root, Path.Combine(root, Typed), enter: false, dereference: false);
        await Assert.That(resolved.Result).IsTrue();
        await Assert.That(resolved.Name).IsEqualTo(target);
        await Assert.That(resolved.Observed).IsEqualTo(target);
        await Assert.That(retained.Result).IsTrue();
        await Assert.That(retained.Name).IsEqualTo(leaf);
        await Assert.That(retained.Observed).IsEqualTo(leaf);
    }

    /// <summary>Checks a relative link target beneath a symlinked ancestor in the real chooser.</summary>
    /// <param name="root">The temporary root.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyAncestorFolderLink(string root)
    {
        const string TargetName = "actual target";
        var actual = Directory.CreateDirectory(Path.Combine(root, "physical ancestor")).FullName;
        var parent = Directory.CreateDirectory(Path.Combine(actual, "parent")).FullName;
        var target = Directory.CreateDirectory(Path.Combine(actual, TargetName)).FullName;
        _ = Directory.CreateDirectory(Path.Combine(root, TargetName));
        var alias = Path.Combine(root, "parent alias");
        _ = Directory.CreateSymbolicLink(alias, parent);
        _ = Directory.CreateSymbolicLink(Path.Combine(parent, "leaf"), Path.Combine("..", TargetName));
        var selected = Path.Combine(alias, "leaf");
        var resolved = ExerciseTypedFolderName(string.Empty, root, selected, enter: false);
        var retained = ExerciseTypedFolderName(string.Empty, root, selected, enter: false, dereference: false);
        await Assert.That(resolved.Result).IsTrue();
        await Assert.That(resolved.Name).IsEqualTo(target);
        await Assert.That(resolved.Observed).IsEqualTo(target);
        await Assert.That(retained.Result).IsTrue();
        await Assert.That(retained.Name).IsEqualTo(selected);
        await Assert.That(retained.Observed).IsEqualTo(selected);
    }

    /// <summary>Checks a typed directory link with a trailing separator in both link modes.</summary>
    /// <param name="root">The temporary root.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyTrailingFolderLink(string root)
    {
        var target = Directory.CreateDirectory(Path.Combine(root, "link target")).FullName;
        var link = Path.Combine(root, "typed link");
        _ = Directory.CreateSymbolicLink(link, target);
        var entered = link + Path.DirectorySeparatorChar;
        var resolved = ExerciseTypedFolderName(string.Empty, root, entered, enter: false);
        var preserved = ExerciseTypedFolderName(string.Empty, root, entered, enter: false, dereference: false);
        await Assert.That(resolved.Result).IsTrue();
        await Assert.That(resolved.Name).IsEqualTo(target);
        await Assert.That(resolved.Observed).IsEqualTo(target);
        await Assert.That(preserved.Result).IsTrue();
        await Assert.That(preserved.Name).IsEqualTo(entered);
        await Assert.That(preserved.Observed).IsEqualTo(entered);
    }

    /// <summary>Starts the native path scenarios on the GTK owner thread.</summary>
    /// <param name="root">The temporary root.</param>
    /// <param name="initialName">An existing folder outside the displayed directory.</param>
    /// <param name="initialDirectory">The displayed directory.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyAllFolderPaths(string root, string initialName, string initialDirectory)
    {
        var names = VerifyFolderNameEntry(root, initialName, initialDirectory);
        var paths = VerifyPathScenarios(root);
        var recent = VerifyFolderRecentItems(root);
        var multipleNames = VerifyFolderMultiName(root);
        var delayed = VerifyDelayedFolderNameEvents(root);
        var pending = VerifyPendingFolderNavigation(root);
        var relative = VerifyRelativeInitialFolders(root);
        var trailingLink = VerifyTrailingFolderLink(root);
        var ancestorLink = VerifyAncestorFolderLink(root);
        var parentLink = VerifyParentAfterFolderLink(root);
        await names;
        await paths;
        await recent;
        await multipleNames;
        await delayed;
        await pending;
        await relative;
        await trailingLink;
        await ancestorLink;
        await parentLink;
    }

    /// <summary>Verifies that the initial name and displayed directory remain independent.</summary>
    /// <param name="root">The temporary root.</param>
    /// <param name="initialName">An existing Unicode folder outside the displayed directory.</param>
    /// <param name="initialDirectory">The displayed directory.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFolderNameEntry(string root, string initialName, string initialDirectory)
    {
        var child = Directory.CreateDirectory(Path.Combine(initialDirectory, "child 日本語")).FullName;
        var accepted = ExerciseFolderNameEntry(initialName, initialDirectory, child, selectChild: false, veto: false, cancel: false, multi: false);
        var selected = ExerciseFolderNameEntry(initialName, initialDirectory, child, selectChild: true, veto: false, cancel: false, multi: false);
        var retry = ExerciseFolderNameEntry(initialName, initialDirectory, child, selectChild: false, veto: true, cancel: false, multi: false);
        var cancelled = ExerciseFolderNameEntry(initialName, initialDirectory, child, selectChild: false, veto: false, cancel: true, multi: false);
        var multiple = ExerciseFolderNameEntry(initialName, initialDirectory, child, selectChild: false, veto: false, cancel: false, multi: true);
        var missing = ExerciseMissingFolderName(Path.Combine(root, "missing name"), initialDirectory);
        var typed = ExerciseTypedFolderName(initialName, initialDirectory, Path.GetFileName(child), enter: false);
        var entered = ExerciseTypedFolderName(initialName, initialDirectory, Path.GetFileName(child), enter: true);
        var cleared = ExerciseSelectionThenClear(initialName, initialDirectory, child, clearEntry: true);
        var deselected = ExerciseSelectionThenClear(initialName, initialDirectory, child, clearEntry: false);
        var navigated = ExerciseSelectionThenNavigate(initialDirectory, child, initialName, selectChild: true);
        var navigatedHint = ExerciseSelectionThenNavigate(initialDirectory, child, initialName, selectChild: false);
        var immediate = ExerciseSelectionThenNavigate(initialDirectory, child, initialName, selectChild: true, immediate: true);
        var immediateHint = ExerciseSelectionThenNavigate(initialDirectory, child, initialName, selectChild: false, immediate: true);

        foreach (var observation in new[] { accepted, selected, retry, cancelled, multiple })
        {
            await Assert.That(observation.Directory).IsEqualTo(initialDirectory);
            await Assert.That(observation.InitialText).IsEqualTo(initialName);
        }

        await Assert.That(accepted.Result).IsTrue();
        await Assert.That(accepted.Name).IsEqualTo(initialName);
        await Assert.That(string.Join('\n', accepted.Events)).IsEqualTo(initialName);
        await Assert.That(selected.Result).IsTrue();
        await Assert.That(selected.SelectedText).IsEqualTo(Path.GetFileName(child));
        await Assert.That(selected.Name).IsEqualTo(child);
        await Assert.That(selected.Events.SequenceEqual(new[] { child })).IsTrue();
        await Assert.That(retry.Result).IsTrue();
        await Assert.That(retry.Name).IsEqualTo(initialName);
        await Assert.That(retry.Events.SequenceEqual(new[] { initialName, initialName })).IsTrue();
        await Assert.That(cancelled.Result).IsFalse();
        await Assert.That(cancelled.Name).IsEqualTo(initialName);
        await Assert.That(cancelled.Events.Length).IsEqualTo(0);
        await Assert.That(multiple.Result).IsTrue();
        await Assert.That(multiple.Name).IsEqualTo(initialName);
        await Assert.That(multiple.Names.SequenceEqual(new[] { initialName })).IsTrue();
        await Assert.That(multiple.Events.SequenceEqual(new[] { initialName })).IsTrue();
        await Assert.That(missing.MessageShown).IsTrue();
        await Assert.That(missing.Result).IsFalse();
        await Assert.That(missing.Name).IsEqualTo(missing.Path);
        await Assert.That(missing.EventCount).IsEqualTo(0);
        await Assert.That(typed.Result).IsTrue();
        await Assert.That(typed.Name).IsEqualTo(child);
        await Assert.That(typed.Observed).IsEqualTo(child);
        await Assert.That(entered.Result).IsTrue();
        await Assert.That(entered.Name).IsEqualTo(child);
        await Assert.That(entered.Observed).IsEqualTo(child);
        await Assert.That(cleared).IsEqualTo(initialDirectory);
        await Assert.That(deselected).IsEqualTo(child);
        await Assert.That(navigated.SelectedText).IsEqualTo(Path.GetFileName(child));
        await AssertNavigation(navigated, initialName);
        await AssertNavigation(navigatedHint, initialName);
        await AssertNavigation(immediate, initialName);
        await AssertNavigation(immediateHint, initialName);
    }

    /// <summary>Asserts the destination's displayed and accepted folder.</summary>
    /// <param name="observation">The navigation observations.</param>
    /// <param name="destination">The expected destination.</param>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task AssertNavigation((bool? Result, bool NavigationAccepted, string? SelectedText, string? NavigatedText, string Name, string? Observed) observation, string destination)
    {
        await Assert.That(observation.NavigationAccepted).IsTrue();
        await Assert.That(observation.NavigatedText).IsEqualTo(Path.GetFileName(destination));
        await Assert.That(observation.Result).IsTrue();
        await Assert.That(observation.Name).IsEqualTo(destination);
        await Assert.That(observation.Observed).IsEqualTo(destination);
    }

    /// <summary>Checks the folder name after selecting a child and navigating to a sibling.</summary>
    /// <param name="directory">The initial directory.</param>
    /// <param name="child">The child to select before navigating.</param>
    /// <param name="sibling">The sibling directory to navigate to and accept.</param>
    /// <param name="selectChild">Whether to select the child instead of setting an initial hint.</param>
    /// <param name="immediate">Whether to accept as soon as GTK reports the destination.</param>
    /// <returns>The selection, navigation, and acceptance observations.</returns>
    private static (bool? Result, bool NavigationAccepted, string? SelectedText, string? NavigatedText, string Name, string? Observed) ExerciseSelectionThenNavigate(
        string directory,
        string child,
        string sibling,
        bool selectChild,
        bool immediate = false)
    {
        const int Navigating = 1;
        const int ReadyToAccept = 2;
        const int Submitted = 3;
        var dialog = new OpenFolderDialog { InitialDirectory = directory, FolderName = selectChild ? string.Empty : child, AddToRecent = false };
        string? selectedText = null;
        string? navigatedText = null;
        string? observed = null;
        dialog.FolderOk += (_, _) => observed = dialog.FolderName;
        var stage = 0;
        var navigationAccepted = false;
        var messageShown = false;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (message)
            {
                messageShown = true;
                NativeMethods.Respond(window, Okay);
                return;
            }

            if (messageShown)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (tick < SelectionTick || entry == 0 || !FolderChooserReady(window))
            {
                return;
            }

            if (stage == 0 && CurrentFolder(window) == directory)
            {
                if (selectChild && !SelectChild(window, child))
                {
                    return;
                }

                selectedText = EntryText(entry);
                navigationAccepted = NativeMethods.SetCurrentFolder(window, sibling) != 0;
                stage = Navigating;
            }
            else if (stage == Navigating && CurrentFolder(window) == sibling && !immediate)
            {
                stage = ReadyToAccept;
            }
            else if (stage == ReadyToAccept || (stage == Navigating && CurrentFolder(window) == sibling))
            {
                navigatedText = EntryText(entry);
                stage = Submitted;
                ClickFolderSelect(window);
            }
        });
        return (result, navigationAccepted, selectedText, navigatedText, dialog.FolderName, observed);
    }

    /// <summary>Selects the child and reports whether GTK has applied the selection.</summary>
    /// <param name="window">The chooser window.</param>
    /// <param name="child">The child folder.</param>
    /// <returns>Whether the child is selected.</returns>
    private static bool SelectChild(nint window, string child)
    {
        _ = Call(SetFileNameMethod, window, child);
        return SelectedNames(window).Contains(child, StringComparer.Ordinal);
    }

    /// <summary>Checks editing or deselecting after a native child selection.</summary>
    /// <param name="initialName">The initial name hint.</param>
    /// <param name="directory">The initial directory.</param>
    /// <param name="child">The selected child.</param>
    /// <param name="clearEntry">Whether to clear the entry instead of deselecting.</param>
    /// <returns>The accepted folder.</returns>
    private static string ExerciseSelectionThenClear(string initialName, string directory, string child, bool clearEntry)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = directory, FolderName = initialName, AddToRecent = false };
        _ = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (message || tick < SelectionTick || !FolderChooserReady(window))
            {
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (entry == 0)
            {
                return;
            }

            _ = Call(SetFileNameMethod, window, child);
            if (!SelectedNames(window).Contains(child, StringComparer.Ordinal))
            {
                return;
            }

            if (clearEntry)
            {
                _ = Call("SetEntryText", entry, string.Empty);
            }
            else
            {
                _ = Call("UnselectAllFolders", window);
            }

            ClickFolderSelect(window);
        });
        return dialog.FolderName;
    }

    /// <summary>Edits a relative name and submits it using the chooser's actual button.</summary>
    /// <param name="initialName">The original name hint.</param>
    /// <param name="directory">The chooser's initial directory.</param>
    /// <param name="relativeName">The relative folder to type.</param>
    /// <param name="enter">Whether to activate the entry instead of clicking Select.</param>
    /// <param name="dereference">Whether to resolve selected links.</param>
    /// <param name="validate">Whether name validation is requested.</param>
    /// <returns>The accepted name and callback observation.</returns>
    private static (bool? Result, string Name, string? Observed) ExerciseTypedFolderName(
        string initialName,
        string directory,
        string relativeName,
        bool enter,
        bool dereference = true,
        bool validate = true)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = directory, FolderName = initialName, AddToRecent = false, DereferenceLinks = dereference, ValidateNames = validate };
        string? observed = null;
        dialog.FolderOk += (_, _) => observed = dialog.FolderName;
        var activated = false;
        var destination = Path.GetFullPath(Path.Combine(directory, relativeName));
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (message || tick < SelectionTick || !FolderChooserReady(window))
            {
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (entry == 0)
            {
                return;
            }

            if (activated)
            {
                if (CurrentFolder(window) == destination)
                {
                    ClickFolderSelect(window);
                }

                return;
            }

            _ = Call("SetEntryText", entry, relativeName);
            if (enter)
            {
                _ = NativeMethods.ActivateWidget(entry);
                activated = true;
            }
            else
            {
                ClickFolderSelect(window);
            }
        });
        return (result, dialog.FolderName, observed);
    }

    /// <summary>Drives a chooser with an initial folder name and observes the native controls.</summary>
    /// <param name="initialName">The initial absolute folder name.</param>
    /// <param name="initialDirectory">The displayed directory.</param>
    /// <param name="child">A child selected in one scenario.</param>
    /// <param name="selectChild">Whether to select the child.</param>
    /// <param name="veto">Whether to veto the first acceptance.</param>
    /// <param name="cancel">Whether to cancel the chooser.</param>
    /// <param name="multi">Whether multiple selection is enabled.</param>
    /// <returns>The native and public observations.</returns>
    private static (bool? Result, string? Directory, string? InitialText, string? SelectedText, string Name, string[] Names, string[] Events) ExerciseFolderNameEntry(
        string initialName,
        string initialDirectory,
        string child,
        bool selectChild,
        bool veto,
        bool cancel,
        bool multi)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = initialDirectory, FolderName = initialName, Multiselect = multi, AddToRecent = false };
        var events = new List<string>();
        var observedEvents = 0;
        dialog.FolderOk += (_, args) =>
        {
            events.Add(dialog.FolderName);
            args.Cancel = veto && events.Count == 1;
            Volatile.Write(ref observedEvents, events.Count);
        };
        string? directory = null;
        string? initialText = null;
        string? selectedText = null;
        var initialized = false;
        var submissions = 0;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (message || tick < SelectionTick || !FolderChooserReady(window))
            {
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (entry == 0)
            {
                return;
            }

            if (!initialized)
            {
                directory = CurrentFolder(window);
                initialText = EntryText(entry);
                initialized = true;
            }

            if (cancel)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            if (selectChild && !TrySelectFolderName(window, entry, child, out selectedText))
            {
                return;
            }

            if (!CanSubmitFolderName(veto, submissions, Volatile.Read(ref observedEvents)))
            {
                return;
            }

            submissions++;
            ClickFolderSelect(window);
        });
        return (result, directory, initialText, selectedText, dialog.FolderName, dialog.FolderNames, [.. events]);
    }

    /// <summary>Selects the requested child and captures the resulting entry text.</summary>
    /// <param name="window">The chooser window.</param>
    /// <param name="entry">The folder name entry.</param>
    /// <param name="child">The child folder path.</param>
    /// <param name="selectedText">The text after selection.</param>
    /// <returns>Whether the selection is visible to the chooser.</returns>
    private static bool TrySelectFolderName(nint window, nint entry, string child, out string? selectedText)
    {
        _ = Call(SetFileNameMethod, window, child);
        selectedText = EntryText(entry);
        return SelectedNames(window).Contains(child, StringComparer.Ordinal);
    }

    /// <summary>Limits the driver to one response for each intended acceptance attempt.</summary>
    /// <param name="veto">Whether the first callback rejects the selection.</param>
    /// <param name="submissions">The number of responses already sent.</param>
    /// <param name="observedEvents">The number of acceptance callbacks observed.</param>
    /// <returns>Whether the next response may be sent.</returns>
    private static bool CanSubmitFolderName(bool veto, int submissions, int observedEvents)
    {
        const int vetoAttempts = 2;
        return submissions <= observedEvents && submissions < (veto ? vetoAttempts : 1);
    }

    /// <summary>Checks that a missing typed folder produces an error and keeps the chooser open.</summary>
    /// <param name="path">The nonexistent initial name.</param>
    /// <param name="initialDirectory">The displayed directory.</param>
    /// <param name="validate">The ValidateNames option.</param>
    /// <param name="dereference">The DereferenceLinks option.</param>
    /// <returns>The observed error and dialog state.</returns>
    private static (bool? Result, bool MessageShown, string Name, string Path, int EventCount) ExerciseMissingFolderName(
        string path,
        string initialDirectory,
        bool validate = true,
        bool dereference = true)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = initialDirectory, FolderName = path, AddToRecent = false, ValidateNames = validate, DereferenceLinks = dereference };
        var eventCount = 0;
        dialog.FolderOk += (_, _) => eventCount++;
        var attempted = false;
        var messageShown = false;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (message)
            {
                messageShown = true;
                NativeMethods.Respond(window, Okay);
            }
            else if (messageShown)
            {
                NativeMethods.Respond(window, Cancel);
            }
            else if (!attempted && tick >= SelectionTick && FolderChooserReady(window) && FindFolderNameEntry(window) != 0)
            {
                attempted = true;
                ClickFolderSelect(window);
            }
        });
        return (result, messageShown, dialog.FolderName, path, eventCount);
    }

    /// <summary>Checks that startup has enabled the chooser and its initial navigation has produced a folder.</summary>
    /// <param name="window">The native dialog.</param>
    /// <returns>Whether ordinary chooser interaction can begin.</returns>
    private static bool FolderChooserReady(nint window)
    {
        const int FolderSelectResponse = 1;
        var chooser = FindHiddenChooser(window);
        var accept = NativeMethods.ResponseWidget(window, FolderSelectResponse);
        return chooser != 0 && accept != 0 && NativeMethods.InitialHintSensitive(chooser) != 0 &&
            NativeMethods.InitialHintSensitive(accept) != 0 && !string.IsNullOrEmpty(CurrentFolder(window));
    }

    /// <summary>Finds the named entry in the chooser's extra widget.</summary>
    /// <param name="chooser">The native chooser.</param>
    /// <returns>The entry, or zero if it is absent.</returns>
    private static nint FindFolderNameEntry(nint chooser) => FindNamedEntry(NativeMethods.ExtraWidget(chooser));

    /// <summary>Recursively finds the folder name entry in a GTK widget tree.</summary>
    /// <param name="widget">The current widget.</param>
    /// <returns>The entry, or zero.</returns>
    private static nint FindNamedEntry(nint widget)
    {
        if (widget == 0)
        {
            return 0;
        }

        if (NativeMethods.IsInstance(widget, NativeMethods.EntryType()) != 0 &&
            Marshal.PtrToStringUTF8(NativeMethods.WidgetName(widget)) == "rpf-folder-name")
        {
            return widget;
        }

        if (NativeMethods.IsInstance(widget, NativeMethods.ContainerType()) == 0)
        {
            return 0;
        }

        var children = NativeMethods.ContainerChildren(widget);
        try
        {
            for (var node = children; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var result = FindNamedEntry(Marshal.ReadIntPtr(node));
                if (result != 0)
                {
                    return result;
                }
            }

            return 0;
        }
        finally
        {
            NativeMethods.FreeWindows(children);
        }
    }

    /// <summary>Reads the GTK entry text.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The UTF-8 text.</returns>
    private static string? EntryText(nint entry) => Marshal.PtrToStringUTF8(NativeMethods.EntryText(entry));

    /// <summary>Clicks the chooser's Select button.</summary>
    /// <param name="chooser">The chooser.</param>
    private static void ClickFolderSelect(nint chooser)
    {
        const int FolderSelectResponse = 1;
        var button = NativeMethods.ResponseWidget(chooser, FolderSelectResponse);
        if (button == 0)
        {
            throw new InvalidOperationException("The folder chooser has no Select button.");
        }

        NativeMethods.ClickButton(button);
    }

    /// <summary>Declares GTK widget inspection operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets the extra widget from an embedded chooser.</summary>
        /// <param name="chooser">The chooser or its top-level window.</param>
        /// <returns>The borrowed extra widget.</returns>
        internal static nint ExtraWidget(nint chooser) => ExtraWidgetCore(FileChooser(chooser));

        /// <summary>Gets the GTK entry type.</summary>
        /// <returns>The entry type.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_entry_get_type")]
        internal static partial nint EntryType();

        /// <summary>Gets the GTK container type.</summary>
        /// <returns>The container type.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_container_get_type")]
        internal static partial nint ContainerType();

        /// <summary>Gets a list of child widgets.</summary>
        /// <param name="container">The container.</param>
        /// <returns>The owned list of children.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_container_get_children")]
        internal static partial nint ContainerChildren(nint container);

        /// <summary>Gets the GTK widget name.</summary>
        /// <param name="widget">The widget.</param>
        /// <returns>The borrowed UTF-8 name.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_name")]
        internal static partial nint WidgetName(nint widget);

        /// <summary>Gets the entry's text.</summary>
        /// <param name="entry">The entry.</param>
        /// <returns>The borrowed UTF-8 text.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_entry_get_text")]
        internal static partial nint EntryText(nint entry);

        /// <summary>Finds a button by its response.</summary>
        /// <param name="dialog">The dialog.</param>
        /// <param name="response">The response identifier.</param>
        /// <returns>The response widget.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_dialog_get_widget_for_response")]
        internal static partial nint ResponseWidget(nint dialog, int response);

        /// <summary>Activates a button.</summary>
        /// <param name="button">The button.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_button_clicked")]
        internal static partial void ClickButton(nint button);

        /// <summary>Activates a widget, as when pressing Enter in an entry.</summary>
        /// <param name="widget">The widget.</param>
        /// <returns>Whether the widget was activated.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_activate")]
        internal static partial int ActivateWidget(nint widget);
    }
}
