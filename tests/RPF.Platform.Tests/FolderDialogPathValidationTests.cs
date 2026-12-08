// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks that folder paths cannot be redirected by UTF-16 replacement.</summary>
public sealed class FolderDialogPathValidationTests
{
    /// <summary>Malformed paths must fail before checking whether a directory exists.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UsedMalformedPathsThrow()
    {
        using var folders = new TestFolders();
        foreach (var invalid in new[] { "\uD800", "\uDC00" })
        {
            var path = Path.Combine(folders.Root, invalid);
            await Assert.That(() => new FolderDialogNameState(invalid, folders.Root)).Throws<IOException>();
            await Assert.That(() => new FolderDialogNameState($"{invalid}\0ignored", folders.Root)).Throws<IOException>();
            var entry = new FolderDialogNameState(string.Empty, folders.Root);
            entry.EntryChanged(invalid);
            await Assert.That(() => entry.TryResolve(folders.Root, [], out _)).Throws<IOException>();

            var edited = new FolderDialogNameState(folders.Valid, folders.Root);
            await Assert.That(() => edited.EntryChanged("other", path)).Throws<IOException>();
            await Assert.That(edited.Text).IsEqualTo(folders.Valid);

            var relative = new FolderDialogNameState("child", folders.Root);
            await Assert.That(() => relative.TryResolve(path, [], out _)).Throws<IOException>();

            var selection = new FolderDialogNameState(string.Empty, folders.Root);
            await Assert.That(() => selection.SelectionChanged(folders.Root, [path])).Throws<IOException>();
            await Assert.That(() => selection.FolderChanged(path)).Throws<IOException>();
            selection.SelectionChanged(folders.Root, [folders.Valid]);
            await Assert.That(() => selection.TryResolve(folders.Root, [path], out _)).Throws<IOException>();
            await Assert.That(() => selection.TryResolve(folders.Valid, [path], out _)).Throws<IOException>();
            await Assert.That(selection.TryResolve(folders.Root, [], out var previous)).IsTrue();
            await Assert.That(previous).IsEquivalentTo(new[] { folders.Valid });
            await Assert.That(() => FolderDialogSelection.ResolveLinks([path], true)).Throws<IOException>();

            var history = new FolderDialogHistory();
            await Assert.That(() => history.ChooseInitial(null, path, folders.Root)).Throws<IOException>();
            await Assert.That(() => history.ChooseInitial(null, string.Empty, path)).Throws<IOException>();
            var client = Guid.NewGuid();
            history.Remember(client, [path]);
            await Assert.That(() => history.ChooseInitial(client, string.Empty, folders.Root)).Throws<IOException>();
            await Assert.That(FolderDialogPlaces.Resolve([new FileDialogCustomPlace(path), new FileDialogCustomPlace(folders.Valid)])).IsEquivalentTo(new[] { folders.Valid });
            var place = new FolderDialogPlaceSnapshot(Guid.Empty, path, null);
            await Assert.That(FolderDialogPlaces.Resolve(place, folders.Root)).IsNull();
            await Assert.That(FolderDialogPlaces.ResolveCancellable(place, folders.Root, null, static () => false)).IsNull();
        }
    }

    /// <summary>Quoted multi-selection validates each path that will be used.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QuotedMalformedEntryThrows()
    {
        using var folders = new TestFolders();
        foreach (var invalid in new[] { "\uD800", "\uDC00" })
        {
            var state = new FolderDialogNameState(string.Empty, folders.Root, multiselect: true);
            state.EntryChanged($"\"valid\" \"{invalid}\"");
            await Assert.That(() => state.TryResolve(folders.Root, [], out _)).Throws<IOException>();
        }
    }

    /// <summary>The default is validated before higher priority startup directories.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MalformedDefaultIsRejectedBeforeInitialOrRememberedDirectory()
    {
        using var folders = new TestFolders();
        var history = new FolderDialogHistory();
        var invalid = Path.Combine(folders.Root, "\uD800");
        await Assert.That(() => history.ChooseInitial(null, folders.Valid, invalid)).Throws<IOException>();

        var client = Guid.NewGuid();
        history.Remember(client, [folders.Valid]);
        await Assert.That(() => history.ChooseInitial(client, string.Empty, invalid)).Throws<IOException>();
    }

    /// <summary>Replacement characters and valid surrogate pairs remain valid directory names.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValidUnicodePathsAreAccepted()
    {
        using var folders = new TestFolders();
        foreach (var name in new[] { "\uFFFD", "\U0001F600" })
        {
            var path = Directory.CreateDirectory(Path.Combine(folders.Root, name)).FullName;
            var state = new FolderDialogNameState(name, folders.Root);
            await Assert.That(state.TryResolve(folders.Root, [], out var names)).IsTrue();
            await Assert.That(names).IsEquivalentTo(new[] { path });
            await Assert.That(new FolderDialogHistory().ChooseInitial(null, path, string.Empty)).IsEqualTo(path);
            await Assert.That(new FolderDialogHistory().ChooseInitial(null, string.Empty, path)).IsEqualTo(path);
            await Assert.That(FolderDialogPlaces.Resolve([new FileDialogCustomPlace(path)])).IsEquivalentTo(new[] { path });
        }
    }

    /// <summary>On Unix, malformed names alias the replacement-character directory without validation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnixReplacementAliasIsRejectedIncludingQuotedLists()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Unix path encoding substitutes invalid UTF-16 with U+FFFD.");
            return;
        }

        using var folders = new TestFolders();
        _ = Directory.CreateDirectory(Path.Combine(folders.Root, "\uFFFD"));
        foreach (var invalid in new[] { "\uD800", "\uDC00" })
        {
            var path = Path.Combine(folders.Root, invalid);
            await Assert.That(Directory.Exists(path)).IsTrue();
            var state = new FolderDialogNameState(string.Empty, folders.Root);
            state.EntryChanged(invalid);
            await Assert.That(() => state.TryResolve(folders.Root, [], out _)).Throws<IOException>();
            var quoted = new FolderDialogNameState(string.Empty, folders.Root, multiselect: true);
            quoted.EntryChanged($"\"valid\" \"{invalid}\"");
            await Assert.That(() => quoted.TryResolve(folders.Root, [], out _)).Throws<IOException>();
            await Assert.That(() => new FolderDialogHistory().ChooseInitial(null, path, string.Empty)).Throws<IOException>();
            await Assert.That(() => new FolderDialogHistory().ChooseInitial(null, string.Empty, path)).Throws<IOException>();
            await Assert.That(FolderDialogPlaces.Resolve([new FileDialogCustomPlace(path), new FileDialogCustomPlace(folders.Valid)])).IsEquivalentTo(new[] { folders.Valid });
        }
    }

    /// <summary>Owns the temporary directories used by a test.</summary>
    private sealed class TestFolders : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="TestFolders"/> class.</summary>
        public TestFolders()
        {
            Root = Directory.CreateTempSubdirectory("rpf-folder-path-").FullName;
            Valid = Directory.CreateDirectory(Path.Combine(Root, "valid")).FullName;
        }

        /// <summary>Gets the temporary root.</summary>
        public string Root { get; }

        /// <summary>Gets an existing child directory.</summary>
        public string Valid { get; }

        /// <inheritdoc />
        public void Dispose() => Directory.Delete(Root, recursive: true);
    }
}
