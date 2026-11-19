// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.OpenFolderManagedContract;

/// <summary>Compares common folder-dialog options with the WPF public contract.</summary>
public sealed class OpenFolderOptionContractTests
{
    /// <summary>Reset restores default option values after each one is changed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResetRestoresAllOptions()
    {
        var dialog = new OpenFolderDialog
        {
            AddToRecent = false,
            ClientGuid = Guid.NewGuid(),
            DefaultDirectory = "default",
            DereferenceLinks = false,
            FolderName = "folder",
            InitialDirectory = "initial",
            Multiselect = true,
            RootDirectory = "root",
            ShowHiddenItems = true,
            Title = "title",
            ValidateNames = false,
        };
        dialog.CustomPlaces.Add(new("place"));
        dialog.Reset();
        await Assert.That(dialog.AddToRecent).IsTrue();
        await Assert.That(dialog.ClientGuid).IsNull();
        await Assert.That(dialog.DefaultDirectory).IsEqualTo(string.Empty);
        await Assert.That(dialog.DereferenceLinks).IsTrue();
        await Assert.That(dialog.FolderName).IsEqualTo(string.Empty);
        await Assert.That(dialog.InitialDirectory).IsEqualTo(string.Empty);
        await Assert.That(dialog.Multiselect).IsFalse();
        await Assert.That(dialog.RootDirectory).IsEqualTo(string.Empty);
        await Assert.That(dialog.ShowHiddenItems).IsFalse();
        await Assert.That(dialog.Title).IsEqualTo(string.Empty);
        await Assert.That(dialog.ValidateNames).IsTrue();
        await Assert.That(dialog.CustomPlaces.Count).IsEqualTo(0);
    }

    /// <summary>Null text inputs read back as empty strings and a null places list remains null until reset.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullInputsAndPlacesFollowWpfContract()
    {
        var dialog = new OpenFolderDialog
        {
            DefaultDirectory = null!,
            InitialDirectory = null!,
            RootDirectory = null!,
            Title = null!,
            CustomPlaces = null!,
        };
        await Assert.That(dialog.DefaultDirectory).IsEqualTo(string.Empty);
        await Assert.That(dialog.InitialDirectory).IsEqualTo(string.Empty);
        await Assert.That(dialog.RootDirectory).IsEqualTo(string.Empty);
        await Assert.That(dialog.Title).IsEqualTo(string.Empty);
        await Assert.That(dialog.CustomPlaces).IsNull();
        dialog.Reset();
        await Assert.That(dialog.CustomPlaces).IsNotNull();
        await Assert.That(dialog.CustomPlaces.Count).IsEqualTo(0);
    }
}
