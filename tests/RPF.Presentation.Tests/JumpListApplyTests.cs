// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that <see cref="JumpList"/> validates, groups, orders and reports its items against the backend as WPF does.</summary>
[NotInParallel]
public sealed class JumpListApplyTests
{
    /// <summary>The title of the first task.</summary>
    private const string First = "First";

    /// <summary>The title of the second task.</summary>
    private const string Second = "Second";

    /// <summary>The title of the third task.</summary>
    private const string Third = "Third";

    /// <summary>The name of a custom category.</summary>
    private const string Category = "Projects";

    /// <summary>The number of items in the checks that reject two items.</summary>
    private const int TwoItems = 2;

    /// <summary>The number of items in the checks that reject three items.</summary>
    private const int ThreeItems = 3;

    /// <summary>The reasons of three items that are all invalid.</summary>
    private static readonly JumpItemRejectionReason[] ThreeInvalid = [JumpItemRejectionReason.InvalidItem, JumpItemRejectionReason.InvalidItem, JumpItemRejectionReason.InvalidItem];

    /// <summary>Without a backend every item is rejected as invalid and the list is emptied, as WPF does on a Windows version without jump lists.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WithoutBackendEveryItemIsRejected()
    {
        var previous = PresentationRuntime.JumpListBackend;
        PresentationRuntime.JumpListBackend = null;
        JumpItemsRejectedEventArgs? args = null;
        var list = new JumpList([new JumpTask { Title = First }, new JumpTask { Title = Second }], false, false);
        list.JumpItemsRejected += (_, e) => args = e;
        try
        {
            list.Apply();
        }
        finally
        {
            PresentationRuntime.JumpListBackend = previous;
        }

        await Assert.That(list.JumpItems.Count).IsEqualTo(0);
        await Assert.That(args).IsNotNull();
        await Assert.That(args!.RejectedItems.Count).IsEqualTo(TwoItems);
        await Assert.That(args.RejectionReasons[0]).IsEqualTo(JumpItemRejectionReason.InvalidItem);
    }

    /// <summary>Items are grouped into the tasks category and the custom categories, categories reach the backend bottom-up, and the list keeps its order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ItemsAreGroupedAndKeepTheirOrder()
    {
        var backend = new FakeJumpListBackend();
        var one = new JumpTask { Title = First };
        var two = new JumpTask { Title = Second, CustomCategory = Category };
        var three = new JumpTask { Title = Third };
        var list = new JumpList([one, two, three], true, true);
        WithBackend(backend, list.Apply);

        var session = backend.Sessions[0];
        await Assert.That(session.Committed).IsTrue();
        await Assert.That(session.Frequent).IsTrue();
        await Assert.That(session.Recent).IsTrue();
        await Assert.That(session.Categories.Count).IsEqualTo(TwoItems);
        await Assert.That(session.Categories[0].Name).IsEqualTo(Category);
        await Assert.That(session.Categories[1].Name).IsNull();
        await Assert.That(session.Categories[1].Items).IsEquivalentTo(new JumpItem[] { one, three });
        await Assert.That(list.JumpItems).IsEquivalentTo(new JumpItem[] { one, three, two });
    }

    /// <summary>Null items, missing paths and untitled tasks in a category are rejected as invalid; an untitled task in the tasks category is a separator and stays.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidItemsAreRejectedAndSeparatorsStay()
    {
        var backend = new FakeJumpListBackend();
        var separator = new JumpTask();
        var missingTitle = new JumpTask { CustomCategory = Category };
        var missingPath = new JumpPath { Path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")) };
        var good = new JumpTask { Title = First };
        var list = new JumpList([separator, null!, missingTitle, missingPath, good], false, false);
        JumpItemsRejectedEventArgs? args = null;
        list.JumpItemsRejected += (_, e) => args = e;
        WithBackend(backend, list.Apply);

        await Assert.That(list.JumpItems).IsEquivalentTo(new JumpItem[] { separator, good });
        await Assert.That(args).IsNotNull();
        await Assert.That(args!.RejectedItems.Count).IsEqualTo(ThreeItems);
        await Assert.That(args.RejectionReasons).IsEquivalentTo(ThreeInvalid);
    }

    /// <summary>A path of an existing file is accepted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExistingPathIsAccepted()
    {
        var backend = new FakeJumpListBackend();
        var file = NewTempFile();
        try
        {
            var path = new JumpPath { Path = file };
            var list = new JumpList([path], false, false);
            WithBackend(backend, list.Apply);
            await Assert.That(list.JumpItems).IsEquivalentTo(new JumpItem[] { path });
        }
        finally
        {
            File.Delete(file);
        }
    }

    /// <summary>An item that the user removed is not added again; it is rejected with that reason, and the removed items are reported.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ItemRemovedByTheUserIsRejectedAndReported()
    {
        var backend = new FakeJumpListBackend();
        backend.Removed.Add(new JumpTask { Title = "second", ApplicationPath = "/bin/tool", Arguments = "--x" });
        backend.Removed.Add(null);
        var removedAgain = new JumpTask { Title = Second, ApplicationPath = "/BIN/TOOL", Arguments = "--x" };
        var differentArguments = new JumpTask { Title = Second, ApplicationPath = "/bin/tool", Arguments = "--X" };
        var list = new JumpList([removedAgain, differentArguments], false, false);
        JumpItemsRejectedEventArgs? rejected = null;
        JumpItemsRemovedEventArgs? removed = null;
        list.JumpItemsRejected += (_, e) => rejected = e;
        list.JumpItemsRemovedByUser += (_, e) => removed = e;
        WithBackend(backend, list.Apply);

        await Assert.That(list.JumpItems).IsEquivalentTo(new JumpItem[] { differentArguments });
        await Assert.That(rejected!.RejectedItems[0]).IsSameReferenceAs(removedAgain);
        await Assert.That(rejected.RejectionReasons[0]).IsEqualTo(JumpItemRejectionReason.RemovedByUser);
        await Assert.That(removed!.RemovedItems.Count).IsEqualTo(1);
    }

    /// <summary>Items that the backend does not accept leave the list and are reported with the reason the backend gave.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ItemsTheBackendRefusesAreReported()
    {
        var backend = new FakeJumpListBackend();
        var keep = new JumpTask { Title = First };
        var refuse = new JumpTask { Title = Second };
        backend.Refuse.Add(refuse);
        var list = new JumpList([keep, refuse], false, false);
        JumpItemsRejectedEventArgs? rejected = null;
        list.JumpItemsRejected += (_, e) => rejected = e;
        WithBackend(backend, list.Apply);

        await Assert.That(list.JumpItems).IsEquivalentTo(new JumpItem[] { keep });
        await Assert.That(rejected!.RejectedItems[0]).IsSameReferenceAs(refuse);
        await Assert.That(rejected.RejectionReasons[0]).IsEqualTo(JumpItemRejectionReason.NoRegisteredHandler);
    }

    /// <summary>A backend that fails while the list is built makes the list reject everything instead of throwing into the application.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailingBackendRejectsEverythingWithoutThrowing()
    {
        var backend = new FakeJumpListBackend { FailOnCommit = true };
        var list = new JumpList([new JumpTask { Title = First }], false, false);
        JumpItemsRejectedEventArgs? rejected = null;
        list.JumpItemsRejected += (_, e) => rejected = e;
        WithBackend(backend, list.Apply);

        await Assert.That(list.JumpItems.Count).IsEqualTo(0);
        await Assert.That(rejected!.RejectedItems.Count).IsEqualTo(1);
        await Assert.That(backend.Sessions[0].Disposed).IsTrue();
    }

    /// <summary>BeginInit and EndInit follow the rules of WPF: no nesting, no end without a begin, and no Apply in between.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitializationContractIsEnforced()
    {
        var list = new JumpList();
        await Assert.That(list.EndInit).Throws<NotSupportedException>();
        list.BeginInit();
        await Assert.That(list.BeginInit).Throws<InvalidOperationException>();
        await Assert.That(list.Apply).Throws<InvalidOperationException>();
        list.EndInit();

        var modified = new JumpList();
        modified.JumpItems.Add(new JumpTask { Title = First });
        await Assert.That(modified.BeginInit).Throws<InvalidOperationException>();

        var built = new JumpList([], false, false);
        await Assert.That(built.BeginInit).Throws<InvalidOperationException>();
    }

    /// <summary>A file is added to the recent category with its full path; a path that is empty or names no file is refused.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecentFileIsValidatedAndForwarded()
    {
        var backend = new FakeJumpListBackend();
        var file = NewTempFile();
        try
        {
            WithBackend(backend, () => JumpList.AddToRecentCategory(file));
            WithBackend(backend, () => JumpList.AddToRecentCategory(new JumpPath { Path = file }));
            await Assert.That(backend.Recent.Count).IsEqualTo(TwoItems);
            await Assert.That(backend.Recent[0]).IsEqualTo(Path.GetFullPath(file));
            await Assert.That(static () => JumpList.AddToRecentCategory(string.Empty)).Throws<ArgumentException>();
            await Assert.That(static () => JumpList.AddToRecentCategory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")))).Throws<ArgumentException>();
            await Assert.That(static () => JumpList.AddToRecentCategory((JumpPath)null!)).Throws<ArgumentNullException>();
            await Assert.That(static () => JumpList.AddToRecentCategory((JumpTask)null!)).Throws<ArgumentNullException>();
        }
        finally
        {
            File.Delete(file);
        }
    }

    /// <summary>A task without a title is ignored by the recent category, and one with a title is forwarded.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecentTaskNeedsATitle()
    {
        var backend = new FakeJumpListBackend();
        var task = new JumpTask { Title = First };
        WithBackend(backend, () =>
        {
            JumpList.AddToRecentCategory(new JumpTask());
            JumpList.AddToRecentCategory(task);
        });

        await Assert.That(backend.RecentTasks.Count).IsEqualTo(1);
        await Assert.That(backend.RecentTasks[0]).IsSameReferenceAs(task);
    }

    /// <summary>Without a backend a file is validated and nothing else happens.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecentWithoutBackendDoesNothing()
    {
        var file = NewTempFile();
        var previous = PresentationRuntime.JumpListBackend;
        PresentationRuntime.JumpListBackend = null;
        try
        {
            JumpList.AddToRecentCategory(file);
            JumpList.AddToRecentCategory(new JumpTask { Title = First });
            await Assert.That(File.Exists(file)).IsTrue();
        }
        finally
        {
            PresentationRuntime.JumpListBackend = previous;
            File.Delete(file);
        }
    }

    /// <summary>Runs an action with a jump list backend installed and removes it afterwards.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="action">The action.</param>
    private static void WithBackend(FakeJumpListBackend backend, Action action)
    {
        var previous = PresentationRuntime.JumpListBackend;
        PresentationRuntime.JumpListBackend = backend;
        try
        {
            action();
        }
        finally
        {
            PresentationRuntime.JumpListBackend = previous;
        }
    }

    /// <summary>Creates an empty file that the check deletes.</summary>
    /// <returns>The path of the file.</returns>
    private static string NewTempFile()
    {
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        File.WriteAllText(path, string.Empty);
        return path;
    }

    /// <summary>A jump list backend that records what it receives.</summary>
    internal sealed class FakeJumpListBackend : IJumpListBackend
    {
        /// <summary>Gets the sessions that were begun.</summary>
        internal List<FakeJumpListSession> Sessions { get; } = [];

        /// <summary>Gets the items the next session reports as removed by the user.</summary>
        internal List<JumpItem?> Removed { get; } = [];

        /// <summary>Gets the items the backend refuses with the reason that no handler is registered.</summary>
        internal List<JumpItem> Refuse { get; } = [];

        /// <summary>Gets the files added to the recent category.</summary>
        internal List<string> Recent { get; } = [];

        /// <summary>Gets the tasks added to the recent category.</summary>
        internal List<JumpTask> RecentTasks { get; } = [];

        /// <summary>Gets or sets whether committing the list fails.</summary>
        internal bool FailOnCommit { get; set; }

        /// <inheritdoc/>
        public IJumpListSession? Begin()
        {
            var session = new FakeJumpListSession(this);
            Sessions.Add(session);
            return session;
        }

        /// <inheritdoc/>
        public void AddToRecent(string path) => Recent.Add(path);

        /// <inheritdoc/>
        public void AddToRecent(JumpTask task) => RecentTasks.Add(task);
    }

    /// <summary>A jump list session that records what it receives.</summary>
    /// <param name="owner">The backend that began it.</param>
    internal sealed class FakeJumpListSession(FakeJumpListBackend owner) : IJumpListSession
    {
        /// <inheritdoc/>
        public IReadOnlyList<JumpItem?> RemovedItems => owner.Removed;

        /// <summary>Gets the categories received, in order.</summary>
        internal List<ReceivedCategory> Categories { get; } = [];

        /// <summary>Gets whether the frequent category was added.</summary>
        internal bool Frequent { get; private set; }

        /// <summary>Gets whether the recent category was added.</summary>
        internal bool Recent { get; private set; }

        /// <summary>Gets whether the list was committed.</summary>
        internal bool Committed { get; private set; }

        /// <summary>Gets whether the session was disposed.</summary>
        internal bool Disposed { get; private set; }

        /// <inheritdoc/>
        public void AppendKnownCategories(bool frequent, bool recent)
        {
            Frequent = frequent;
            Recent = recent;
        }

        /// <inheritdoc/>
        public void AddCategory(string? category, IReadOnlyList<JumpItem> items, IList<JumpItem> rejected, IList<JumpItemRejectionReason> reasons)
        {
            var accepted = new List<JumpItem>();
            foreach (var item in items)
            {
                if (owner.Refuse.Contains(item))
                {
                    rejected.Add(item);
                    reasons.Add(JumpItemRejectionReason.NoRegisteredHandler);
                }
                else
                {
                    accepted.Add(item);
                }
            }

            Categories.Add(new(string.IsNullOrEmpty(category) ? null : category, accepted));
        }

        /// <inheritdoc/>
        public void Commit()
        {
            if (owner.FailOnCommit)
            {
                throw new InvalidOperationException("The shell refused the list.");
            }

            Committed = true;
        }

        /// <inheritdoc/>
        public void Dispose() => Disposed = true;
    }

    /// <summary>One category as the backend received it.</summary>
    /// <param name="Name">The name of the category, or null for the tasks.</param>
    /// <param name="Items">The items of the category.</param>
    internal sealed record ReceivedCategory(string? Name, List<JumpItem> Items);
}
