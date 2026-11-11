// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.OpenFolderManagedContract;

/// <summary>Characterizes the same public folder-dialog contract against WPF and RPF.</summary>
public sealed class OpenFolderManagedContractTests
{
    /// <summary>Assigning a name preserves its spelling without validating or normalizing it.</summary>
    /// <param name="name">The caller-supplied name.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("")]
    [Arguments("plain")]
    [Arguments(" leading and trailing ")]
    [Arguments("日本語 % folder")]
    [Arguments("name\0suffix")]
    public async Task AssignedNamesRemainVerbatimAcrossOptionChanges(string name)
    {
        var dialog = new OpenFolderDialog { FolderName = name };
        dialog.Multiselect = true;
        dialog.ValidateNames = false;
        dialog.DereferenceLinks = false;
        await Assert.That(dialog.FolderName).IsEqualTo(name);
        await Assert.That(dialog.FolderNames.Length).IsEqualTo(1);
        await Assert.That(dialog.FolderNames[0]).IsEqualTo(name);
        await Assert.That(dialog.SafeFolderName).IsEqualTo(name);
        await Assert.That(dialog.SafeFolderNames[0]).IsEqualTo(name);

        dialog.Multiselect = false;
        dialog.ValidateNames = true;
        var snapshot = dialog.FolderNames;
        snapshot[0] = "changed snapshot";
        await Assert.That(dialog.FolderName).IsEqualTo(name);
    }

    /// <summary>Safe names preserve lexical final components and do not resolve parent components.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SafeNamesDoNotNormalizePathsOrTrimEndingSeparators()
    {
        var dialog = new OpenFolderDialog { FolderName = Path.Combine("parent", "child", "..") };
        await Assert.That(dialog.SafeFolderName).IsEqualTo("..");
        await Assert.That(dialog.SafeFolderNames[0]).IsEqualTo("..");
        dialog.FolderName = Path.Combine("parent", "child") + Path.DirectorySeparatorChar;
        await Assert.That(dialog.SafeFolderName).IsEqualTo(string.Empty);
        await Assert.That(dialog.SafeFolderNames[0]).IsEqualTo(string.Empty);
        await Assert.That(dialog.FolderNames.Length).IsEqualTo(1);
    }

    /// <summary>Reset replaces the places collection without changing an application-owned prior collection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResetReplacesPlacesAndKeepsApplicationState()
    {
        var tag = new object();
        var place = new FileDialogCustomPlace("application-owned");
        var dialog = new OpenFolderDialog { Tag = tag, FolderName = "selected", Multiselect = true };
        var previous = dialog.CustomPlaces;
        previous.Add(place);
        dialog.Reset();
        await Assert.That(dialog.Tag).IsSameReferenceAs(tag);
        await Assert.That(dialog.CustomPlaces).IsNotSameReferenceAs(previous);
        await Assert.That(dialog.CustomPlaces.Count).IsEqualTo(0);
        await Assert.That(previous.Count).IsEqualTo(1);
        await Assert.That(previous[0]).IsSameReferenceAs(place);
        await Assert.That(dialog.FolderNames.Length).IsEqualTo(0);
        await Assert.That(dialog.Multiselect).IsFalse();
        var firstReset = dialog.CustomPlaces;
        dialog.Reset();
        await Assert.That(dialog.CustomPlaces).IsNotSameReferenceAs(firstReset);
    }

    /// <summary>Clearing a selection does not mutate arrays previously returned to application code.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearingSelectionKeepsPreviouslyReturnedArrays()
    {
        const string previous = "previous";
        var dialog = new OpenFolderDialog { FolderName = previous };
        var names = dialog.FolderNames;
        var safeNames = dialog.SafeFolderNames;
        dialog.FolderName = null!;
        await Assert.That(dialog.FolderName).IsEqualTo(string.Empty);
        await Assert.That(dialog.FolderNames.Length).IsEqualTo(0);
        await Assert.That(dialog.SafeFolderNames.Length).IsEqualTo(0);
        await Assert.That(names[0]).IsEqualTo(previous);
        await Assert.That(safeNames[0]).IsEqualTo(previous);
    }
}
