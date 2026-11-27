// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Shell;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that <see cref="Window.TaskbarItemInfo"/> reaches the taskbar backend when WPF applies it, and only the part that changed afterwards.</summary>
[NotInParallel]
public sealed class TaskbarItemInfoForwardingTests
{
    /// <summary>The width of the windows in the checks.</summary>
    private const double WindowWidth = 400;

    /// <summary>The height of the windows in the checks.</summary>
    private const double WindowHeight = 300;

    /// <summary>A progress value that is not an edge case.</summary>
    private const double HalfDone = 0.5;

    /// <summary>The left margin of the thumbnail clip.</summary>
    private const double ClipLeft = 10;

    /// <summary>The top margin of the thumbnail clip.</summary>
    private const double ClipTop = 20;

    /// <summary>The right margin of the thumbnail clip.</summary>
    private const double ClipRight = 30;

    /// <summary>The bottom margin of the thumbnail clip.</summary>
    private const double ClipBottom = 40;

    /// <summary>The description used by the checks.</summary>
    private const string Copying = "Copying files";

    /// <summary>Nothing is applied before the window is shown, because WPF waits for the taskbar button; everything is applied when it is shown.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EverythingIsAppliedWhenTheWindowIsShown()
    {
        var result = await WithBackend(static backend =>
        {
            var overlay = new DrawingImage();
            var info = new TaskbarItemInfo
            {
                ProgressState = TaskbarItemProgressState.Normal,
                ProgressValue = HalfDone,
                Description = Copying,
                Overlay = overlay,
                ThumbnailClipMargin = new(ClipLeft, ClipTop, ClipRight, ClipBottom),
            };
            info.ThumbButtonInfos.Add(new ThumbButtonInfo { Description = "Play" });
            var window = CreateWindow(info);
            var openedBeforeShow = backend.Sessions.Count;
            window.Show();
            var session = backend.Sessions[0];
            window.Close();
            return (openedBeforeShow, session, overlay);
        });

        await Assert.That(result.openedBeforeShow).IsEqualTo(0);
        await Assert.That(result.session.ProgressState).IsEqualTo(TaskbarItemProgressState.Normal);
        await Assert.That(result.session.ProgressValue).IsEqualTo(HalfDone);
        await Assert.That(result.session.Description).IsEqualTo(Copying);
        await Assert.That(result.session.Overlay).IsSameReferenceAs(result.overlay);
        await Assert.That(result.session.Clip).IsEqualTo(new Rect(ClipLeft, ClipTop, WindowWidth - ClipLeft - ClipRight, WindowHeight - ClipTop - ClipBottom));
        await Assert.That(result.session.Buttons.Count).IsEqualTo(1);
    }

    /// <summary>A window without a taskbar item opens no session.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowWithoutTaskbarItemOpensNoSession()
    {
        var sessions = await WithBackend(static backend =>
        {
            var window = CreateWindow(null);
            window.Show();
            window.Close();
            return backend.Sessions.Count;
        });

        await Assert.That(sessions).IsEqualTo(0);
    }

    /// <summary>Without a backend a taskbar item is kept and nothing happens, as on a Windows version without the taskbar interfaces.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowWithoutBackendKeepsItsTaskbarItem()
    {
        var kept = await PopupTests.OnUiThread(static _ =>
        {
            var info = new TaskbarItemInfo { ProgressState = TaskbarItemProgressState.Error };
            var window = CreateWindow(info);
            window.Show();
            var same = ReferenceEquals(window.TaskbarItemInfo, info);
            info.ProgressValue = HalfDone;
            window.Close();
            return same;
        });

        await Assert.That(kept).IsTrue();
    }

    /// <summary>A property that changes after the window is shown reaches the backend alone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangedPropertyIsForwardedAlone()
    {
        var result = await WithBackend(static backend =>
        {
            var info = new TaskbarItemInfo();
            var window = CreateWindow(info);
            window.Show();
            var session = backend.Sessions[0];
            session.Calls.Clear();
            info.Description = Copying;
            var afterDescription = session.Calls.ToArray();
            session.Calls.Clear();
            info.ProgressState = TaskbarItemProgressState.Paused;
            var afterState = session.Calls.ToArray();
            session.Calls.Clear();
            info.ProgressValue = HalfDone;
            var afterValue = session.Calls.ToArray();
            session.Calls.Clear();
            info.Overlay = new DrawingImage();
            var afterOverlay = session.Calls.ToArray();
            window.Close();
            return (afterDescription, afterState, afterValue, afterOverlay, session);
        });

        await Assert.That(result.afterDescription).IsEquivalentTo(new[] { nameof(ITaskbarItemSession.SetDescription) });
        await Assert.That(result.afterState).IsEquivalentTo(new[] { nameof(ITaskbarItemSession.SetProgress) });
        await Assert.That(result.afterValue).IsEquivalentTo(new[] { nameof(ITaskbarItemSession.SetProgress) });
        await Assert.That(result.afterOverlay).IsEquivalentTo(new[] { nameof(ITaskbarItemSession.SetOverlay) });
        await Assert.That(result.session.ProgressState).IsEqualTo(TaskbarItemProgressState.Paused);
        await Assert.That(result.session.ProgressValue).IsEqualTo(HalfDone);
    }

    /// <summary>The clip follows the margin, and a margin of zero removes it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThumbnailClipFollowsTheMargin()
    {
        var result = await WithBackend(static backend =>
        {
            var info = new TaskbarItemInfo();
            var window = CreateWindow(info);
            window.Show();
            var session = backend.Sessions[0];
            info.ThumbnailClipMargin = new(ClipLeft, ClipTop, ClipRight, ClipBottom);
            var clipped = session.Clip;
            info.ThumbnailClipMargin = default;
            var removed = session.Clip;
            info.ThumbnailClipMargin = new(WindowWidth);
            var covered = session.Clip;
            window.Close();
            return (clipped, removed, covered);
        });

        await Assert.That(result.clipped).IsEqualTo(new Rect(ClipLeft, ClipTop, WindowWidth - ClipLeft - ClipRight, WindowHeight - ClipTop - ClipBottom));
        await Assert.That(result.removed).IsNull();
        await Assert.That(result.covered).IsEqualTo(new Rect(0, 0, 0, 0));
    }

    /// <summary>Adding a button, or changing one, updates the thumbnail buttons.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThumbButtonChangesAreForwarded()
    {
        var result = await WithBackend(static backend =>
        {
            var info = new TaskbarItemInfo();
            var window = CreateWindow(info);
            window.Show();
            var session = backend.Sessions[0];
            session.Calls.Clear();
            var button = new ThumbButtonInfo { Description = "Play" };
            info.ThumbButtonInfos.Add(button);
            var afterAdd = session.Calls.ToArray();
            session.Calls.Clear();
            button.Description = "Pause";
            var afterChange = session.Calls.ToArray();
            session.Calls.Clear();
            info.ThumbButtonInfos = [];
            var afterReplace = (Calls: session.Calls.ToArray(), session.Buttons.Count);
            window.Close();
            return (afterAdd, afterChange, afterReplace);
        });

        await Assert.That(result.afterAdd).Contains(nameof(ITaskbarItemSession.SetThumbButtons));
        await Assert.That(result.afterChange).Contains(nameof(ITaskbarItemSession.SetThumbButtons));
        await Assert.That(result.afterReplace.Calls).Contains(nameof(ITaskbarItemSession.SetThumbButtons));
        await Assert.That(result.afterReplace.Count).IsEqualTo(0);
    }

    /// <summary>Setting a taskbar item on a window that is shown applies it at once, and removing it clears what it applied.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacingTheItemOfAShownWindowAppliesAndClears()
    {
        var result = await WithBackend(static backend =>
        {
            var window = CreateWindow(null);
            window.Show();
            var opened = backend.Sessions.Count;
            window.TaskbarItemInfo = new TaskbarItemInfo { ProgressState = TaskbarItemProgressState.Indeterminate, Description = Copying };
            var session = backend.Sessions[0];
            var applied = (session.ProgressState, session.Description);
            window.TaskbarItemInfo = null!;
            var cleared = (session.ProgressState, session.Description, session.Buttons.Count);
            window.Close();
            return (opened, applied, cleared);
        });

        await Assert.That(result.opened).IsEqualTo(0);
        await Assert.That(result.applied.ProgressState).IsEqualTo(TaskbarItemProgressState.Indeterminate);
        await Assert.That(result.applied.Description).IsEqualTo(Copying);
        await Assert.That(result.cleared.ProgressState).IsEqualTo(TaskbarItemProgressState.None);
        await Assert.That(result.cleared.Description).IsEqualTo(string.Empty);
        await Assert.That(result.cleared.Count).IsEqualTo(0);
    }

    /// <summary>A click on a thumbnail button raises its Click event and runs its command; an index outside the buttons is ignored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThumbButtonClickRaisesClickAndRunsTheCommand()
    {
        var result = await WithBackend(static backend =>
        {
            var command = new SwitchableCommand();
            var clicks = 0;
            var button = new ThumbButtonInfo { Command = command };
            button.Click += (_, _) => clicks++;
            var info = new TaskbarItemInfo();
            info.ThumbButtonInfos.Add(button);
            var window = CreateWindow(info);
            window.Show();
            var session = backend.Sessions[0];
            session.Click(0);
            session.Click(1);
            session.Click(-1);
            window.Close();
            return (clicks, command.Runs);
        });

        await Assert.That(result.clicks).IsEqualTo(1);
        await Assert.That(result.Runs).IsEqualTo(1);
    }

    /// <summary>When the platform asks for it, everything is applied again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReapplyRequestAppliesEverythingAgain()
    {
        var result = await WithBackend(static backend =>
        {
            var info = new TaskbarItemInfo { Description = Copying };
            var window = CreateWindow(info);
            window.Show();
            var session = backend.Sessions[0];
            session.Calls.Clear();
            session.RequestReapply();
            var calls = session.Calls.ToArray();
            window.Close();
            return calls;
        });

        await Assert.That(result).IsEquivalentTo(new[]
        {
            nameof(ITaskbarItemSession.SetProgress),
            nameof(ITaskbarItemSession.SetOverlay),
            nameof(ITaskbarItemSession.SetDescription),
            nameof(ITaskbarItemSession.SetThumbnailClip),
            nameof(ITaskbarItemSession.SetThumbButtons),
        });
    }

    /// <summary>Closing the window ends the session, and later changes of the item reach nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClosingTheWindowEndsTheSession()
    {
        var result = await WithBackend(static backend =>
        {
            var info = new TaskbarItemInfo();
            var window = CreateWindow(info);
            window.Show();
            var session = backend.Sessions[0];
            window.Close();
            session.Calls.Clear();
            info.Description = Copying;
            return (session.Disposed, session.Calls.Count);
        });

        await Assert.That(result.Disposed).IsTrue();
        await Assert.That(result.Count).IsEqualTo(0);
    }

    /// <summary>A platform without a taskbar for the window opens no session and the window still works.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackendThatOffersNoSessionIsTolerated()
    {
        var shown = await PopupTests.OnUiThread(static _ =>
        {
            PresentationRuntime.TaskbarItemBackend = new NoSessionBackend();
            try
            {
                var info = new TaskbarItemInfo { ProgressState = TaskbarItemProgressState.Normal };
                var window = CreateWindow(info);
                window.Show();
                info.ProgressValue = HalfDone;
                window.Close();
                return true;
            }
            finally
            {
                PresentationRuntime.TaskbarItemBackend = null;
            }
        });

        await Assert.That(shown).IsTrue();
    }

    /// <summary>Runs a scenario on a UI thread with a fake taskbar backend installed.</summary>
    /// <typeparam name="T">The type of what the scenario returns.</typeparam>
    /// <param name="scenario">The scenario, which receives the backend.</param>
    /// <returns>The result of the scenario.</returns>
    private static Task<T> WithBackend<T>(Func<FakeTaskbarBackend, T> scenario) =>
        PopupTests.OnUiThread(_ =>
        {
            var backend = new FakeTaskbarBackend();
            PresentationRuntime.TaskbarItemBackend = backend;
            try
            {
                return scenario(backend);
            }
            finally
            {
                PresentationRuntime.TaskbarItemBackend = null;
            }
        });

    /// <summary>Creates a window of the size the checks use.</summary>
    /// <param name="info">The taskbar item of the window, or null for none.</param>
    /// <returns>The window.</returns>
    private static Window CreateWindow(TaskbarItemInfo? info) => new() { Width = WindowWidth, Height = WindowHeight, TaskbarItemInfo = info! };

    /// <summary>A backend that has no taskbar item for any window.</summary>
    private sealed class NoSessionBackend : ITaskbarItemBackend
    {
        /// <inheritdoc/>
        public ITaskbarItemSession? Open(Window window) => null;
    }
}
