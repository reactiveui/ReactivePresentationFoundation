// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks client-specific folder-dialog history and initial folder selection.</summary>
public sealed class FolderDialogHistoryTests
{
    /// <summary>An explicit existing initial directory overrides remembered and fallback folders.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExistingInitialDirectoryTakesPrecedence()
    {
        using var folders = new TestFolders();
        var history = new FolderDialogHistory();
        var client = Guid.NewGuid();
        history.Remember(client, [folders.Remembered]);

        var initial = Path.Combine(folders.Root, ".", "initial");
        var result = history.ChooseInitial(client, initial, folders.Fallback, folders.Root);

        await Assert.That(result).IsEqualTo(folders.Initial);
    }

    /// <summary>Each client and each history instance has its own remembered selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HistoryIsIsolatedByClientAndInstance()
    {
        using var folders = new TestFolders();
        var history = new FolderDialogHistory();
        var otherHistory = new FolderDialogHistory();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        history.Remember(first, [folders.Remembered]);
        history.Remember(second, [folders.Initial]);

        await Assert.That(history.ChooseInitial(first, string.Empty, folders.Fallback, folders.Root)).IsEqualTo(folders.Remembered);
        await Assert.That(history.ChooseInitial(second, string.Empty, folders.Fallback, folders.Root)).IsEqualTo(folders.Initial);
        await Assert.That(otherHistory.ChooseInitial(first, string.Empty, folders.Fallback, folders.Root)).IsEqualTo(folders.Fallback);
    }

    /// <summary>Guid.Empty is a valid client ID and null disables history.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyGuidHasHistoryButNullClientDoesNot()
    {
        using var folders = new TestFolders();
        var history = new FolderDialogHistory();
        history.Remember(Guid.Empty, [folders.Remembered]);
        history.Remember(null, [folders.Initial]);

        await Assert.That(history.ChooseInitial(Guid.Empty, string.Empty, folders.Fallback, folders.Root)).IsEqualTo(folders.Remembered);
        await Assert.That(history.ChooseInitial(null, string.Empty, folders.Fallback, folders.Root)).IsEqualTo(folders.Fallback);
    }

    /// <summary>Only the first selected folder is stored, and an empty selection leaves it intact.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FirstSelectionIsRememberedAndEmptySelectionDoesNotReplaceIt()
    {
        using var folders = new TestFolders();
        var history = new FolderDialogHistory();
        var client = Guid.NewGuid();
        history.Remember(client, [Path.Combine(folders.Root, ".", "remembered"), folders.Initial]);
        history.Remember(client, []);

        await Assert.That(history.ChooseInitial(client, string.Empty, folders.Fallback, folders.Root)).IsEqualTo(folders.Remembered);
    }

    /// <summary>A later selection replaces the previous remembered folder for the same client.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LaterSelectionReplacesHistory()
    {
        using var folders = new TestFolders();
        var history = new FolderDialogHistory();
        var client = Guid.NewGuid();
        history.Remember(client, [folders.Remembered]);
        history.Remember(client, [folders.Initial]);

        await Assert.That(history.ChooseInitial(client, string.Empty, folders.Fallback, folders.Root)).IsEqualTo(folders.Initial);
    }

    /// <summary>Rejected and throwing callbacks leave prior history intact; acceptance replaces it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OnlyAcceptedCallbacksUpdateHistory()
    {
        using var folders = new TestFolders();
        var history = new FolderDialogHistory();
        var client = Guid.NewGuid();
        history.Remember(client, [folders.Remembered]);
        await Assert.That(history.TryAccept(client, [folders.Initial], static _ => false)).IsFalse();
        await Assert.That(history.ChooseInitial(client, string.Empty, folders.Fallback, folders.Root)).IsEqualTo(folders.Remembered);
        await Assert.That(() => history.TryAccept(client, [folders.Initial], static _ => throw new IOException("callback failed"))).Throws<IOException>();
        await Assert.That(history.ChooseInitial(client, string.Empty, folders.Fallback, folders.Root)).IsEqualTo(folders.Remembered);
        await Assert.That(history.TryAccept(client, [folders.Initial], static _ => true)).IsTrue();
        await Assert.That(history.ChooseInitial(client, string.Empty, folders.Fallback, folders.Root)).IsEqualTo(folders.Initial);
    }

    /// <summary>Accepted selections survive a fresh history instance, while rejected selections do not.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PersistedHistoryChangesOnlyAfterAcceptance()
    {
        using var folders = new TestFolders();
        var client = Guid.NewGuid();
        var history = new FolderDialogHistory(new DialogClientStateStore(folders.Root, "history-test"));
        await Assert.That(history.TryAccept(client, [folders.Remembered], static _ => true)).IsTrue();
        await Assert.That(history.TryAccept(client, [folders.Initial], static _ => false)).IsFalse();

        var reopened = new FolderDialogHistory(new DialogClientStateStore(folders.Root, "history-test"));
        await Assert.That(reopened.ChooseInitial(client, string.Empty, folders.Fallback, folders.Root)).IsEqualTo(folders.Remembered);
        await Assert.That(reopened.ChooseInitial(client, folders.Initial, folders.Fallback, folders.Root)).IsEqualTo(folders.Initial);
    }

    /// <summary>Missing or invalid candidate directories are skipped in priority order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingAndInvalidCandidatesFallBackToExistingDirectory()
    {
        using var folders = new TestFolders();
        var history = new FolderDialogHistory();
        var client = Guid.NewGuid();
        var missing = Path.Combine(folders.Root, "missing");
        var file = Path.Combine(folders.Root, "file");
        await File.WriteAllTextAsync(file, string.Empty);
        history.Remember(client, [missing]);

        await Assert.That(history.ChooseInitial(client, "\0", Path.Combine(folders.Root, ".", "fallback"), folders.Root)).IsEqualTo(folders.Fallback);
        await Assert.That(history.ChooseInitial(client, file, missing, Path.Combine(folders.Root, "."))).IsEqualTo(folders.Root);
        await Assert.That(history.ChooseInitial(client, missing, missing, missing)).IsNull();
    }

    /// <summary>A remembered folder which is deleted is no longer a valid candidate.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeletedRememberedDirectoryFallsBack()
    {
        using var folders = new TestFolders();
        var history = new FolderDialogHistory();
        var client = Guid.NewGuid();
        history.Remember(client, [folders.Remembered]);
        Directory.Delete(folders.Remembered);

        await Assert.That(history.ChooseInitial(client, string.Empty, folders.Fallback, folders.Root)).IsEqualTo(folders.Fallback);
    }

    /// <summary>Creates isolated folders for history tests.</summary>
    private sealed class TestFolders : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="TestFolders"/> class.</summary>
        public TestFolders()
        {
            Root = Directory.CreateTempSubdirectory("rpf-folder-history-").FullName;
            Initial = Directory.CreateDirectory(Path.Combine(Root, "initial")).FullName;
            Remembered = Directory.CreateDirectory(Path.Combine(Root, "remembered")).FullName;
            Fallback = Directory.CreateDirectory(Path.Combine(Root, "fallback")).FullName;
        }

        /// <summary>Gets the owned temporary root.</summary>
        public string Root { get; }

        /// <summary>Gets the explicit initial directory.</summary>
        public string Initial { get; }

        /// <summary>Gets the directory to remember.</summary>
        public string Remembered { get; }

        /// <summary>Gets the fallback directory.</summary>
        public string Fallback { get; }

        /// <inheritdoc />
        public void Dispose() => Directory.Delete(Root, recursive: true);
    }
}
