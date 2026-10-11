// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Verifies folder dialog behavior without displaying native UI.</summary>
public sealed class OpenFolderDialogTests
{
    /// <summary>Construction and reset restore WPF's common and folder-specific defaults.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResetRestoresDefaultsAndRetainsTagAndEventHandlers()
    {
        var dialog = new OpenFolderDialog();
        await VerifyDefaults(dialog);
        await Assert.That(typeof(OpenFolderDialog).IsSealed).IsTrue();
        await Assert.That(typeof(OpenFolderDialog).BaseType).IsEqualTo(typeof(CommonItemDialog));
        await Assert.That(typeof(OpenFolderDialog).GetEvent(nameof(OpenFolderDialog.FolderOk))!.EventHandlerType).IsEqualTo(typeof(CancelEventHandler));

        var calls = 0;
        dialog.FolderOk += (_, _) => calls++;
        dialog.FolderName = "folder";
        dialog.Multiselect = true;
        dialog.AddToRecent = false;
        dialog.DereferenceLinks = false;
        dialog.ShowHiddenItems = true;
        dialog.ValidateNames = false;
        dialog.ClientGuid = Guid.NewGuid();
        dialog.DefaultDirectory = "default";
        dialog.InitialDirectory = "initial";
        dialog.RootDirectory = "root";
        dialog.Title = "title";
        dialog.CustomPlaces = [new("place")];
        dialog.Tag = "retained";
        dialog.Reset();

        await VerifyDefaults(dialog);
        await Assert.That(dialog.Tag).IsEqualTo("retained");
        await Assert.That(Accept(dialog, ["selected"])).IsTrue();
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>A null name clears all names while an empty name is an explicit selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FolderNameNullAndEmptyHaveDistinctSelectionCounts()
    {
        var dialog = new OpenFolderDialog { FolderName = string.Empty };
        await Assert.That(dialog.FolderName).IsEqualTo(string.Empty);
        await Assert.That(dialog.FolderNames.Length).IsEqualTo(1);
        await Assert.That(dialog.SafeFolderNames.Length).IsEqualTo(1);
        await Assert.That(dialog.SafeFolderNames[0]).IsEqualTo(string.Empty);
        dialog.FolderName = null;
        await Assert.That(dialog.FolderName).IsEqualTo(string.Empty);
        await Assert.That(dialog.SafeFolderName).IsEqualTo(string.Empty);
        await Assert.That(dialog.FolderNames.Length).IsEqualTo(0);
        await Assert.That(dialog.SafeFolderNames.Length).IsEqualTo(0);

        dialog.Title = null;
        dialog.InitialDirectory = null;
        dialog.DefaultDirectory = null;
        dialog.RootDirectory = null;
        dialog.CustomPlaces = null;
        await Assert.That(dialog.Title).IsEqualTo(string.Empty);
        await Assert.That(dialog.InitialDirectory).IsEqualTo(string.Empty);
        await Assert.That(dialog.DefaultDirectory).IsEqualTo(string.Empty);
        await Assert.That(dialog.RootDirectory).IsEqualTo(string.Empty);
        await Assert.That(dialog.CustomPlaces).IsNull();
    }

    /// <summary>Selected name arrays are independent and safe names contain final path components.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FolderNamesReturnDefensiveCopiesAndSafeNames()
    {
        const string secondName = "second";
        const int expectedSelectionCount = 2;
        var dialog = new OpenFolderDialog { Multiselect = true };
        var first = Path.Combine("parent", "first");
        var second = Path.Combine("parent", secondName);
        var selected = new[] { first, second };
        await Assert.That(Accept(dialog, selected)).IsTrue();
        selected[0] = "changed input";
        var names = dialog.FolderNames;
        var safe = dialog.SafeFolderNames;
        await Assert.That(names.Length).IsEqualTo(expectedSelectionCount);
        await Assert.That(safe.Length).IsEqualTo(expectedSelectionCount);
        await Assert.That(dialog.FolderName).IsEqualTo(first);
        await Assert.That(dialog.SafeFolderName).IsEqualTo("first");
        await Assert.That(names[1]).IsEqualTo(second);
        await Assert.That(safe[1]).IsEqualTo(secondName);
        names[0] = "changed";
        safe[1] = "changed";
        await Assert.That(dialog.FolderNames[0]).IsEqualTo(first);
        await Assert.That(dialog.SafeFolderNames[1]).IsEqualTo(secondName);
        dialog.FolderName = first;
        await Assert.That(dialog.FolderNames.Length).IsEqualTo(1);
    }

    /// <summary>The debugging representation includes title and first folder.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ToStringIncludesTitleAndFolderName()
    {
        var dialog = new OpenFolderDialog();
        await Assert.That(dialog.ToString()).IsEqualTo("Microsoft.Win32.OpenFolderDialog: Title: , FolderName: ");
        dialog.Title = "Choose";
        dialog.FolderName = "selected";
        await Assert.That(dialog.ToString()).IsEqualTo("Microsoft.Win32.OpenFolderDialog: Title: Choose, FolderName: selected");
    }

    /// <summary>FolderOk observes tentative names and cancelled or throwing handlers restore the prior selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FolderOkSeesTentativeSelectionAndRollsBackOnCancellationOrException()
    {
        const string previousName = "previous";
        const string candidateName = "candidate";
        const int expectedSelectionCount = 2;
        var dialog = new OpenFolderDialog { FolderName = previousName };
        object? observedSender = null;
        string? observedName = null;
        var observedCount = 0;
        CancelEventHandler reject = (sender, args) =>
        {
            observedSender = sender;
            observedName = dialog.FolderName;
            observedCount = dialog.FolderNames.Length;
            args.Cancel = true;
        };
        dialog.FolderOk += reject;
        await Assert.That(Accept(dialog, [candidateName, "other"])).IsFalse();
        await Assert.That(observedSender).IsSameReferenceAs(dialog);
        await Assert.That(observedName).IsEqualTo(candidateName);
        await Assert.That(observedCount).IsEqualTo(expectedSelectionCount);
        await Assert.That(dialog.FolderName).IsEqualTo(previousName);
        await Assert.That(dialog.FolderNames.Length).IsEqualTo(1);
        dialog.FolderOk -= reject;
        CancelEventHandler throwing = static (_, _) => throw new IOException("handler failure");
        dialog.FolderOk += throwing;
        await Assert.That(() => Accept(dialog, [candidateName])).Throws<IOException>();
        await Assert.That(dialog.FolderName).IsEqualTo(previousName);
        dialog.FolderOk -= throwing;
        await Assert.That(Accept(dialog, [candidateName])).IsTrue();
        await Assert.That(dialog.FolderName).IsEqualTo(candidateName);
    }

    /// <summary>Checks the initial folder and common dialog property values.</summary>
    /// <param name="dialog">The dialog under test.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyDefaults(OpenFolderDialog dialog)
    {
        await Assert.That(dialog.FolderName).IsEqualTo(string.Empty);
        await Assert.That(dialog.FolderNames.Length).IsEqualTo(0);
        await Assert.That(dialog.SafeFolderName).IsEqualTo(string.Empty);
        await Assert.That(dialog.SafeFolderNames.Length).IsEqualTo(0);
        await Assert.That(dialog.Multiselect).IsFalse();
        await Assert.That(dialog.AddToRecent).IsTrue();
        await Assert.That(dialog.DereferenceLinks).IsTrue();
        await Assert.That(dialog.ValidateNames).IsTrue();
        await Assert.That(dialog.ShowHiddenItems).IsFalse();
        await Assert.That(dialog.ClientGuid).IsNull();
        await Assert.That(dialog.Title).IsEqualTo(string.Empty);
        await Assert.That(dialog.DefaultDirectory).IsEqualTo(string.Empty);
        await Assert.That(dialog.InitialDirectory).IsEqualTo(string.Empty);
        await Assert.That(dialog.RootDirectory).IsEqualTo(string.Empty);
        await Assert.That(dialog.CustomPlaces!.Count).IsEqualTo(0);
    }

    /// <summary>Invokes the managed selection transaction without displaying a dialog.</summary>
    /// <param name="dialog">The dialog under test.</param>
    /// <param name="names">The tentative selection.</param>
    /// <returns>Whether the selection was accepted.</returns>
    private static bool Accept(OpenFolderDialog dialog, string[] names)
    {
        try
        {
            return (bool)typeof(OpenFolderDialog).GetMethod("TryAccept", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(dialog, [names])!;
        }
        catch (TargetInvocationException exception)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException!).Throw();
            throw;
        }
    }
}
