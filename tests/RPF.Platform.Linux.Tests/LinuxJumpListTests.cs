// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;
using TUnit.Core.Enums;

namespace RPF.Platform.Linux.Tests;

/// <summary>Verifies how a jump list becomes the quicklist of the launcher, how its recent files are recorded, and how its tasks start.</summary>
[NotInParallel]
public sealed class LinuxJumpListTests
{
    /// <summary>The desktop file ID that the checks use.</summary>
    private const string DesktopId = "rpf-checks.desktop";

    /// <summary>The message of the bus that is not there.</summary>
    private const string NoBus = "No bus.";

    /// <summary>The name of the program of the checks.</summary>
    private const string AppName = "app";

    /// <summary>The label of a separator in the lists of the checks.</summary>
    private const string Separator = "-";

    /// <summary>The number of items that the applied jump list keeps.</summary>
    private const int KeptItems = 3;

    /// <summary>How long a started program may take to leave its mark.</summary>
    private static readonly TimeSpan StartDeadline = TimeSpan.FromSeconds(10);

    /// <summary>How long to wait between looks for the mark of a started program.</summary>
    private static readonly TimeSpan StartPoll = TimeSpan.FromMilliseconds(50);

    /// <summary>The time the checks use.</summary>
    private static readonly DateTimeOffset Moment = new(2026, 3, 4, 5, 6, 7, TimeSpan.Zero);

    /// <summary>The menu that the categories of the first check give: headings, items and separators in the order they are shown.</summary>
    private static readonly string[] ExpectedMenu = ["A", "a", Separator, "B", "b", Separator, "Task"];

    /// <summary>Categories that arrive last first with the tasks last are shown in the order they were declared, with the tasks at the bottom.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CategoriesAreShownInDeclarationOrderWithTasksLast()
    {
        using LauncherEntryPublisher publisher = new(DesktopId, static _ => throw new InvalidOperationException(NoBus));
        var backend = NewBackend(publisher, "unused");
        var session = backend.Begin()!;
        session.AddCategory("B", [new JumpTask { Title = "b" }], [], []);
        session.AddCategory("A", [new JumpTask { Title = "a" }], [], []);
        session.AddCategory(null, [new JumpTask { Title = "Task" }], [], []);
        session.Commit();
        await publisher.Completion;

        var model = publisher.Menu.Model;
        await Assert.That(string.Join(',', LabelsOf(model))).IsEqualTo(string.Join(',', ExpectedMenu));
        await Assert.That(model.Entries[0].IsEnabled).IsFalse();
        await Assert.That(model.Revision).IsEqualTo(1U);
    }

    /// <summary>A jump list that the framework applies reaches the menu, and a path item is shown by its file name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AppliedJumpListReachesTheMenu()
    {
        var file = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        await File.WriteAllTextAsync(file, string.Empty);
        using LauncherEntryPublisher publisher = new(DesktopId, static _ => throw new InvalidOperationException(NoBus));
        var previous = PresentationRuntime.JumpListBackend;
        PresentationRuntime.JumpListBackend = NewBackend(publisher, "unused");
        try
        {
            List<JumpItem> items = [new JumpTask { Title = "Open" }, new JumpPath { Path = file }];
            items.Add(new JumpTask { Title = "Missing", CustomCategory = "C" });
            items.Add(new JumpTask { CustomCategory = "C" });
            JumpList list = new(items, false, false);
            JumpItemsRejectedEventArgs? rejected = null;
            list.JumpItemsRejected += (_, e) => rejected = e;
            list.Apply();
            await publisher.Completion;

            var labels = LabelsOf(publisher.Menu.Model);
            await Assert.That(labels).Contains("Open");
            await Assert.That(labels).Contains(Path.GetFileName(file));
            await Assert.That(labels).Contains("Missing");
            await Assert.That(rejected).IsNotNull();
            await Assert.That(rejected!.RejectedItems.Count).IsEqualTo(1);
            await Assert.That(list.JumpItems.Count).IsEqualTo(KeptItems);
        }
        finally
        {
            PresentationRuntime.JumpListBackend = previous;
            File.Delete(file);
        }
    }

    /// <summary>A recent file goes to the recently used list; a recent task, which the list cannot hold, is ignored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecentFileIsRecordedAndRecentTaskIsIgnored()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"rpf-recent-{Guid.NewGuid():N}");
        var list = Path.Combine(folder, "recently-used.xbel");
        try
        {
            using LauncherEntryPublisher publisher = new(DesktopId, static _ => throw new InvalidOperationException(NoBus));
            var backend = NewBackend(publisher, list);
            backend.AddToRecent(new JumpTask { Title = "Task" });
            await Assert.That(File.Exists(list)).IsFalse();
            backend.AddToRecent(Path.Combine(folder, "a.txt"));
            await Assert.That(File.Exists(list)).IsTrue();
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    /// <summary>A task starts its program with the arguments and the working directory it names, and the running program when it names none.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TaskDescribesItsProcess()
    {
        var full = JumpItemLauncher.ForTask(new JumpTask { ApplicationPath = "/bin/tool", Arguments = "--x y", WorkingDirectory = "/tmp" });
        var bare = JumpItemLauncher.ForTask(new());
        await Assert.That(full.FileName).IsEqualTo("/bin/tool");
        await Assert.That(full.Arguments).IsEqualTo("--x y");
        await Assert.That(full.WorkingDirectory).IsEqualTo("/tmp");
        await Assert.That(full.UseShellExecute).IsFalse();
        await Assert.That(bare.FileName).IsEqualTo(Environment.ProcessPath);
        await Assert.That(bare.Arguments).IsEqualTo(string.Empty);
    }

    /// <summary>Starting a task runs its program with its arguments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task StartingATaskRunsTheProgram()
    {
        var marker = Path.Combine(Path.GetTempPath(), $"rpf-task-{Guid.NewGuid():N}");
        try
        {
            JumpItemLauncher.Start(new JumpTask { ApplicationPath = "/bin/sh", Arguments = $"-c \"echo done > '{marker}'\"" });
            using CancellationTokenSource deadline = new(StartDeadline);
            using PeriodicTimer timer = new(StartPoll);
            await WaitForFileAsync(marker, timer, deadline.Token);

            await Assert.That(File.Exists(marker)).IsTrue();
        }
        finally
        {
            File.Delete(marker);
        }
    }

    /// <summary>Waits until a file exists or the deadline passes.</summary>
    /// <param name="path">The path of the file.</param>
    /// <param name="timer">Paces the looks.</param>
    /// <param name="cancellation">Ends the wait.</param>
    /// <returns>The asynchronous wait.</returns>
    private static async Task WaitForFileAsync(string path, PeriodicTimer timer, CancellationToken cancellation)
    {
        try
        {
            while (!File.Exists(path))
            {
                if (!await timer.WaitForNextTickAsync(cancellation))
                {
                    return;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // The deadline passed; the check looks for the file once more.
        }
    }

    /// <summary>Creates a jump list backend that records recent files in a list.</summary>
    /// <param name="publisher">Sends the menu to the launcher.</param>
    /// <param name="list">The path of the recently used list.</param>
    /// <returns>The backend.</returns>
    private static LinuxJumpListBackend NewBackend(LauncherEntryPublisher publisher, string list)
    {
        RecentlyUsedXbel recent = new(list, AppName, AppName, new FixedTimeProvider(Moment));
        return new(publisher, static _ => { }, recent);
    }

    /// <summary>Lists the text of the items of a menu, with a dash for a separator.</summary>
    /// <param name="model">The menu.</param>
    /// <returns>The labels.</returns>
    private static string[] LabelsOf(DbusMenuModel model)
    {
        var labels = new string[model.Entries.Count];
        for (var i = 0; i < labels.Length; i++)
        {
            labels[i] = model.Entries[i].IsSeparator ? Separator : model.Entries[i].Label;
        }

        return labels;
    }
}
