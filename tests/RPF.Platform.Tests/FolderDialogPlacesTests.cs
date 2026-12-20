// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;
using TUnit.Assertions.Enums;

namespace RPF.Platform.Tests;

/// <summary>Checks resolution of native folder-dialog custom places.</summary>
public sealed class FolderDialogPlacesTests
{
    /// <summary>Prefix for temporary shortcut fixtures.</summary>
    private const string TempPrefix = "rpf-folder-places-";

    /// <summary>Unicode directory used to test traversal.</summary>
    private const string Destination = "目的地-é";

    /// <summary>Name of the symbolic-link fixture.</summary>
    private const string Alias = "alias";

    /// <summary>Name of the final symbolic link.</summary>
    private const string FinalLink = "final-link";

    /// <summary>Name of the ordinary destination fixture.</summary>
    private const string SimpleDestination = "destination";

    /// <summary>Name of a missing directory.</summary>
    private const string Missing = "missing";

    /// <summary>Custom places use only the prefix visible to a native Shell string.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PlaceUsesPrefixBeforeNull()
    {
        var root = Path.GetTempPath();
        var place = new FolderDialogPlaceSnapshot(Guid.Empty, $"{root}\0\uD800", null);
        await Assert.That(FolderDialogPlaces.Resolve(place, root)).IsEqualTo(root);
        await Assert.That(FolderDialogPlaces.ResolveCancellable(place, root, null, static () => false)).IsEqualTo(root);
        var empty = new FolderDialogPlaceSnapshot(Guid.Empty, "\0\uD800", null);
        await Assert.That(FolderDialogPlaces.Resolve(empty, root)).IsNull();
    }

    /// <summary>Absolute places and relative hints follow physical parent traversal.</summary>
    /// <param name="absolute">Whether to check absolute places rather than relative hints.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnixParentTraversalUsesPhysicalDirectory(bool absolute)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Unix path traversal semantics require a Unix filesystem.");
            return;
        }

        var root = Directory.CreateTempSubdirectory(TempPrefix);
        try
        {
            var physical = Directory.CreateDirectory(Path.Combine(root.FullName, "physical")).FullName;
            var deep = Directory.CreateDirectory(Path.Combine(physical, "deep")).FullName;
            var destination = Directory.CreateDirectory(Path.Combine(physical, Destination)).FullName;
            var sibling = Directory.CreateDirectory(Path.Combine(root.FullName, Destination)).FullName;
            _ = Directory.CreateSymbolicLink(Path.Combine(root.FullName, Alias), deep);
            var finalLink = Path.Combine(physical, FinalLink);
            _ = Directory.CreateSymbolicLink(finalLink, destination);
            var traversal = Path.Combine(root.FullName, Alias, "..", Destination);
            var linkedTraversal = Path.Combine(root.FullName, Alias, "..", FinalLink);

            // Parent traversal through the alias lands in the canonical directory, below /private/var on macOS.
            var physicalDestination = PhysicalPath.Combine(physical, Destination);
            var physicalFinalLink = PhysicalPath.Combine(physical, FinalLink);
            if (!absolute)
            {
                await Assert.That(FolderDialogPlaces.ResolveHint(Path.Combine(Alias, "..", Destination), root.FullName)).IsEqualTo(physicalDestination);
                await Assert.That(FolderDialogPlaces.ResolveHint(Path.Combine(Alias, "..", FinalLink), root.FullName)).IsEqualTo(physicalFinalLink);
                return;
            }

            var result = FolderDialogPlaces.Resolve([new(traversal), new(sibling), new(linkedTraversal), new(traversal)]);
            await Assert.That(result).IsEquivalentTo([physicalDestination, sibling, physicalFinalLink, physicalDestination], CollectionOrdering.Matching);
            var snapshotPath = Path.Combine(root.FullName, Alias, "..", Destination);
            var snapshotLink = Path.Combine(root.FullName, Alias, "..", FinalLink);
            await Assert.That(FolderDialogPlaces.Resolve(new(Guid.Empty, snapshotPath, null), root.FullName)).IsEqualTo(physicalDestination);
            await Assert.That(FolderDialogPlaces.Resolve(new(Guid.Empty, snapshotLink, null), root.FullName)).IsEqualTo(physicalFinalLink);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A missing intermediate directory cannot be erased by a later parent component.</summary>
    /// <param name="absolute">Whether to check an absolute place rather than a relative hint.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnixMissingIntermediateIsNotNormalizedAway(bool absolute)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Unix path traversal semantics require a Unix filesystem.");
            return;
        }

        var root = Directory.CreateTempSubdirectory(TempPrefix);
        try
        {
            var destination = Directory.CreateDirectory(Path.Combine(root.FullName, SimpleDestination)).FullName;
            var anchored = Path.Combine(root.FullName, Missing, "..", SimpleDestination);
            if (absolute)
            {
                await Assert.That(FolderDialogPlaces.Resolve([new(anchored)])).IsEmpty();
                await Assert.That(FolderDialogPlaces.Resolve(new(Guid.Empty, anchored, null), root.FullName)).IsNull();
            }
            else
            {
                await Assert.That(FolderDialogPlaces.ResolveHint(Path.Combine(Missing, "..", SimpleDestination), root.FullName)).IsNull();
            }

            await Assert.That(Directory.Exists(destination)).IsTrue();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A null list and unresolved identifiers produce no shortcuts.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingAndUnknownPlacesAreIgnored()
    {
        await Assert.That(FolderDialogPlaces.Resolve(null)).IsEmpty();
        await Assert.That(FolderDialogPlaces.Resolve([new FileDialogCustomPlace(Guid.NewGuid()), new FileDialogCustomPlace(Guid.Empty), new FileDialogCustomPlace(string.Empty)])).IsEmpty();
    }

    /// <summary>Literal directories retain their order and duplicates, while files and missing paths are omitted.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExistingDirectoriesRetainOrderAndDuplicates()
    {
        var root = Directory.CreateTempSubdirectory(TempPrefix);
        try
        {
            var first = Directory.CreateDirectory(Path.Combine(root.FullName, "first")).FullName;
            var second = Directory.CreateDirectory(Path.Combine(root.FullName, "second")).FullName;
            var file = Path.Combine(root.FullName, "file");
            await File.WriteAllTextAsync(file, string.Empty);
            var result = FolderDialogPlaces.Resolve([
                new FileDialogCustomPlace(second),
                new FileDialogCustomPlace(Path.Combine(root.FullName, Missing)),
                new FileDialogCustomPlace(file),
                new FileDialogCustomPlace(first),
                new FileDialogCustomPlace(second),
            ]);

            await Assert.That(result).IsEquivalentTo(new[] { second, first, second });
            await Assert.That(result[0]).IsEqualTo(second);
            await Assert.That(result[1]).IsEqualTo(first);
            await Assert.That(result[2]).IsEqualTo(second);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Relative initial-directory hints become absolute for native URL creation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RelativeDirectoryBecomesAbsolute()
    {
        var root = Directory.CreateTempSubdirectory(TempPrefix);
        try
        {
            var relative = Path.GetRelativePath(Environment.CurrentDirectory, root.FullName);
            var result = FolderDialogPlaces.ResolveHint(relative, Environment.CurrentDirectory);
            await Assert.That(result).IsEqualTo(root.FullName);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Known folders use the configured platform path only when it exists.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KnownFoldersUseExistingPlatformDirectories()
    {
        var expected = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments, Environment.SpecialFolderOption.DoNotVerify);
        var result = FolderDialogPlaces.Resolve([FileDialogCustomPlaces.Documents]);
        if (Directory.Exists(expected))
        {
            await Assert.That(result).IsEquivalentTo(new[] { expected });
        }
        else
        {
            await Assert.That(result).IsEmpty();
        }
    }

    /// <summary>A null entry follows WPF's null-reference behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullEntryThrows()
    {
        await Assert.That(static () => FolderDialogPlaces.Resolve([null!])).Throws<NullReferenceException>();
    }

    /// <summary>Menu selection excludes its title and maps duplicate names by their position.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MenuSelectionUsesTheChosenPlace()
    {
        const int SecondItem = 2;
        const int PastLastItem = 3;
        string[] places = ["/first/shared", "/second/shared"];
        await Assert.That(FolderDialogPlaces.Select(places, 0)).IsNull();
        await Assert.That(FolderDialogPlaces.Select(places, -1)).IsNull();
        await Assert.That(FolderDialogPlaces.Select(places, 1)).IsEqualTo(places[0]);
        await Assert.That(FolderDialogPlaces.Select(places, SecondItem)).IsEqualTo(places[1]);
        await Assert.That(FolderDialogPlaces.Select(places, PastLastItem)).IsNull();
    }
}
