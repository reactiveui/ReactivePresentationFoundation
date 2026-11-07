// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using Microsoft.Win32;
using TUnit.Assertions.Enums;

namespace RPF.Presentation.Tests;

/// <summary>Tests resolution of GTK folder-name entries.</summary>
public sealed class GtkFolderEntryResolverTests
{
    /// <summary>A relative folder name.</summary>
    private const string Child = "child";

    /// <summary>The chooser's folder name.</summary>
    private const string ChooserFolder = "chooser-folder";

    /// <summary>Relative names require a chooser folder instead of the process working directory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RelativeNamesRequireCurrentFolder()
    {
        var resolve = Resolver();
        var folder = Path.GetFullPath(ChooserFolder);
        await Assert.That(resolve(Child, null, false)).IsEmpty();
        await Assert.That(resolve(Child, string.Empty, false)).IsEmpty();
        await Assert.That(resolve(Child, folder, false)).IsEquivalentTo([Path.Combine(folder, Child)], CollectionOrdering.Matching);
        var existing = Path.GetTempPath();
        await Assert.That(resolve("..", existing, false)).IsEquivalentTo([Path.GetFullPath("..", existing)], CollectionOrdering.Matching);
    }

    /// <summary>Absolute names remain usable without a current folder.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AbsoluteNamesDoNotRequireCurrentFolder()
    {
        var resolve = Resolver();
        var first = Path.GetFullPath("first");
        var second = Path.GetFullPath("second");
        await Assert.That(resolve(first, null, false)).IsEquivalentTo([first], CollectionOrdering.Matching);
        await Assert.That(resolve($"\"{first}\" \"{second}\"", null, true)).IsEquivalentTo([first, second], CollectionOrdering.Matching);
    }

    /// <summary>Multiple names resolve atomically and respect the single-selection mode.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QuotedNamesRespectSelectionModeAndAvailableBase()
    {
        var resolve = Resolver();
        var first = Path.GetFullPath("first");
        var folder = Path.GetFullPath(ChooserFolder);
        var text = $"\"{first}\" \"{Child}\"";
        await Assert.That(resolve(text, null, true)).IsEmpty();
        await Assert.That(resolve(text, null, false)).IsEquivalentTo([first], CollectionOrdering.Matching);
        await Assert.That(resolve(text, folder, true)).IsEquivalentTo([first, Path.Combine(folder, Child)], CollectionOrdering.Matching);
    }

    /// <summary>Only children of the observed folder can establish the selection's navigation state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectionMustBelongToObservedFolder()
    {
        var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkFolderNameEntry", throwOnError: true)!;
        var check = type.GetMethod("IsChildSelection", BindingFlags.NonPublic | BindingFlags.Static)!
            .CreateDelegate<Func<string, List<string>, bool>>();
        var folder = Path.GetFullPath(ChooserFolder);
        var child = Path.Combine(folder, Child);
        var other = Path.GetFullPath("other-folder");
        await Assert.That(check(folder, [child])).IsTrue();
        await Assert.That(check(folder, [child + Path.DirectorySeparatorChar])).IsTrue();
        const int separatorCount = 2;
        var repeated = new string(Path.DirectorySeparatorChar, separatorCount);
        await Assert.That(check(folder + repeated, [child + repeated])).IsTrue();
        await Assert.That(check(folder + repeated, [Path.Combine(other, Child) + repeated])).IsFalse();
        await Assert.That(check(folder, [Path.Combine(other, Child)])).IsFalse();
        await Assert.That(check(folder, [child, Path.Combine(other, Child)])).IsFalse();
        await Assert.That(check(folder, [folder])).IsFalse();
    }

    /// <summary>Folder placeholders compare by folder identity while selection snapshots remain exact.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FolderPlaceholdersIgnoreRepeatedSeparators()
    {
        var assembly = typeof(OpenFolderDialog).Assembly;
        var entry = assembly.GetType("Microsoft.Win32.GtkFolderNameEntry", throwOnError: true)!;
        var empty = entry.GetMethod("IsEmptySelection", BindingFlags.NonPublic | BindingFlags.Static)!
            .CreateDelegate<Func<List<string>, string?, bool>>();
        var cleared = entry.GetMethod("MatchesClearedSelection", BindingFlags.NonPublic | BindingFlags.Static)!
            .CreateDelegate<Func<string, List<string>, List<string>, bool>>();
        var session = assembly.GetType("Microsoft.Win32.GtkFolderAcceptanceSession", throwOnError: true)!;
        var matches = session.GetMethod("SelectionMatches", BindingFlags.NonPublic | BindingFlags.Static)!
            .CreateDelegate<Func<string[], string[], string?, bool, bool>>();
        var placeholder = session.GetMethod("IsFolderPlaceholder", BindingFlags.NonPublic | BindingFlags.Static)!
            .CreateDelegate<Func<IReadOnlyList<string>, string?, bool>>();
        var folder = Path.GetFullPath(ChooserFolder);
        const int separatorCount = 2;
        var variant = folder + new string(Path.DirectorySeparatorChar, separatorCount);
        var child = Path.Combine(folder, Child);
        await Assert.That(empty([variant], folder)).IsTrue();
        await Assert.That(empty([child], folder)).IsFalse();
        await Assert.That(cleared(folder, [child], [variant])).IsTrue();
        await Assert.That(cleared(folder, [child], [child + Path.DirectorySeparatorChar])).IsFalse();
        await Assert.That(placeholder([variant], folder)).IsTrue();
        await Assert.That(placeholder([child], folder)).IsFalse();
        await Assert.That(matches([variant], [child], folder, true)).IsTrue();
        await Assert.That(matches([variant], [child], folder, false)).IsFalse();
    }

    /// <summary>Parent components follow actual directory links and cannot erase missing components.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnixParentComponentsFollowFilesystemTraversal()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Unix path traversal semantics require a Unix filesystem.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-entry-parent-");
        try
        {
            var elsewhere = Directory.CreateDirectory(Path.Combine(root.FullName, "elsewhere")).FullName;
            var deep = Directory.CreateDirectory(Path.Combine(elsewhere, "deep")).FullName;
            var expected = Directory.CreateDirectory(Path.Combine(elsewhere, Child)).FullName;
            _ = Directory.CreateDirectory(Path.Combine(root.FullName, Child));
            _ = Directory.CreateSymbolicLink(Path.Combine(root.FullName, "link"), deep);
            _ = Directory.CreateSymbolicLink(Path.Combine(elsewhere, "leaf"), expected);
            await File.WriteAllTextAsync(Path.Combine(root.FullName, "file"), string.Empty);
            _ = Directory.CreateSymbolicLink(Path.Combine(root.FullName, "dangling"), Path.Combine(root.FullName, "absent"));
            var resolve = Resolver();
            const string Typed = "link/../child";
            await Assert.That(resolve(Typed, root.FullName, false)).IsEquivalentTo([expected], CollectionOrdering.Matching);
            await Assert.That(resolve(Path.Combine(root.FullName, Typed), null, false)).IsEquivalentTo([expected], CollectionOrdering.Matching);
            await Assert.That(resolve("\"link/../child\" \"link/../leaf\"", root.FullName, true)).IsEquivalentTo([expected, Path.Combine(elsewhere, "leaf")], CollectionOrdering.Matching);
            await Assert.That(resolve("missing/../child", root.FullName, false)).IsEmpty();
            await Assert.That(resolve("file/../child", root.FullName, false)).IsEmpty();
            await Assert.That(resolve("dangling/../child", root.FullName, false)).IsEmpty();
            await Assert.That(resolve("link/./../deep/../child", root.FullName, false)).IsEquivalentTo([expected], CollectionOrdering.Matching);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Obtains the internal resolver without exposing a public API.</summary>
    /// <returns>The resolver delegate.</returns>
    private static Func<string, string?, bool, List<string>> Resolver() =>
        typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkFolderEntryResolver", throwOnError: true)!
            .GetMethod("Resolve", BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<Func<string, string?, bool, List<string>>>();
}
