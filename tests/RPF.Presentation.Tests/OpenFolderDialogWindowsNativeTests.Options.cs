// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks native directory hints, navigation, places and hidden items.</summary>
public sealed partial class OpenFolderDialogWindowsNativeTests
{
    /// <summary>InitialDirectory takes precedence over DefaultDirectory and the navigation root preserves WPF's parent-navigation behavior.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeInitialDirectoryAndNavigationRootAreApplied()
    {
        if (!Enabled())
        {
            Skip.Test(SkipReason);
            return;
        }

        var root = CreateFolders();
        try
        {
            var first = Path.Combine(root.FullName, FirstName);
            var second = Path.Combine(root.FullName, SecondName);
            var initial = await OnOwnerThread(() =>
            {
                var dialog = CreateDialog(first, "initial directory - accept current");
                dialog.DefaultDirectory = second;
                var result = dialog.ShowDialog();
                return (Result: result, Name: dialog.FolderName);
            });
            await Assert.That(initial.Result).IsTrue();
            await Assert.That(initial.Name).IsEqualTo(first);

            var navigation = await OnOwnerThread(() =>
            {
                var dialog = CreateDialog(root.FullName, "navigation root - try up then accept current");
                dialog.RootDirectory = root.FullName;
                var result = dialog.ShowDialog();
                return (Result: result, Name: dialog.FolderName);
            });
            await Assert.That(navigation.Result).IsTrue();

            // WPF 10.0.13 roots the navigation tree but still permits Alt+Up.
            await Assert.That(navigation.Name).IsEqualTo(root.Parent!.FullName);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Native custom places navigate to their target and hidden folders are available when explicitly requested.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeCustomPlacesAndHiddenFoldersAreAvailable()
    {
        if (!Enabled())
        {
            Skip.Test(SkipReason);
            return;
        }

        const string HiddenName = "hidden folder";
        var root = CreateFolders();
        try
        {
            var second = Path.Combine(root.FullName, SecondName);
            var hidden = root.CreateSubdirectory(HiddenName);
            hidden.Attributes |= FileAttributes.Hidden;
            var place = await OnOwnerThread(() =>
            {
                var dialog = CreateDialog(Path.Combine(root.FullName, FirstName), "custom place - open two folders shortcut then accept current");
                dialog.CustomPlaces.Add(new(second));
                dialog.CustomPlaces.Add(new(Path.Combine(root.FullName, "missing place")));
                dialog.CustomPlaces.Add(FileDialogCustomPlaces.Documents);
                var result = dialog.ShowDialog();
                return (Result: result, Name: dialog.FolderName);
            });
            await Assert.That(place.Result).IsTrue();
            await Assert.That(place.Name).IsEqualTo(second);

            var selected = await OnOwnerThread(() =>
            {
                var dialog = CreateDialog(root.FullName, "hidden items - select hidden folder");
                dialog.ShowHiddenItems = true;
                var result = dialog.ShowDialog();
                return (Result: result, Name: dialog.FolderName);
            });
            await Assert.That(selected.Result).IsTrue();
            await Assert.That(selected.Name).IsEqualTo(hidden.FullName);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
