// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using Microsoft.Win32;
using OperationsDashboard.App;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the dashboard folder chooser's shared dialog configuration.</summary>
public sealed class FolderDialogDemoTests
{
    /// <summary>The number of mixed and legacy shortcuts in the ordering test.</summary>
    private const int ExpectedOrderedPlaceCount = 8;

    /// <summary>The literal shortcut used by configuration checks.</summary>
    private const string Place = "place";

    /// <summary>A literal whitespace-only path.</summary>
    private const string WhitespacePlace = " ";

    /// <summary>The previous folder used by the veto checks.</summary>
    private const string PreviousName = "previous";

    /// <summary>The parent folder used by path checks.</summary>
    private const string ParentName = "parent";

    /// <summary>The first tentative folder name.</summary>
    private const string FirstName = "first";

    /// <summary>The second tentative folder name.</summary>
    private const string SecondName = "second";

    /// <summary>The internal acceptance method exercised by veto checks.</summary>
    private const string TryAcceptMethod = "TryAccept";

    /// <summary>Mixed shortcuts retain duplicates, known folders, and literal path whitespace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OrderedPlacesInterleaveMultipleKnownFoldersAndPaths()
    {
        var first = FileDialogCustomPlaces.Desktop.KnownFolder;
        var second = FileDialogCustomPlaces.Documents.KnownFolder;
        var text = $"known:{first}\r\npath: first \nknown:{second}\npath: \nknown:{first}\n";
        await Assert.That(FolderDialogDemo.TryParseOrderedPlaces(text, out var places, out var error)).IsTrue();
        await Assert.That(error).IsEqualTo(string.Empty);
        var empty = string.Empty;
        var options = new FolderDialogOptions(
            empty,
            empty,
            empty,
            empty,
            empty,
            Place,
            null,
            false,
            true,
            true,
            false,
            true,
            false,
            KnownFolder: Guid.Empty,
            AdditionalCustomPlaces: "legacy",
            OrderedCustomPlaces: places);
        var dialog = FolderDialogDemo.Create(options);
        await Assert.That(dialog.CustomPlaces.Count).IsEqualTo(ExpectedOrderedPlaceCount);
        await Assert.That(dialog.CustomPlaces[0].Path).IsEqualTo(Place);
        await Assert.That(dialog.CustomPlaces[1].Path).IsEqualTo("legacy");
        await Assert.That(dialog.CustomPlaces[2].KnownFolder).IsEqualTo(Guid.Empty);
        await Assert.That(dialog.CustomPlaces[3].KnownFolder).IsEqualTo(first);
        await Assert.That(dialog.CustomPlaces[4].Path).IsEqualTo(" first ");
        await Assert.That(dialog.CustomPlaces[5].KnownFolder).IsEqualTo(second);
        await Assert.That(dialog.CustomPlaces[6].Path).IsEqualTo(WhitespacePlace);
        await Assert.That(dialog.CustomPlaces[7].KnownFolder).IsEqualTo(first);
        await Assert.That(FolderDialogDemo.Create(options with { UseNullCustomPlaces = true }).CustomPlaces).IsNull();
    }

    /// <summary>Invalid mixed shortcuts identify the source line rather than silently dropping it.</summary>
    /// <param name="entry">The invalid entry.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("known:not-a-guid")]
    [Arguments("path:")]
    [Arguments("unprefixed")]
    public async Task OrderedPlacesRejectInvalidEntries(string entry)
    {
        await Assert.That(FolderDialogDemo.TryParseOrderedPlaces($"\n{entry}", out _, out var error)).IsFalse();
        await Assert.That(error.Contains("line 2", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Empty lines are ignored and prefixes are case insensitive.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OrderedPlacesAllowEmptyListAndCaseInsensitivePrefixes()
    {
        await Assert.That(FolderDialogDemo.TryParseOrderedPlaces("\r\n", out var empty, out _)).IsTrue();
        await Assert.That(empty.Count).IsEqualTo(0);
        await Assert.That(FolderDialogDemo.TryParseOrderedPlaces($"PATH:known:literal\nKNOWN:{Guid.Empty}", out var places, out _)).IsTrue();
        await Assert.That(places[0].Path).IsEqualTo("known:literal");
        await Assert.That(places[1].KnownFolder).IsEqualTo(Guid.Empty);
    }

    /// <summary>The laboratory applies all options and displays accepted selections.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreatesConfiguredDialogAndReportsSelection()
    {
        var client = Guid.NewGuid();
        var options = new FolderDialogOptions("Choose", "initial", "default", "root", "name", Place, client, true, false, false, true, false, false);
        var dialog = FolderDialogDemo.Create(options);
        await Assert.That(dialog.Title).IsEqualTo("Choose");
        await Assert.That(dialog.InitialDirectory).IsEqualTo("initial");
        await Assert.That(dialog.DefaultDirectory).IsEqualTo("default");
        await Assert.That(dialog.RootDirectory).IsEqualTo("root");
        await Assert.That(dialog.FolderName).IsEqualTo("name");
        await Assert.That(dialog.CustomPlaces[0].Path).IsEqualTo(Place);
        await Assert.That(dialog.ClientGuid).IsEqualTo(client);
        await Assert.That(dialog.Multiselect).IsTrue();
        await Assert.That(dialog.AddToRecent).IsFalse();
        await Assert.That(dialog.DereferenceLinks).IsFalse();
        await Assert.That(dialog.ShowHiddenItems).IsTrue();
        await Assert.That(dialog.ValidateNames).IsFalse();
        await Assert.That(FolderDialogDemo.Describe(true, dialog)).IsEqualTo($"Selected folders:{Environment.NewLine}name");
        await Assert.That(FolderDialogDemo.Describe(false, dialog)).IsEqualTo("Selection cancelled.");
    }

    /// <summary>A nonempty whitespace path remains a custom place rather than being discarded.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservesWhitespaceCustomPlace()
    {
        var options = new FolderDialogOptions(string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, WhitespacePlace, null, false, true, true, false, true, false);
        var dialog = FolderDialogDemo.Create(options);

        await Assert.That(dialog.CustomPlaces.Count).IsEqualTo(1);
        await Assert.That(dialog.CustomPlaces[0].Path).IsEqualTo(WhitespacePlace);
        dialog = FolderDialogDemo.Create(options with { CustomPlace = "line\nbreak" });
        await Assert.That(dialog.CustomPlaces.Count).IsEqualTo(1);
        await Assert.That(dialog.CustomPlaces[0].Path).IsEqualTo("line\nbreak");
    }

    /// <summary>Distinguishes the retained name from an accepted selection after cancellation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CancellationDisplaysRetainedFolderState()
    {
        var name = Path.Combine(ParentName, "child");
        var dialog = new OpenFolderDialog { FolderName = name };
        var expected = $"Folder name after cancellation: {name}{Environment.NewLine}Stored folder count: 1{Environment.NewLine}Safe name after cancellation: child";
        await Assert.That(FolderDialogDemo.Describe(false, dialog)).IsEqualTo("Selection cancelled.");
        await Assert.That(FolderDialogDemo.DescribeNames(false, dialog)).IsEqualTo(expected);
        dialog.FolderName = null;
        expected = $"Folder name after cancellation: {Environment.NewLine}Stored folder count: 0{Environment.NewLine}Safe name after cancellation: ";
        await Assert.That(FolderDialogDemo.DescribeNames(null, dialog)).IsEqualTo(expected);
    }

    /// <summary>Literal custom paths retain their order before a known-folder shortcut.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AddsKnownFolderAlongsideCustomPath()
    {
        const int expectedPlaceCount = 5;
        const string secondPlace = "additional path";
        const string thirdPlace = "third path";
        var identifier = Guid.NewGuid();
        var empty = string.Empty;
        const string additional = $"{secondPlace}\r\n{thirdPlace}\n \n\n";
        var options = new FolderDialogOptions(empty, empty, empty, empty, empty, Place, null, false, true, true, false, true, false, identifier, AdditionalCustomPlaces: additional);
        var dialog = FolderDialogDemo.Create(options);

        await Assert.That(dialog.CustomPlaces.Count).IsEqualTo(expectedPlaceCount);
        await Assert.That(dialog.CustomPlaces[0].Path).IsEqualTo(Place);
        await Assert.That(dialog.CustomPlaces[1].Path).IsEqualTo(secondPlace);
        await Assert.That(dialog.CustomPlaces[2].Path).IsEqualTo(thirdPlace);
        await Assert.That(dialog.CustomPlaces[3].Path).IsEqualTo(WhitespacePlace);
        await Assert.That(dialog.CustomPlaces[4].KnownFolder).IsEqualTo(identifier);
    }

    /// <summary>A null collection ignores configured places and reset creates an empty collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullCustomPlacesAreRestoredByReset()
    {
        var empty = string.Empty;
        var options = new FolderDialogOptions(empty, empty, empty, empty, empty, Place, null, false, true, true, false, true, false)
        {
            KnownFolder = Guid.NewGuid(),
            AdditionalCustomPlaces = "another",
            UseNullCustomPlaces = true,
        };
        var dialog = FolderDialogDemo.Create(options);

        await Assert.That(dialog.CustomPlaces).IsNull();
        dialog.Reset();
        await Assert.That(dialog.CustomPlaces).IsNotNull();
        await Assert.That(dialog.CustomPlaces).IsEmpty();
    }

    /// <summary>The opt-in veto rejects a tentative choice and preserves the prior name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectSelectionVetoesAndRestoresPreviousName()
    {
        var options = new FolderDialogOptions(string.Empty, string.Empty, string.Empty, string.Empty, PreviousName, string.Empty, null, false, true, true, false, true, true);
        var dialog = FolderDialogDemo.Create(options);
        var accept = dialog.GetType().GetMethod(TryAcceptMethod, BindingFlags.Instance | BindingFlags.NonPublic)!;
        var accepted = (bool)accept.Invoke(dialog, [new[] { "candidate" }])!;
        await Assert.That(accepted).IsFalse();
        await Assert.That(dialog.FolderName).IsEqualTo(PreviousName);
        await Assert.That(dialog.CustomPlaces.Count).IsEqualTo(0);
    }

    /// <summary>Callback output captures every tentative name and tag before veto rollback or retry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CallbackOutputCapturesTentativeSelectionBeforeRollbackAndRetry()
    {
        var empty = string.Empty;
        var options = new FolderDialogOptions(empty, empty, empty, empty, PreviousName, empty, null, true, true, true, false, true, false, RejectFirstSelection: true);
        var dialog = FolderDialogDemo.Create(options);
        dialog.Tag = "callback tag";
        var reports = new List<string>();
        dialog.FolderOk += (_, args) => reports.Add(FolderDialogDemo.DescribeAttempt(dialog, args.Cancel));
        var accept = dialog.GetType().GetMethod(TryAcceptMethod, BindingFlags.Instance | BindingFlags.NonPublic)!;
        var first = Path.Combine(ParentName, FirstName);
        var second = Path.Combine(ParentName, SecondName);
        await Assert.That((bool)accept.Invoke(dialog, [new[] { first, second }])!).IsFalse();
        await Assert.That(dialog.FolderName).IsEqualTo(PreviousName);
        await Assert.That(reports[0]).IsEqualTo(string.Join(
            Environment.NewLine,
            "Last FolderOk: vetoed",
            first,
            second,
            $"FolderName: {first}",
            "FolderNames:",
            first,
            second,
            "SafeFolderName: first",
            "SafeFolderNames:",
            FirstName,
            SecondName,
            "Tag: callback tag"));

        dialog.Tag = null;
        await Assert.That((bool)accept.Invoke(dialog, [new[] { second }])!).IsTrue();
        await Assert.That(reports[1]).IsEqualTo(string.Join(
            Environment.NewLine,
            "Last FolderOk: allowed",
            second,
            $"FolderName: {second}",
            "FolderNames:",
            second,
            "SafeFolderName: second",
            "SafeFolderNames:",
            SecondName,
            "Tag: "));
        await Assert.That(reports[0]).Contains("Tag: callback tag");
    }

    /// <summary>A one-time veto stays consumed after reset and a new dialog starts armed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectFirstSelectionAllowsRetry()
    {
        var empty = string.Empty;
        var options = new FolderDialogOptions(empty, empty, empty, empty, PreviousName, empty, null, false, true, true, false, true, false, RejectFirstSelection: true);
        var dialog = FolderDialogDemo.Create(options);
        var accept = dialog.GetType().GetMethod(TryAcceptMethod, BindingFlags.Instance | BindingFlags.NonPublic)!;

        await Assert.That((bool)accept.Invoke(dialog, [new[] { FirstName }])!).IsFalse();
        await Assert.That(dialog.FolderName).IsEqualTo(PreviousName);
        dialog.Reset();
        await Assert.That((bool)accept.Invoke(dialog, [new[] { SecondName }])!).IsTrue();
        await Assert.That(dialog.FolderName).IsEqualTo(SecondName);

        var fresh = FolderDialogDemo.Create(options);
        await Assert.That((bool)accept.Invoke(fresh, [new[] { FirstName }])!).IsFalse();
    }
}
