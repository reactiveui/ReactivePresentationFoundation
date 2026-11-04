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

        state.SelectionChanged(folders.Root, [folders.First]);
        await Assert.That(state.TryResolve(folders.Second, [sameName], out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo(new[] { sameName });
        await Assert.That(state.Text).IsEqualTo(FirstName);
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
