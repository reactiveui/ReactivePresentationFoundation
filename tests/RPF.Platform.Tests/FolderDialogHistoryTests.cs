// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks client-specific folder-dialog history and initial folder selection.</summary>
public sealed class FolderDialogHistoryTests
{
    /// <summary>The initial hint used by ordering tests.</summary>
    private const string InitialHint = "initial";

    /// <summary>The default hint used by ordering tests.</summary>
    private const string DefaultHint = "fallback";

    /// <summary>The remembered hint used by ordering tests.</summary>
    private const string RememberedHint = "remembered";

    /// <summary>The default is resolved first, while initial and history retain selection priority.</summary>
    /// <param name="initialExists">Whether the explicit initial hint resolves.</param>
    /// <param name="rememberedExists">Whether the remembered hint resolves.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(true, true)]
    [Arguments(false, true)]
    [Arguments(false, false)]
    public async Task DefaultIsResolvedBeforeInitialWithoutChangingSelectionPriority(bool initialExists, bool rememberedExists)
    {
        const string Initial = InitialHint;
        const string Remembered = RememberedHint;
        const string Fallback = DefaultHint;
        var history = new FolderDialogHistory();
        var client = Guid.NewGuid();
        history.Remember(client, Remembered);
        var calls = new List<string?>();
        var result = history.ChooseInitial(client, Initial, Fallback, path =>
        {
            calls.Add(path);
            return path switch
            {
                Initial when initialExists => Initial,
                Remembered when rememberedExists => Remembered,
                Fallback => Fallback,
                _ => null,
            };
        });

        var withoutInitial = rememberedExists ? Remembered : Fallback;
        await Assert.That(result).IsEqualTo(initialExists ? Initial : withoutInitial);
        string?[] expected = initialExists ? [Fallback, Initial] : [Fallback, Initial, Remembered];
        await Assert.That(calls.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>A default resolution failure is observed before initial or history work.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultFailurePrecedesInitialResolution()
    {
        var expected = new IOException("default failed");
        var calls = new List<string?>();
        var observed = await Assert.That(() => new FolderDialogHistory().ChooseInitial(Guid.NewGuid(), InitialHint, DefaultHint, path =>
        {
            calls.Add(path);
            throw expected;
        })).Throws<IOException>();
        await Assert.That(observed).IsSameReferenceAs(expected);
        await Assert.That(calls.SequenceEqual([DefaultHint])).IsTrue();
    }

    /// <summary>Cancellation during default resolution stops initial and history work.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CancellationAfterDefaultSkipsInitialAndHistory()
    {
        var cancelled = false;
        var calls = new List<string?>();
        var result = new FolderDialogHistory().ChooseInitial(
            Guid.NewGuid(),
            InitialHint,
            DefaultHint,
            path =>
            {
                calls.Add(path);
                cancelled = true;
                return path;
            },
            () => cancelled);
        await Assert.That(result).IsNull();
        await Assert.That(calls.SequenceEqual([DefaultHint])).IsTrue();
    }

    /// <summary>Cancellation during an initial or remembered lookup discards its result.</summary>
    /// <param name="cancelDuringInitial">Whether cancellation occurs during the initial lookup.</param>
    /// <param name="found">Whether the cancelled lookup finds its directory.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(true, true)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(false, false)]
    public async Task CancellationDuringCandidateLookupDiscardsResult(bool cancelDuringInitial, bool found)
    {
        var history = new FolderDialogHistory();
        var client = Guid.NewGuid();
        history.Remember(client, RememberedHint);
        var cancelled = false;
        var calls = new List<string?>();
        var result = history.ChooseInitial(
            client,
            InitialHint,
            DefaultHint,
            path =>
            {
                calls.Add(path);
                if (path == (cancelDuringInitial ? InitialHint : RememberedHint))
                {
                    cancelled = true;
                    return found ? path : null;
                }

                return path == DefaultHint ? path : null;
            },
            () => cancelled);

        string?[] expected = cancelDuringInitial ? [DefaultHint, InitialHint] : [DefaultHint, InitialHint, RememberedHint];
        await Assert.That(result).IsNull();
        await Assert.That(calls.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Only null denotes an unresolved candidate; an empty resolved result remains selectable.</summary>
    /// <param name="emptyInitial">Whether the initial resolver returns an empty result.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmptyResolvedCandidateIsNotDiscarded(bool emptyInitial)
    {
        var result = new FolderDialogHistory().ChooseInitial(null, InitialHint, DefaultHint, path => path switch
        {
            InitialHint when emptyInitial => string.Empty,
            DefaultHint => string.Empty,
            _ => null,
        });
        await Assert.That(result).IsEqualTo(string.Empty);
    }

    /// <summary>Explicit startup hints use the Shell-visible prefix before validating the path.</summary>
    /// <param name="initial">Whether the hint is initial instead of default.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task StartupHintIgnoresTextAfterNull(bool initial)
    {
        using var folders = new TestFolders();
        var history = new FolderDialogHistory();
        var hint = $"{folders.Initial}\0\uD800";
        var result = history.ChooseInitial(null, initial ? hint : string.Empty, initial ? string.Empty : hint);
        await Assert.That(result).IsEqualTo(folders.Initial);
        const string invalid = "\uD800\0ignored";
        await Assert.That(() => history.ChooseInitial(null, initial ? invalid : string.Empty, initial ? string.Empty : invalid)).Throws<IOException>();
        var client = Guid.NewGuid();
        history.Remember(client, hint);
        await Assert.That(() => history.ChooseInitial(client, string.Empty, string.Empty)).Throws<IOException>();
    }

    /// <summary>An explicit existing initial directory overrides remembered and fallback folders.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExistingInitialDirectoryTakesPrecedence()
    {
        using var folders = new TestFolders();
        var history = new FolderDialogHistory();
        var client = Guid.NewGuid();
        history.Remember(client, [folders.Remembered]);

        var initial = Path.Combine(folders.Root, ".", InitialHint);
        var result = history.ChooseInitial(client, initial, folders.Fallback);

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

        await Assert.That(history.ChooseInitial(first, string.Empty, folders.Fallback)).IsEqualTo(folders.Remembered);
        await Assert.That(history.ChooseInitial(second, string.Empty, folders.Fallback)).IsEqualTo(folders.Initial);
        await Assert.That(otherHistory.ChooseInitial(first, string.Empty, folders.Fallback)).IsEqualTo(folders.Fallback);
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

        await Assert.That(history.ChooseInitial(Guid.Empty, string.Empty, folders.Fallback)).IsEqualTo(folders.Remembered);
        await Assert.That(history.ChooseInitial(null, string.Empty, folders.Fallback)).IsEqualTo(folders.Fallback);
    }

    /// <summary>Only the first selected folder is stored, and an empty selection leaves it intact.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FirstSelectionIsRememberedAndEmptySelectionDoesNotReplaceIt()
    {
        using var folders = new TestFolders();
        var history = new FolderDialogHistory();
        var client = Guid.NewGuid();
        history.Remember(client, [Path.Combine(folders.Root, ".", RememberedHint), folders.Initial]);
        history.Remember(client, []);

        await Assert.That(history.ChooseInitial(client, string.Empty, folders.Fallback)).IsEqualTo(folders.Remembered);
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

        await Assert.That(history.ChooseInitial(client, string.Empty, folders.Fallback)).IsEqualTo(folders.Initial);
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
        await Assert.That(history.ChooseInitial(client, string.Empty, folders.Fallback)).IsEqualTo(folders.Remembered);
        await Assert.That(() => history.TryAccept(client, [folders.Initial], static _ => throw new IOException("callback failed"))).Throws<IOException>();
        await Assert.That(history.ChooseInitial(client, string.Empty, folders.Fallback)).IsEqualTo(folders.Remembered);
        await Assert.That(history.TryAccept(client, [folders.Initial], static _ => true)).IsTrue();
        await Assert.That(history.ChooseInitial(client, string.Empty, folders.Fallback)).IsEqualTo(folders.Initial);
    }

    /// <summary>Closing the owner during acceptance never persists the tentative location.</summary>
    /// <param name="accept">Whether the selection callback accepts the value.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OwnerCloseDuringCallbackDoesNotUpdateHistory(bool accept)
    {
        using var folders = new TestFolders();
        using var closed = new CancellationTokenSource();
        var history = new FolderDialogHistory();
        var client = Guid.NewGuid();
        history.Remember(client, [folders.Remembered]);
        var called = false;
        var result = history.TryAccept(
            client,
            [folders.Initial],
            _ =>
            {
                called = true;
                closed.Cancel();
                return accept;
            },
            closed.Token);

        await Assert.That(called).IsTrue();
        await Assert.That(result).IsFalse();
        await Assert.That(history.ChooseInitial(client, string.Empty, folders.Fallback)).IsEqualTo(folders.Remembered);
    }

    /// <summary>An already closed owner prevents the callback from running.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ClosedOwnerSkipsAcceptance()
    {
        using var folders = new TestFolders();
        var called = false;
        var result = new FolderDialogHistory().TryAccept(
            Guid.NewGuid(),
            [folders.Initial],
            _ =>
            {
                called = true;
                return true;
            },
            new(true));
        await Assert.That(called).IsFalse();
        await Assert.That(result).IsFalse();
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
        await Assert.That(reopened.ChooseInitial(client, string.Empty, folders.Fallback)).IsEqualTo(folders.Remembered);
        await Assert.That(reopened.ChooseInitial(client, folders.Initial, folders.Fallback)).IsEqualTo(folders.Initial);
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

        await Assert.That(history.ChooseInitial(client, "\0", Path.Combine(folders.Root, ".", DefaultHint))).IsEqualTo(folders.Fallback);
        await Assert.That(history.ChooseInitial(client, file, missing)).IsNull();
        await Assert.That(history.ChooseInitial(client, missing, missing)).IsNull();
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

        await Assert.That(history.ChooseInitial(client, string.Empty, folders.Fallback)).IsEqualTo(folders.Fallback);
    }

    /// <summary>Directory hints follow Unix parent traversal before precedence is applied.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnixHintsFollowFilesystemTraversal()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Unix path traversal semantics require a Unix filesystem.");
            return;
        }

        using var folders = new TestFolders();
        var physical = Directory.CreateDirectory(Path.Combine(folders.Root, "physical")).FullName;
        var deep = Directory.CreateDirectory(Path.Combine(physical, "deep")).FullName;
        const string Destination = "destination";
        var target = Directory.CreateDirectory(Path.Combine(physical, Destination)).FullName;
        _ = Directory.CreateDirectory(Path.Combine(folders.Root, Destination));
        _ = Directory.CreateSymbolicLink(Path.Combine(folders.Root, "alias"), deep);
        var hint = Path.Combine(folders.Root, "alias", "..", Destination);
        var missing = Path.Combine(folders.Root, "missing", "..", Destination);
        var history = new FolderDialogHistory();
        var client = Guid.NewGuid();
        history.Remember(client, [hint]);

        // Parent traversal through the alias lands in the canonical directory, below /private/var on macOS.
        var physicalTarget = PhysicalPath.Resolve(target);
        await Assert.That(history.ChooseInitial(client, hint, folders.Fallback)).IsEqualTo(physicalTarget);
        await Assert.That(history.ChooseInitial(client, missing, folders.Fallback)).IsEqualTo(physicalTarget);
        await Assert.That(history.ChooseInitial(null, missing, hint)).IsEqualTo(physicalTarget);
        await Assert.That(history.ChooseInitial(null, missing, folders.Fallback)).IsEqualTo(folders.Fallback);
    }

    /// <summary>Creates isolated folders for history tests.</summary>
    private sealed class TestFolders : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="TestFolders"/> class.</summary>
        public TestFolders()
        {
            Root = Directory.CreateTempSubdirectory("rpf-folder-history-").FullName;
            Initial = Directory.CreateDirectory(Path.Combine(Root, InitialHint)).FullName;
            Remembered = Directory.CreateDirectory(Path.Combine(Root, RememberedHint)).FullName;
            Fallback = Directory.CreateDirectory(Path.Combine(Root, DefaultHint)).FullName;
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
