// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.Windows.Threading;
using AppKit;
using Foundation;
using Microsoft.Win32;

namespace RPF.Platform.MacOS.Tests;

/// <summary>Checks the real panel and AppKit registration from the main thread.</summary>
[NotInParallel]
public sealed class MacFolderPanelTests
{
    /// <summary>A stable native location for panel startup.</summary>
    private const string ApplicationsPath = "/Applications";

    /// <summary>Panel presentation uses the startup settings even when callbacks edit the dialog.</summary>
    /// <param name="enabled">The option value before dispatcher reentry.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task AppliesCapturedFolderOptions(bool enabled)
    {
        const string Title = "Choose a folder";
        var result = await AppKitThread.RunAsync(() =>
        {
            var model = new OpenFolderDialog
            {
                Title = Title,
                Multiselect = enabled,
                ShowHiddenItems = enabled,
                DereferenceLinks = enabled,
            };
            var options = new MacFolderOptions(model);
            model.Reset();
            using var panel = NSOpenPanel.OpenPanel;
            MacFolderDialog.ConfigurePanel(panel, in options, ApplicationsPath);
            return (panel.CanChooseDirectories, panel.CanChooseFiles, panel.CanCreateDirectories,
                panel.AllowsMultipleSelection, panel.ShowsHiddenFiles, panel.ResolvesAliases, panel.Title, Directory: panel.DirectoryUrl?.Path);
        });

        await Assert.That(result.CanChooseDirectories).IsTrue();
        await Assert.That(result.CanChooseFiles).IsFalse();
        await Assert.That(result.CanCreateDirectories).IsTrue();
        await Assert.That(result.AllowsMultipleSelection).IsEqualTo(enabled);
        await Assert.That(result.ShowsHiddenFiles).IsEqualTo(enabled);
        await Assert.That(result.ResolvesAliases).IsEqualTo(enabled);
        await Assert.That(result.Title).IsEqualTo(Title);
        await Assert.That(result.Directory).IsEqualTo(ApplicationsPath);
    }

    /// <summary>An owned folder sheet follows its explicit owner even when another window was shown last.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OwnerCancellationDetachesOnlyTheRequestedSheet()
    {
        var result = await AppKitThread.RunAsync(static () =>
        {
            const int Width = 640;
            const int Height = 480;
            const int PollMilliseconds = 20;
            const int TimeoutSeconds = 30;
            using var owner = MacWindow.Create("Folder owner", Width, Height);
            using var other = MacWindow.Create("Other window", Width, Height);
            using var closed = new CancellationTokenSource(TimeSpan.FromSeconds(TimeoutSeconds));
            var attached = false;
            var published = false;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(PollMilliseconds) };
            timer.Tick += (_, _) =>
            {
                if (owner.CocoaWindow.AttachedSheet is not { IsVisible: true } sheet)
                {
                    return;
                }

                attached = sheet.SheetParent?.Handle == owner.CocoaWindow.Handle && other.CocoaWindow.AttachedSheet is null;
                timer.Stop();
                closed.Cancel();
            };
            timer.Start();
            bool accepted;
            try
            {
                var model = new OpenFolderDialog { InitialDirectory = ApplicationsPath, AddToRecent = false };
                accepted = MacFolderDialog.Show(model, owner.CocoaWindow, _ => published = true, closed.Token);
            }
            finally
            {
                timer.Stop();
            }

            // AppKit may finish detaching the sheet on a later native event.
            const int DetachSeconds = 5;
            var start = Stopwatch.GetTimestamp();
            while (owner.CocoaWindow.AttachedSheet is not null && Stopwatch.GetElapsedTime(start) < TimeSpan.FromSeconds(DetachSeconds))
            {
                MacWindow.PumpEvents();
                using var until = NSDate.FromTimeIntervalSinceNow(timer.Interval.TotalSeconds);
                NSRunLoop.Main.RunUntil(until);
            }

            return (attached, accepted, published, detached: owner.CocoaWindow.AttachedSheet is null,
                windowsOpen: owner.IsOpen && other.IsOpen);
        });

        await Assert.That(result.attached).IsTrue();
        await Assert.That(result.accepted).IsFalse();
        await Assert.That(result.published).IsFalse();
        await Assert.That(result.detached).IsTrue();
        await Assert.That(result.windowsOpen).IsTrue();
    }

    /// <summary>An ownerless panel runs application-modal and exits on cancellation without publishing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OwnerlessCancellationEndsApplicationModalLoop()
    {
        var result = await AppKitThread.RunAsync(static () =>
        {
            const int PollMilliseconds = 20;
            const int TimeoutSeconds = 30;
            var application = NSApplication.SharedApplication;
            var observed = false;
            var published = false;
            var timedOut = false;
            using var cancelled = new CancellationTokenSource();
            var start = Stopwatch.GetTimestamp();
            using var timer = NSTimer.CreateRepeatingTimer(TimeSpan.FromMilliseconds(PollMilliseconds), tick =>
            {
                if (Stopwatch.GetElapsedTime(start) >= TimeSpan.FromSeconds(TimeoutSeconds))
                {
                    timedOut = true;
                    tick.Invalidate();
                    application.AbortModal();
                }
                else if (!observed && application.ModalWindow is NSOpenPanel { SheetParent: null })
                {
                    observed = true;
                    cancelled.Cancel();
                }
            });
            NSRunLoop.Main.AddTimer(timer, NSRunLoopMode.ModalPanel);
            try
            {
                var model = new OpenFolderDialog { InitialDirectory = ApplicationsPath, AddToRecent = false };
                var accepted = MacFolderDialog.Show(model, null, _ => published = true, cancelled.Token);
                return (observed, timedOut, accepted, published, ended: application.ModalWindow is null);
            }
            finally
            {
                timer.Invalidate();
            }
        });

        await Assert.That(result.timedOut).IsFalse();
        await Assert.That(result.observed).IsTrue();
        await Assert.That(result.accepted).IsFalse();
        await Assert.That(result.published).IsFalse();
        await Assert.That(result.ended).IsTrue();
    }

    /// <summary>Only an opted-in folder reaches the recent documents of the isolated test application.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegistersOnlyAcceptedFoldersOnAnIsolatedRunner()
    {
        if (Environment.GetEnvironmentVariable("RPF_ISOLATED_APPKIT_RECENTS") != "1")
        {
            Skip.Test("Requires an isolated application history on a disposable macOS runner.");
            return;
        }

        var folder = Directory.CreateTempSubdirectory("rpf-recent-");
        try
        {
            var result = await AppKitThread.RunAsync(() =>
            {
                var model = new OpenFolderDialog { AddToRecent = false };
                var off = new MacFolderOptions(model);
                model.AddToRecent = true;
                var on = new MacFolderOptions(model);
                string[] paths = [folder.FullName];
                _ = off.Complete(model, paths, static () => true, MacJumpListBackend.RecordRecent, CancellationToken.None);
                var before = IsRecent(folder.Name);
                _ = on.Complete(model, paths, static () => true, MacJumpListBackend.RecordRecent, CancellationToken.None);
                return (before, after: IsRecent(folder.Name));
            });

            await Assert.That(result.before).IsFalse();
            await Assert.That(result.after).IsTrue();
        }
        finally
        {
            folder.Delete();
        }
    }

    /// <summary>Matches the unique folder name regardless of /private path aliases.</summary>
    /// <param name="name">The last path component.</param>
    /// <returns>Whether AppKit recorded the folder.</returns>
    private static bool IsRecent(string name)
    {
        foreach (var url in NSDocumentController.SharedDocumentController.RecentDocumentUrls)
        {
            if (url.Path is { } path && Path.GetFileName(Path.TrimEndingDirectorySeparator(path)) == name)
            {
                return true;
            }
        }

        return false;
    }
}
