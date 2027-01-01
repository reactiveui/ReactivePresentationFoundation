// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;
using RPF.Platform.MacOS;
using TUnit.Assertions.Enums;

namespace RPF.Platform.Tests;

/// <summary>Exercises the accepted-folder transaction without modifying system history.</summary>
public sealed class MacFolderOptionsTests
{
    /// <summary>The first accepted path.</summary>
    private const string Primary = "/data/été";

    /// <summary>The second accepted path.</summary>
    private const string Other = "/data/other";

    /// <summary>The panel keeps its startup values and does not let reentrant work redirect the selection.</summary>
    /// <param name="recent">Whether the user opted into recent folders.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ClientHistoryAndRecentFoldersAreIndependent(bool recent)
    {
        var client = Guid.NewGuid();
        var dialog = new OpenFolderDialog
        {
            ClientGuid = client,
            AddToRecent = recent,
            Title = "Choose",
            FolderName = Primary,
            RootDirectory = Other,
            Multiselect = true,
            DereferenceLinks = false,
            ShowHiddenItems = true,
        };
        var options = new MacFolderOptions(dialog);
        const string History = "history";
        var calls = new List<string>();
        dialog.AddToRecent = !recent;
        dialog.ClientGuid = null;
        var completed = options.Complete(dialog, [Primary, Other], Commit, calls.Add, CancellationToken.None);

        bool Commit()
        {
            calls.Add(History);
            dialog.FolderName = Other;
            return true;
        }

        await Assert.That(completed).IsTrue();
        await Assert.That(dialog.FolderName).IsEqualTo(Primary);
        await Assert.That(options.Client).IsEqualTo(client);
        await Assert.That(options.FolderName).IsEqualTo(Primary);
        await Assert.That(options.Title).IsEqualTo("Choose");
        await Assert.That(options.RootDirectory).IsEqualTo(Other);
        await Assert.That(options.Multiselect).IsTrue();
        await Assert.That(options.DereferenceLinks).IsFalse();
        await Assert.That(options.ShowHiddenItems).IsTrue();
        string[] expected = recent ? [History, Other, Primary] : [History];
        await Assert.That(calls).IsEquivalentTo(expected, CollectionOrdering.Matching);
    }

    /// <summary>A failed history write or owner cancellation prevents all recent-item writes.</summary>
    /// <param name="before">Whether closure precedes history persistence.</param>
    /// <param name="during">Whether closure occurs while history is being persisted.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(false, false)]
    public async Task UncommittedSelectionIsNeverPublished(bool before, bool during)
    {
        using var closing = new CancellationTokenSource();
        if (before)
        {
            await closing.CancelAsync();
        }

        var dialog = new OpenFolderDialog();
        var options = new MacFolderOptions(dialog);
        var called = false;
        var recent = new List<string>();
        var completed = options.Complete(dialog, [Primary], Commit, recent.Add, closing.Token);

        bool Commit()
        {
            called = true;
            if (during)
            {
                closing.Cancel();
            }

            return during;
        }

        await Assert.That(completed).IsFalse();
        await Assert.That(called).IsEqualTo(!before);
        await Assert.That(recent).IsEmpty();
    }

    /// <summary>Default settings publish accepted folders without requiring an explicit client identifier.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultDialogRegistersTheAcceptedFolder()
    {
        var dialog = new OpenFolderDialog();
        var options = new MacFolderOptions(dialog);
        var recent = new List<string>();
        var completed = options.Complete(dialog, [Primary], static () => true, recent.Add, CancellationToken.None);
        await Assert.That(completed).IsTrue();
        await Assert.That(options.Client).IsNull();
        await Assert.That(recent.Count).IsEqualTo(1);
        await Assert.That(recent[0]).IsEqualTo(Primary);
    }
}
