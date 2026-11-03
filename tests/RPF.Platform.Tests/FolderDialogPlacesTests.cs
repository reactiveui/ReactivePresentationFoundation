// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks resolution of native folder-dialog custom places.</summary>
public sealed class FolderDialogPlacesTests
{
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
        var root = Directory.CreateTempSubdirectory("rpf-folder-places-");
        try
        {
            var first = Directory.CreateDirectory(Path.Combine(root.FullName, "first")).FullName;
            var second = Directory.CreateDirectory(Path.Combine(root.FullName, "second")).FullName;
            var file = Path.Combine(root.FullName, "file");
            await File.WriteAllTextAsync(file, string.Empty);
            var result = FolderDialogPlaces.Resolve([
                new FileDialogCustomPlace(second),
                new FileDialogCustomPlace(Path.Combine(root.FullName, "missing")),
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

    /// <summary>Relative paths become absolute for native URL creation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RelativeDirectoryBecomesAbsolute()
    {
        var root = Directory.CreateTempSubdirectory("rpf-folder-places-");
        try
        {
            var relative = Path.GetRelativePath(Environment.CurrentDirectory, root.FullName);
            var result = FolderDialogPlaces.Resolve([new FileDialogCustomPlace(relative)]);
            await Assert.That(result).IsEquivalentTo(new[] { root.FullName });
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
