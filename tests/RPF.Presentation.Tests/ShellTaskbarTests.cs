// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the taskbar item description, its thumbnail buttons, and the jump-list data types.</summary>
[NotInParallel]
public sealed class ShellTaskbarTests
{
    /// <summary>The task title used by the jump-list checks.</summary>
    private const string TaskTitle = "Open";

    /// <summary>The icon index used by the jump task checks.</summary>
    private const int IconIndex = 2;

    /// <summary>A thumbnail button is enabled, interactive and visible by default, and does not dismiss the thumbnail.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThumbButtonDefaultsAreEnabledInteractiveAndVisible()
    {
        var info = new ThumbButtonInfo();
        await Assert.That(info.IsEnabled).IsTrue();
        await Assert.That(info.IsInteractive).IsTrue();
        await Assert.That(info.DismissWhenClicked).IsFalse();
        await Assert.That(info.Visibility).IsEqualTo(Visibility.Visible);
    }

    /// <summary>A frozen thumbnail button rejects further changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenThumbButtonRejectsChanges()
    {
        var info = new ThumbButtonInfo();
        info.Freeze();
        await Assert.That(() => info.Description = "Next").Throws<InvalidOperationException>();
    }

    /// <summary>A taskbar item starts with no progress, a zero progress value and an empty set of thumbnail buttons.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TaskbarItemStartsWithDefaults()
    {
        var info = new TaskbarItemInfo();
        await Assert.That(info.ProgressState).IsEqualTo(TaskbarItemProgressState.None);
        await Assert.That(info.ProgressValue).IsEqualTo(0D);
        await Assert.That(info.ThumbButtonInfos).IsNotNull();
        await Assert.That(info.ThumbButtonInfos.Count).IsEqualTo(0);
    }

    /// <summary>A thumbnail button collection holds the buttons added to it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThumbButtonCollectionHoldsButtons()
    {
        var buttons = new ThumbButtonInfoCollection();
        var button = new ThumbButtonInfo();
        buttons.Add(button);
        await Assert.That(buttons.Count).IsEqualTo(1);
        await Assert.That(buttons[0]).IsSameReferenceAs(button);
    }

    /// <summary>The rejected-items event data exposes read-only copies of the items and the reasons it was created with, and refuses lists of different length.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectedItemsEventDataExposesReadOnlyCopies()
    {
        var task = new JumpTask { Title = TaskTitle };
        IList<JumpItem> items = [task];
        IList<JumpItemRejectionReason> reasons = [JumpItemRejectionReason.InvalidItem];
        var args = new JumpItemsRejectedEventArgs(items, reasons);
        items.Clear();
        await Assert.That(args.RejectedItems[0]).IsSameReferenceAs(task);
        await Assert.That(args.RejectionReasons[0]).IsEqualTo(JumpItemRejectionReason.InvalidItem);
        await Assert.That(args.RejectedItems.IsReadOnly).IsTrue();
        await Assert.That(() => new JumpItemsRejectedEventArgs(items, reasons)).Throws<ArgumentException>();
        await Assert.That(new JumpItemsRejectedEventArgs().RejectedItems.Count).IsEqualTo(0);
    }

    /// <summary>The removed-items event data exposes a read-only copy of the list it was created with, and the default constructor starts empty.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovedItemsEventDataExposesAReadOnlyCopy()
    {
        var task = new JumpTask { Title = TaskTitle };
        IList<JumpItem> items = [task];
        var args = new JumpItemsRemovedEventArgs(items);
        items.Clear();
        await Assert.That(args.RemovedItems[0]).IsSameReferenceAs(task);
        await Assert.That(args.RemovedItems.IsReadOnly).IsTrue();
        await Assert.That(new JumpItemsRemovedEventArgs().RemovedItems.Count).IsEqualTo(0);
    }

    /// <summary>A jump task keeps the values set on it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JumpTaskKeepsItsValues()
    {
        var task = new JumpTask { Title = TaskTitle, Arguments = "--new", IconResourceIndex = IconIndex };
        await Assert.That(task.Title).IsEqualTo(TaskTitle);
        await Assert.That(task.Arguments).IsEqualTo("--new");
        await Assert.That(task.IconResourceIndex).IsEqualTo(IconIndex);
    }

    /// <summary>A jump list keeps the items and category options it was created with.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JumpListKeepsItsConstructorOptions()
    {
        var list = new JumpList([new JumpTask { Title = TaskTitle }], true, false);
        await Assert.That(list.JumpItems.Count).IsEqualTo(1);
        await Assert.That(list.ShowFrequentCategory).IsTrue();
        await Assert.That(list.ShowRecentCategory).IsFalse();
    }

    /// <summary>Adding a null item to the recent category is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AddingNullRecentItemIsRejected()
    {
        await Assert.That(static () => JumpList.AddToRecentCategory((string)null!)).Throws<ArgumentNullException>();
    }
}
