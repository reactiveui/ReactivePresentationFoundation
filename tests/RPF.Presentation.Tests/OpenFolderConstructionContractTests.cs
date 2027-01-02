// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.OpenFolderManagedContract;

/// <summary>Compares construction and application-owned dialog state against WPF.</summary>
public sealed class OpenFolderConstructionContractTests
{
    /// <summary>A newly constructed dialog exposes the common and folder-specific defaults.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstructionUsesDefaultOptionsAndIndependentPlaces()
    {
        var dialog = new OpenFolderDialog();
        var other = new OpenFolderDialog();

        await Assert.That(dialog.AddToRecent).IsTrue();
        await Assert.That(dialog.ClientGuid).IsNull();
        await Assert.That(dialog.DefaultDirectory).IsEqualTo(string.Empty);
        await Assert.That(dialog.DereferenceLinks).IsTrue();
        await Assert.That(dialog.FolderName).IsEqualTo(string.Empty);
        await Assert.That(dialog.FolderNames.Length).IsEqualTo(0);
        await Assert.That(dialog.SafeFolderName).IsEqualTo(string.Empty);
        await Assert.That(dialog.SafeFolderNames.Length).IsEqualTo(0);
        await Assert.That(dialog.InitialDirectory).IsEqualTo(string.Empty);
        await Assert.That(dialog.Multiselect).IsFalse();
        await Assert.That(dialog.RootDirectory).IsEqualTo(string.Empty);
        await Assert.That(dialog.ShowHiddenItems).IsFalse();
        await Assert.That(dialog.Title).IsEqualTo(string.Empty);
        await Assert.That(dialog.ValidateNames).IsTrue();
        await Assert.That(dialog.CustomPlaces).IsNotNull();
        await Assert.That(dialog.CustomPlaces.Count).IsEqualTo(0);
        await Assert.That(dialog.CustomPlaces).IsNotSameReferenceAs(other.CustomPlaces);
    }

    /// <summary>The debugging text reflects current title and folder name, including after reset.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ToStringReflectsCurrentValuesAndReset()
    {
        const string empty = "Microsoft.Win32.OpenFolderDialog: Title: , FolderName: ";
        var dialog = new OpenFolderDialog();
        await Assert.That(dialog.ToString()).IsEqualTo(empty);

        dialog.Title = "Choose a folder";
        dialog.FolderName = "selected";
        await Assert.That(dialog.ToString()).IsEqualTo("Microsoft.Win32.OpenFolderDialog: Title: Choose a folder, FolderName: selected");

        dialog.Title = null!;
        dialog.FolderName = null!;
        await Assert.That(dialog.ToString()).IsEqualTo(empty);

        dialog.Title = "another title";
        dialog.FolderName = "another folder";
        dialog.Reset();
        await Assert.That(dialog.ToString()).IsEqualTo(empty);
    }

    /// <summary>Replacing places retains the caller's list until reset without mutating it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AssignedPlacesRemainCallerOwnedAcrossReset()
    {
        var dialog = new OpenFolderDialog();
        var original = dialog.CustomPlaces;
        var first = new FileDialogCustomPlace("first");
        var second = new FileDialogCustomPlace("second");
        var assigned = new List<FileDialogCustomPlace> { first };

        dialog.CustomPlaces = assigned;
        await Assert.That(dialog.CustomPlaces).IsSameReferenceAs(assigned);
        assigned.Add(second);
        const int PlaceCount = 2;
        await Assert.That(dialog.CustomPlaces.Count).IsEqualTo(PlaceCount);
        await Assert.That(dialog.CustomPlaces[1]).IsSameReferenceAs(second);
        _ = dialog.CustomPlaces.Remove(first);
        await Assert.That(assigned.Count).IsEqualTo(1);
        await Assert.That(assigned[0]).IsSameReferenceAs(second);
        await Assert.That(original.Count).IsEqualTo(0);

        dialog.Reset();
        await Assert.That(dialog.CustomPlaces).IsNotSameReferenceAs(assigned);
        await Assert.That(dialog.CustomPlaces).IsNotSameReferenceAs(original);
        await Assert.That(dialog.CustomPlaces.Count).IsEqualTo(0);
        await Assert.That(assigned.Count).IsEqualTo(1);
        await Assert.That(assigned[0]).IsSameReferenceAs(second);
    }
}
