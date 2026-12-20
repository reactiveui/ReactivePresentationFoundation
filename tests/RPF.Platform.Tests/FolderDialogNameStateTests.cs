// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Platform.Tests;

/// <summary>Checks entry, selection and navigation behavior for folder dialogs.</summary>
public sealed class FolderDialogNameStateTests
{
    /// <summary>The first test directory name.</summary>
    private const string FirstName = "first";

    /// <summary>The second test directory name.</summary>
    private const string SecondName = "second";

    /// <summary>A quoted pair of test folder names.</summary>
    private const string QuotedPair = "\"first\" \"second\"";

    /// <summary>Entered and initial folder names resolve environment references.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnteredAndInitialNamesExpandEnvironmentVariables()
    {
        using var folders = new TestFolders();
        var variable = $"RPF_FOLDER_ENV_{Guid.NewGuid():N}";
        var token = $"%{variable}%";
        Environment.SetEnvironmentVariable(variable, folders.First);
        try
        {
            var hinted = new FolderDialogNameState(token, folders.Root);
            await Assert.That(hinted.TryResolve(folders.Root, [], out var names)).IsTrue();
            await Assert.That(names).IsEquivalentTo(new[] { folders.First });

            var edited = new FolderDialogNameState(string.Empty, folders.Root);
            edited.EntryChanged($"\"{token}\"");
            await Assert.That(edited.TryResolve(folders.Root, [], out names)).IsTrue();
            await Assert.That(names).IsEquivalentTo(new[] { folders.First });
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, null);
        }
    }

    /// <summary>Explicit native selections are not reinterpreted as environment references.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeSelectionKeepsLiteralEnvironmentSyntax()
    {
        using var folders = new TestFolders();
        var variable = $"RPF_FOLDER_ENV_{Guid.NewGuid():N}";
        var literal = Directory.CreateDirectory(Path.Combine(folders.Root, $"%{variable}%")).FullName;
        Environment.SetEnvironmentVariable(variable, folders.First);
        try
        {
            var state = new FolderDialogNameState(string.Empty, folders.Root);
            state.SelectionChanged(folders.Root, [literal]);
            await Assert.That(state.TryResolve(folders.Root, [literal], out var names)).IsTrue();
            await Assert.That(names).IsEquivalentTo(new[] { literal });
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, null);
        }
    }

    /// <summary>The initial folder notification keeps the hint and resolves it relative to the folder.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitialHintIsPreservedAndResolved()
    {
        using var folders = new TestFolders();
        var state = new FolderDialogNameState(FirstName, folders.Root);
        state.FolderChanged(folders.Root);
        state.SelectionChanged(folders.Root, [folders.Root]);
        await Assert.That(state.Text).IsEqualTo(FirstName);
        await Assert.That(state.TryResolve(folders.Root, [], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.First });
    }

    /// <summary>An initial name uses the same NUL-terminated prefix as the WPF Shell entry.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitialHintStopsAtEmbeddedNull()
    {
        using var folders = new TestFolders();
        var state = new FolderDialogNameState($"{FirstName}\0ignored", folders.Root);
        await Assert.That(state.Text).IsEqualTo(FirstName);
        await Assert.That(state.TryResolve(folders.Root, [], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.First });
        var leadingNull = new FolderDialogNameState("\0ignored", folders.Root);
        await Assert.That(leadingNull.Text).IsEqualTo(string.Empty);
    }

    /// <summary>An invalid suffix beyond NUL is not used as part of the initial name.</summary>
    /// <param name="suffix">The unpaired surrogate after the terminator.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("\uD800")]
    [Arguments("\uDC00")]
    public async Task InitialHintIgnoresInvalidSuffixAfterNull(string suffix)
    {
        using var folders = new TestFolders();
        var state = new FolderDialogNameState($"{FirstName}\0{suffix}", folders.Root);
        await Assert.That(state.Text).IsEqualTo(FirstName);
        await Assert.That(state.TryResolve(folders.Root, [], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.First });
    }

    /// <summary>A nil directory does not erase the hint, while the first navigation replaces it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FirstNavigationReplacesHintWhenInitialFolderIsUnknown()
    {
        using var folders = new TestFolders();
        var state = new FolderDialogNameState(FirstName, null);
        state.FolderChanged(null);
        await Assert.That(state.Text).IsEqualTo(FirstName);
        state.FolderChanged(folders.Root);
        await Assert.That(state.Text).IsEqualTo(Path.GetFileName(folders.Root));
        await Assert.That(state.TryResolve(folders.Root, [], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Root });
    }

    /// <summary>Editing overrides native selection and invalid paths are rejected without throwing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EditedEntryOverridesSelectionAndRejectsInvalidPaths()
    {
        using var folders = new TestFolders();
        var state = new FolderDialogNameState(string.Empty, folders.Root);
        state.SelectionChanged(folders.Root, [folders.First]);
        state.EntryChanged(SecondName);
        await Assert.That(state.TryResolve(folders.Root, [folders.First], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Second });
        state.EntryChanged("missing");
        await Assert.That(state.TryResolve(folders.Root, [], out names)).IsFalse();
        await Assert.That(names.Length).IsEqualTo(0);
        state.EntryChanged("\0");
        await Assert.That(state.TryResolve(folders.Root, [], out names)).IsFalse();
        state.EntryChanged(folders.First);
        await Assert.That(state.TryResolve(null, [], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.First });
        state.EntryChanged(FirstName);
        await Assert.That(state.TryResolve(null, [], out names)).IsFalse();
    }

    /// <summary>An empty edit resolves the current folder rather than a previous selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyEditSelectsCurrentFolder()
    {
        using var folders = new TestFolders();
        var state = new FolderDialogNameState(FirstName, folders.Root);
        state.SelectionChanged(folders.Root, [folders.First]);
        state.EntryChanged(string.Empty);
        await Assert.That(state.TryResolve(folders.Root, [folders.First], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Root });
    }

    /// <summary>Native multiselection is returned and a transient deselection retains it in the same folder.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectionAndTransientDeselectionKeepNativePaths()
    {
        using var folders = new TestFolders();
        var state = new FolderDialogNameState(string.Empty, folders.Root);
        state.FolderChanged(folders.Root);
        state.SelectionChanged(folders.Root, [folders.First, folders.Second]);
        await Assert.That(state.Text).IsEqualTo(QuotedPair);
        await Assert.That(state.TryResolve(folders.Root, [folders.First, folders.Second], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.First, folders.Second });
        state.SelectionChanged(folders.Root, []);
        await Assert.That(state.TryResolve(folders.Root, [], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.First, folders.Second });
        Directory.Delete(folders.Second);
        await Assert.That(state.TryResolve(folders.Root, [], out names)).IsFalse();
        await Assert.That(names.Length).IsEqualTo(0);
    }

    /// <summary>A transient current-folder report does not override the displayed selection at acceptance.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CurrentFolderReportRetainsSelectedChildren()
    {
        using var folders = new TestFolders();
        var state = new FolderDialogNameState(string.Empty, folders.Root, multiselect: true);
        state.SelectionChanged(folders.Root, [folders.First, folders.Second]);
        state.SelectionChanged(folders.Root, [folders.Root]);
        await Assert.That(state.Text).IsEqualTo(QuotedPair);
        await Assert.That(state.TryResolve(folders.Root, [folders.Root], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.First, folders.Second });
        await Assert.That(state.TryResolve(folders.Root, [folders.Second], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Second });
    }

    /// <summary>A native selection observed at acceptance is retained through transient reports.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AcceptanceRecordsNewerNativeSelectionForRetry()
    {
        using var folders = new TestFolders();
        var state = new FolderDialogNameState(string.Empty, folders.Root);
        state.SelectionChanged(folders.Root, [folders.First]);
        await Assert.That(state.TryResolve(folders.Root, [folders.Second], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Second });
        await Assert.That(state.Text).IsEqualTo(SecondName);
        await Assert.That(state.TryResolve(folders.Root, [], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Second });

        var missing = Path.Combine(folders.Root, "missing");
        await Assert.That(state.TryResolve(folders.Root, [missing], out names)).IsFalse();
        await Assert.That(state.Text).IsEqualTo(SecondName);
        await Assert.That(state.TryResolve(folders.Root, [folders.Root], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Second });
    }

    /// <summary>A newly selected child can be accepted before its selection notification arrives.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AcceptanceRecognizesChildBeforeSelectionNotification()
    {
        using var folders = new TestFolders();
        var child = Directory.CreateDirectory(Path.Combine(folders.Second, FirstName)).FullName;
        var state = new FolderDialogNameState(string.Empty, folders.Root);
        state.FolderChanged(folders.Second);
        await Assert.That(state.TryResolve(folders.Second, [child], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { child });
        await Assert.That(state.Text).IsEqualTo(FirstName);
        await Assert.That(state.TryResolve(folders.Second, [], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { child });

        var stale = new FolderDialogNameState(string.Empty, folders.Root);
        stale.FolderChanged(folders.Second);
        await Assert.That(stale.TryResolve(folders.Second, [folders.First], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Second });

        var invalid = new FolderDialogNameState(string.Empty, folders.Root);
        invalid.FolderChanged(folders.Second);
        await Assert.That(invalid.TryResolve(folders.Second, [Path.Combine(folders.Second, "absent-child")], out names)).IsFalse();
        await Assert.That(invalid.Text).IsEqualTo(SecondName);
        await Assert.That(invalid.TryResolve(folders.Second, [], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Second });

        var hinted = new FolderDialogNameState(FirstName, folders.Root);
        await Assert.That(hinted.TryResolve(folders.Root, [folders.Second], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Second });
        await Assert.That(hinted.Text).IsEqualTo(SecondName);

        var edited = new FolderDialogNameState(FirstName, folders.Root);
        edited.EntryChanged(FirstName, folders.Root);
        await Assert.That(edited.TryResolve(folders.Root, [folders.Second], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.First });
    }

    /// <summary>Initial resolved alias targets are accepted whether or not their selection notification has arrived.</summary>
    /// <param name="hint">The initial folder-name hint.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("")]
    [Arguments("hint")]
    public async Task InitialResolvedAliasCanBeAcceptedBeforeNotification(string hint)
    {
        using var folders = new TestFolders();
        var hinted = Directory.CreateDirectory(Path.Combine(folders.First, "hint")).FullName;
        var state = new FolderDialogNameState(hint, folders.First, allowResolvedInitialSelection: true);
        var snapshot = state.Snapshot();
        await Assert.That(snapshot.TryResolve(folders.First, [folders.Second], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Second });
        await Assert.That(snapshot.TryResolve(folders.First, [], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Second });
        var notified = new FolderDialogNameState(hint, folders.First, allowResolvedInitialSelection: true);
        notified.SelectionChanged(folders.First, [folders.Second]);
        await Assert.That(notified.TryResolve(folders.First, [folders.Second], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Second });

        var unresolved = new FolderDialogNameState(hint, folders.First);
        await Assert.That(unresolved.TryResolve(folders.First, [folders.Second], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { hint.Length == 0 ? folders.First : hinted });

        var invalid = new FolderDialogNameState(hint, folders.First, allowResolvedInitialSelection: true);
        await Assert.That(invalid.TryResolve(folders.First, [Path.Combine(folders.Root, "absent-alias-target")], out names)).IsFalse();
        await Assert.That(invalid.TryResolve(folders.First, [], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { hint.Length == 0 ? folders.First : hinted });
    }

    /// <summary>Resolved-alias discovery does not override an edit, current-folder fallback, or later navigation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResolvedInitialAliasDoesNotOverrideOtherEntryStates()
    {
        const int ExpectedSelectionCount = 2;
        using var folders = new TestFolders();
        var hinted = Directory.CreateDirectory(Path.Combine(folders.First, "hint")).FullName;
        var fallback = new FolderDialogNameState("hint", folders.First, allowResolvedInitialSelection: true);
        await Assert.That(fallback.TryResolve(folders.First, [folders.First], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { hinted });
        var relative = new FolderDialogNameState("hint", folders.First, allowResolvedInitialSelection: true);
        await Assert.That(relative.TryResolve(folders.First, ["relative-native-path"], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { hinted });

        var edited = new FolderDialogNameState(string.Empty, folders.First, allowResolvedInitialSelection: true);
        edited.EntryChanged("hint", folders.First);
        await Assert.That(edited.TryResolve(folders.First, [folders.Second], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { hinted });

        var navigated = new FolderDialogNameState(string.Empty, folders.Root, allowResolvedInitialSelection: true);
        navigated.FolderChanged(folders.First);
        await Assert.That(navigated.TryResolve(folders.First, [folders.Second], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.First });
        await Assert.That(navigated.TryResolve(folders.First, [folders.First, hinted], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.First });

        var multiple = new FolderDialogNameState(string.Empty, folders.First, multiselect: true, allowResolvedInitialSelection: true);
        await Assert.That(multiple.TryResolve(folders.First, [folders.Second, hinted], out names)).IsTrue();
        await Assert.That(names.Length).IsEqualTo(ExpectedSelectionCount);
        await Assert.That(names[0]).IsEqualTo(folders.Second);
        await Assert.That(names[1]).IsEqualTo(hinted);
    }

    /// <summary>A current-folder path in a multi-selection is not mistaken for the single-folder fallback.</summary>
    /// <param name="folderFirst">Whether the current folder is the first selected path.</param>
    /// <param name="external">Whether the other path is outside the displayed folder.</param>
    /// <param name="resolveAliases">Whether the panel resolves aliases.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, true, true)]
    [Arguments(false, true, true)]
    [Arguments(true, false, true)]
    [Arguments(false, false, true)]
    [Arguments(true, false, false)]
    [Arguments(false, false, false)]
    public async Task InitialMixedSelectionDoesNotDependOnNotificationOrder(bool folderFirst, bool external, bool resolveAliases)
    {
        const int ExpectedCount = 2;
        using var folders = new TestFolders();
        var child = Directory.CreateDirectory(Path.Combine(folders.First, "child")).FullName;
        var other = external ? folders.Second : child;
        string[] selection = folderFirst ? [folders.First, other] : [other, folders.First];
        var before = new FolderDialogNameState(string.Empty, folders.First, multiselect: true, allowResolvedInitialSelection: resolveAliases);
        var notified = new FolderDialogNameState(string.Empty, folders.First, multiselect: true, allowResolvedInitialSelection: resolveAliases);
        notified.SelectionChanged(folders.First, selection);
        await Assert.That(before.TryResolve(folders.First, selection, out var first)).IsTrue();
        await Assert.That(notified.TryResolve(folders.First, selection, out var second)).IsTrue();
        await Assert.That(first.Length).IsEqualTo(ExpectedCount);
        await Assert.That(second.Length).IsEqualTo(ExpectedCount);
        await Assert.That(first[0]).IsEqualTo(selection[0]);
        await Assert.That(first[1]).IsEqualTo(selection[1]);
        await Assert.That(second[0]).IsEqualTo(selection[0]);
        await Assert.That(second[1]).IsEqualTo(selection[1]);
    }

    /// <summary>Quoted names resolve according to the multi-selection option.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QuotedMultipleNamesResolveAsOneSelection()
    {
        using var folders = new TestFolders();
        var state = new FolderDialogNameState(string.Empty, folders.Root, multiselect: true);
        state.EntryChanged(QuotedPair);
        await Assert.That(state.TryResolve(folders.Root, [], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.First, folders.Second });
        state.EntryChanged("\"first\" \"missing\"");
        await Assert.That(state.TryResolve(folders.Root, [], out names)).IsFalse();
        await Assert.That(names).IsEmpty();
        var single = new FolderDialogNameState(string.Empty, folders.Root);
        single.EntryChanged(QuotedPair);
        await Assert.That(single.TryResolve(folders.Root, [], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.First });
        single.EntryChanged("\"second\"");
        await Assert.That(single.TryResolve(folders.Root, [], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Second });
        single.EntryChanged("\"first\" \"missing\"");
        await Assert.That(single.TryResolve(folders.Root, [], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.First });
    }

    /// <summary>An escaped Unix directory name remains accessible without changing WPF quoted-list semantics.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EscapedQuotedDirectoryIsNotSplit()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Windows directory names cannot contain quotation marks.");
            return;
        }

        using var folders = new TestFolders();
        var directory = Directory.CreateDirectory(Path.Combine(folders.Root, QuotedPair)).FullName;
        var state = new FolderDialogNameState(QuotedPair, folders.Root, multiselect: true);
        await Assert.That(state.TryResolve(folders.Root, [], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.First, folders.Second });
        state.EntryChanged("\"\\\"first\\\" \\\"second\\\"\"");
        await Assert.That(state.TryResolve(folders.Root, [], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { directory });
    }

    /// <summary>Navigating clears the selected child and resolves the destination itself.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NavigationResetsEntryAndSelection()
    {
        using var folders = new TestFolders();
        var state = new FolderDialogNameState(FirstName, folders.Root);
        state.FolderChanged(folders.Root);
        state.SelectionChanged(folders.Root, [folders.First]);
        state.FolderChanged(folders.Second);
        await Assert.That(state.Text).IsEqualTo(SecondName);
        await Assert.That(state.TryResolve(folders.Second, [], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Second });
        var root = Path.GetPathRoot(folders.Root)!;
        state.FolderChanged(root);
        await Assert.That(state.Text).IsEqualTo(root);
    }

    /// <summary>Acceptance observes navigation even if the directory notification has not yet arrived.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AcceptanceReconcilesNavigationBeforeNotification()
    {
        using var folders = new TestFolders();
        var sameName = Directory.CreateDirectory(Path.Combine(folders.Second, FirstName)).FullName;
        var state = new FolderDialogNameState(string.Empty, folders.Root);
        state.SelectionChanged(folders.Root, [folders.First]);
        await Assert.That(state.TryResolve(folders.Second, [], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Second });
        await Assert.That(state.Text).IsEqualTo(SecondName);

        var selected = new FolderDialogNameState(FirstName, folders.Root);
        var child = Path.Combine(folders.Second, FirstName);
        await Assert.That(selected.TryResolve(folders.Second, [child], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { child });

        state.SelectionChanged(folders.Root, [folders.First]);
        await Assert.That(state.TryResolve(folders.Second, [sameName], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { sameName });
        await Assert.That(state.Text).IsEqualTo(FirstName);
    }

    /// <summary>A known selection from the preceding folder cannot replace the new folder when paths are unresolved.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnresolvedPreviousSelectionDoesNotOverrideNavigation()
    {
        using var folders = new TestFolders();
        var child = Directory.CreateDirectory(Path.Combine(folders.Second, FirstName)).FullName;
        var state = new FolderDialogNameState(string.Empty, folders.Root, multiselect: true, trackStaleSelection: true);
        state.SelectionChanged(folders.Root, [folders.First]);
        state.FolderChanged(folders.Second);
        state.SelectionChanged(folders.Second, [folders.First]);
        await Assert.That(state.Text).IsEqualTo(SecondName);
        await Assert.That(state.TryResolve(folders.Second, [folders.First], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Second });

        state.SelectionChanged(folders.Second, [child]);
        state.SelectionChanged(folders.Second, [child, folders.First]);
        await Assert.That(state.Text).IsEqualTo(FirstName);
        var snapshot = state.Snapshot();
        await Assert.That(snapshot.TryResolve(folders.Second, [child, folders.First], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { child });
        await Assert.That(snapshot.TryResolve(folders.Second, [], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { child });
        state.EntryChanged(FirstName, folders.Second);
        state.SelectionChanged(folders.Second, [folders.First]);
        await Assert.That(state.TryResolve(folders.Second, [folders.First], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { child });
    }

    /// <summary>Navigation observed at acceptance filters only known stale unresolved paths.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AcceptanceFiltersKnownPreviousSelectionWithoutRejectingResolvedAliases()
    {
        using var folders = new TestFolders();
        var state = new FolderDialogNameState(string.Empty, folders.Root, trackStaleSelection: true);
        state.SelectionChanged(folders.Root, [folders.First]);
        await Assert.That(state.TryResolve(folders.Second, [folders.First], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Second });

        var callbackFirst = new FolderDialogNameState(string.Empty, folders.Root, trackStaleSelection: true);
        callbackFirst.SelectionChanged(folders.Root, [folders.First]);
        callbackFirst.SelectionChanged(folders.Second, [folders.First]);
        await Assert.That(callbackFirst.Text).IsEqualTo(SecondName);
        await Assert.That(callbackFirst.TryResolve(folders.Second, [folders.First], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Second });

        var resolved = new FolderDialogNameState(string.Empty, folders.Root);
        resolved.SelectionChanged(folders.Root, [folders.First]);
        await Assert.That(resolved.TryResolve(folders.Second, [folders.First], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.First });
    }

    /// <summary>Navigation observed at acceptance replaces an older hint or edit.</summary>
    /// <param name="edited">Whether the entry was edited in the old folder.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AcceptanceReconcilesNavigationForOlderEntry(bool edited)
    {
        using var folders = new TestFolders();
        _ = Directory.CreateDirectory(Path.Combine(folders.Second, FirstName));
        var state = new FolderDialogNameState(FirstName, folders.Root);
        if (edited)
        {
            state.EntryChanged(FirstName);
        }

        await Assert.That(state.TryResolve(folders.Second, [], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Second });
        await Assert.That(state.Text).IsEqualTo(SecondName);
    }

    /// <summary>An edit made after navigation survives its delayed directory notification.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EditInNewFolderSurvivesDelayedNavigation()
    {
        using var folders = new TestFolders();
        var nested = Directory.CreateDirectory(Path.Combine(folders.Second, FirstName)).FullName;
        var state = new FolderDialogNameState(string.Empty, folders.Root);
        state.EntryChanged(FirstName, folders.Second);
        await Assert.That(state.TryResolve(folders.Second, [], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { nested });
        state.FolderChanged(folders.Second);
        await Assert.That(state.Text).IsEqualTo(FirstName);
        await Assert.That(state.TryResolve(folders.Second, [], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { nested });

        var notifiedFirst = new FolderDialogNameState(string.Empty, folders.Root);
        notifiedFirst.EntryChanged(FirstName, folders.Second);
        notifiedFirst.FolderChanged(folders.Second);
        await Assert.That(notifiedFirst.Text).IsEqualTo(FirstName);
        await Assert.That(notifiedFirst.TryResolve(folders.Second, [], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { nested });
    }

    /// <summary>A child selection in the destination survives its delayed folder notification.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectionInNewFolderSurvivesDelayedNavigation()
    {
        using var folders = new TestFolders();
        var nested = Directory.CreateDirectory(Path.Combine(folders.Second, FirstName)).FullName;
        var state = new FolderDialogNameState(string.Empty, folders.Root);
        state.SelectionChanged(folders.Second, [nested]);
        state.FolderChanged(folders.Second);
        await Assert.That(state.Text).IsEqualTo(FirstName);
        await Assert.That(state.TryResolve(folders.Second, [], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { nested });

        state.FolderChanged(folders.Root);
        await Assert.That(state.Text).IsEqualTo(Path.GetFileName(folders.Root));
        await Assert.That(state.TryResolve(folders.Root, [], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Root });
    }

    /// <summary>Transient selection reports do not prevent a pending navigation from clearing an old hint.</summary>
    /// <param name="currentFolderReported">Whether the destination itself is reported as selected.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TransientSelectionDoesNotHideNavigation(bool currentFolderReported)
    {
        using var folders = new TestFolders();
        var state = new FolderDialogNameState(FirstName, folders.Root);
        state.SelectionChanged(folders.Second, currentFolderReported ? [folders.Second] : []);
        state.FolderChanged(folders.Second);
        await Assert.That(state.Text).IsEqualTo(SecondName);
        await Assert.That(state.TryResolve(folders.Second, [], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Second });
    }

    /// <summary>Acceptance with an initially unknown folder follows the normal first-navigation behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AcceptanceReconcilesInitiallyUnknownFolder()
    {
        using var folders = new TestFolders();
        var state = new FolderDialogNameState(FirstName, null);
        await Assert.That(state.TryResolve(folders.Root, [], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Root });
        await Assert.That(state.Text).IsEqualTo(Path.GetFileName(folders.Root));

        var edited = new FolderDialogNameState(string.Empty, null);
        edited.EntryChanged(FirstName, folders.Root);
        await Assert.That(edited.TryResolve(folders.Root, [], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.First });
    }

    /// <summary>Navigation replaces an untouched initial hint with the destination.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NavigationReplacesInitialHint()
    {
        using var folders = new TestFolders();
        var state = new FolderDialogNameState(FirstName, folders.Root);
        state.FolderChanged(folders.Root);
        state.FolderChanged(folders.Second);
        await Assert.That(state.Text).IsEqualTo(SecondName);
        await Assert.That(state.TryResolve(folders.Second, [], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { folders.Second });
    }

    /// <summary>Typed parent components follow directory links before validating the folder.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnixTypedParentsFollowFilesystemTraversal()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Unix path traversal semantics require a Unix filesystem.");
            return;
        }

        using var folders = new TestFolders();
        var elsewhere = Directory.CreateDirectory(Path.Combine(folders.Root, "elsewhere")).FullName;
        var deep = Directory.CreateDirectory(Path.Combine(elsewhere, "deep")).FullName;
        var expected = Directory.CreateDirectory(Path.Combine(elsewhere, FirstName)).FullName;
        _ = Directory.CreateSymbolicLink(Path.Combine(folders.Root, "link"), deep);
        _ = Directory.CreateSymbolicLink(Path.Combine(elsewhere, "leaf"), expected);
        var state = new FolderDialogNameState(string.Empty, folders.Root, multiselect: true);

        // Parent traversal through the link lands in the canonical directory, below /private/var on macOS.
        var physicalExpected = PhysicalPath.Resolve(expected);
        var physicalLeaf = PhysicalPath.Combine(elsewhere, "leaf");
        state.EntryChanged("link/../first");
        await Assert.That(state.TryResolve(folders.Root, [], out var names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { physicalExpected });
        state.EntryChanged("\"link/../first\" \"link/../leaf\"");
        await Assert.That(state.TryResolve(folders.Root, [], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { physicalExpected, physicalLeaf });
        state.EntryChanged("missing/../first");
        await Assert.That(state.TryResolve(folders.Root, [], out names)).IsFalse();
    }

    /// <summary>Owns the temporary folders used by a test.</summary>
    private sealed class TestFolders : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="TestFolders"/> class.</summary>
        public TestFolders()
        {
            Root = Directory.CreateTempSubdirectory("rpf-folder-name-").FullName;
            First = Directory.CreateDirectory(Path.Combine(Root, FirstName)).FullName;
            Second = Directory.CreateDirectory(Path.Combine(Root, SecondName)).FullName;
        }

        /// <summary>Gets the temporary root.</summary>
        public string Root { get; }

        /// <summary>Gets the first child folder.</summary>
        public string First { get; }

        /// <summary>Gets the second child folder.</summary>
        public string Second { get; }

        /// <inheritdoc />
        public void Dispose() => Directory.Delete(Root, recursive: true);
    }
}
