// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;
using AppKit;

namespace RPF.Platform.MacOS.Tests;

/// <summary>Observes native menus and dock tile state through AppKit.</summary>
[NotInParallel]
public sealed class MacShellNativeTests
{
    /// <summary>Menu headers, separators and tasks preserve their native roles.</summary>
    /// <returns>Completion of the native observations.</returns>
    [Test]
    public async Task DockMenuBuildsNativeRows()
    {
        var observed = await AppKitThread.RunAsync(static () =>
        {
            var task = new JumpTask { Title = "Run" };
            MacDockMenuEntry[] rows =
            [
                new(MacDockMenuKind.Heading, "Tools", null),
                new(MacDockMenuKind.Item, "Run", task),
                new(MacDockMenuKind.Separator, string.Empty, null),
            ];
            using var menu = MacDockMenuBuilder.Build(rows, static _ => { });
            const int SeparatorIndex = 2;
            var header = menu.ItemAt(0) ?? throw new InvalidOperationException("No heading.");
            var command = menu.ItemAt(1) ?? throw new InvalidOperationException("No task.");
            var separator = menu.ItemAt(SeparatorIndex) ?? throw new InvalidOperationException("No separator.");
            return (menu.Count, Automatic: menu.AutoEnablesItems, Header: header.Title,
                HeaderEnabled: header.Enabled, Task: command.Title, TaskEnabled: command.Enabled,
                Separator: separator.IsSeparatorItem);
        });
        const int Rows = 3;
        await Assert.That(observed.Count).IsEqualTo(Rows);
        await Assert.That(observed.Automatic).IsFalse();
        await Assert.That(observed.Header).IsEqualTo("Tools");
        await Assert.That(observed.HeaderEnabled).IsFalse();
        await Assert.That(observed.Task).IsEqualTo("Run");
        await Assert.That(observed.TaskEnabled).IsTrue();
        await Assert.That(observed.Separator).IsTrue();
    }

    /// <summary>A session installs a real progress view and clears its badge and view at disposal.</summary>
    /// <returns>Completion of the native observations.</returns>
    [Test]
    public async Task TaskbarSessionUpdatesAndClearsNativeDockState()
    {
        var observed = await AppKitThread.RunAsync(static () =>
        {
            var dock = NSApplication.SharedApplication.DockTile;
            var previousView = dock.ContentView;
            var previousBadge = dock.BadgeLabel;
            try
            {
                using var controller = new MacDockTileController();
                var session = new MacTaskbarSession(controller);
                const double Progress = 0.5;
                session.SetProgress(TaskbarItemProgressState.Normal, Progress);
                session.SetDescription("7");
                var view = dock.ContentView as MacDockTileView;
                var shown = view is not null && view.Progress.Visible;
                var value = view?.Progress.Fraction;
                var badge = dock.BadgeLabel;
                session.Dispose();
                return (shown, value, badge, Cleared: dock.ContentView is null, EmptyBadge: dock.BadgeLabel);
            }
            finally
            {
                if (previousView is not null)
                {
                    dock.ContentView = previousView;
                }

                dock.BadgeLabel = previousBadge ?? string.Empty;
                dock.Display();
            }
        });
        const double Progress = 0.5;
        await Assert.That(observed.shown).IsTrue();
        await Assert.That(observed.value).IsEqualTo(Progress);
        await Assert.That(observed.badge).IsEqualTo("7");
        await Assert.That(observed.Cleared).IsTrue();
        await Assert.That(string.IsNullOrEmpty(observed.EmptyBadge)).IsTrue();
    }
}
