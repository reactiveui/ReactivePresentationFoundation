// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Platform.Windows.Tests;

/// <summary>Checks the decision table of the system menu of a window with a chrome and the order of the calls that apply it, against a fake system.</summary>
public sealed class WindowsSystemMenuTests
{
    /// <summary>The window handle of the checks.</summary>
    private const nint Window = 0x1234;

    /// <summary>The number of window commands in the table.</summary>
    private const int ItemCount = 5;

    /// <summary>A style with a visible window that can be minimized, maximized and sized.</summary>
    private const uint Full = WindowsSystemMenuTable.VisibleStyle | WindowsSystemMenuTable.MinimizeBoxStyle | WindowsSystemMenuTable.MaximizeBoxStyle | WindowsSystemMenuTable.ThickFrameStyle;

    /// <summary>A maximized window can only be restored or minimized.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MaximizedAllowsRestoreAndMinimizeOnly()
    {
        var items = WindowsSystemMenuTable.Decide(WindowState.Maximized, Full);
        await Assert.That(items).IsEqualTo(new(Restore: true, Move: false, Size: false, Minimize: true, Maximize: false));
        var withoutMinimize = WindowsSystemMenuTable.Decide(WindowState.Maximized, Full & ~WindowsSystemMenuTable.MinimizeBoxStyle);
        await Assert.That(withoutMinimize.Minimize).IsFalse();
    }

    /// <summary>A minimized window can be restored and, with a maximize box, maximized.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MinimizedAllowsRestoreAndMaximizeBox()
    {
        await Assert.That(WindowsSystemMenuTable.Decide(WindowState.Minimized, Full))
            .IsEqualTo(new(Restore: true, Move: false, Size: false, Minimize: false, Maximize: true));
        await Assert.That(WindowsSystemMenuTable.Decide(WindowState.Minimized, 0).Maximize).IsFalse();
    }

    /// <summary>A normal window can move, and size, minimize and maximize as its styles allow.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NormalFollowsTheStyles()
    {
        await Assert.That(WindowsSystemMenuTable.Decide(WindowState.Normal, Full))
            .IsEqualTo(new(Restore: false, Move: true, Size: true, Minimize: true, Maximize: true));
        await Assert.That(WindowsSystemMenuTable.Decide(WindowState.Normal, 0))
            .IsEqualTo(new(Restore: false, Move: true, Size: false, Minimize: false, Maximize: false));
    }

    /// <summary>An assumed state forces the update, hides the window while the items change and shows it again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AssumedStateHidesTheWindowAroundTheItems()
    {
        FakeSystemMenuApi api = new() { Style = Full };
        WindowsSystemMenuUpdater updater = new(api);

        updater.Update(Window, WindowState.Maximized);

        await Assert.That(api.Calls[0]).IsEqualTo("read-style");
        await Assert.That(api.Calls[1]).IsEqualTo($"write-style:{(Full & ~WindowsSystemMenuTable.VisibleStyle).ToString("X8", CultureInfo.InvariantCulture)}");
        await Assert.That(api.Calls[2]).IsEqualTo("get-menu");
        await Assert.That(api.Calls[^1]).IsEqualTo($"write-style:{Full.ToString("X8", CultureInfo.InvariantCulture)}");
        await Assert.That(api.Items[WindowsSystemMenuTable.CommandRestore]).IsTrue();
        await Assert.That(api.Items[WindowsSystemMenuTable.CommandMove]).IsFalse();
        await Assert.That(api.Items[WindowsSystemMenuTable.CommandMaximize]).IsFalse();
        await Assert.That(api.Style).IsEqualTo(Full);
        await Assert.That(api.Calls.Contains("read-state")).IsFalse();
    }

    /// <summary>A window that is not visible keeps its style untouched.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HiddenWindowStyleIsNotWritten()
    {
        FakeSystemMenuApi api = new() { Style = Full & ~WindowsSystemMenuTable.VisibleStyle };
        WindowsSystemMenuUpdater updater = new(api);

        updater.Update(Window, WindowState.Normal);

        await Assert.That(api.Calls.Exists(static call => call.StartsWith("write-style", StringComparison.Ordinal))).IsFalse();
        await Assert.That(api.Items.Count).IsEqualTo(ItemCount);
    }

    /// <summary>Without an assumed state the native state is read and the items change only when it differs from the last one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeStateUpdatesOnlyOnChange()
    {
        FakeSystemMenuApi api = new() { Style = Full, State = WindowState.Normal };
        WindowsSystemMenuUpdater updater = new(api);

        updater.Update(Window, null);
        await Assert.That(api.Calls).Count().IsEqualTo(1);

        api.State = WindowState.Minimized;
        updater.Update(Window, null);
        await Assert.That(api.Items[WindowsSystemMenuTable.CommandRestore]).IsTrue();

        var before = api.Calls.Count;
        updater.Update(Window, null);
        await Assert.That(api.Calls.Count).IsEqualTo(before + 1);
    }

    /// <summary>A forced update repeats even for the state of the last update.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AssumedStateAlwaysUpdates()
    {
        FakeSystemMenuApi api = new() { Style = Full };
        WindowsSystemMenuUpdater updater = new(api);
        updater.Update(Window, WindowState.Normal);
        api.Calls.Clear();

        updater.Update(Window, WindowState.Normal);

        await Assert.That(api.Calls.Contains("get-menu")).IsTrue();
    }

    /// <summary>A window without a system menu is left alone, and the visible style is still given back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingMenuChangesNoItem()
    {
        FakeSystemMenuApi api = new() { Style = Full, Menu = 0 };
        WindowsSystemMenuUpdater updater = new(api);

        updater.Update(Window, WindowState.Maximized);

        await Assert.That(api.Items.Count).IsEqualTo(0);
        await Assert.That(api.Style).IsEqualTo(Full);
    }

    /// <summary>The menu is shown at the position and the chosen command is posted to the window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShowPostsTheChosenCommand()
    {
        const int X = 30;
        const int Y = 40;
        FakeSystemMenuApi api = new() { Choice = WindowsSystemMenuTable.CommandMinimize };
        WindowsSystemMenuUpdater updater = new(api);

        updater.Show(Window, X, Y);

        await Assert.That(api.ShownAt).IsEqualTo((X, Y));
        await Assert.That(api.Calls[^1]).IsEqualTo("post:F020");
    }

    /// <summary>Dismissing the menu posts nothing, and a window without a menu is not tracked.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShowWithoutChoiceOrMenuPostsNothing()
    {
        FakeSystemMenuApi api = new();
        WindowsSystemMenuUpdater updater = new(api);
        updater.Show(Window, 0, 0);
        await Assert.That(api.Calls.Contains("track")).IsTrue();
        await Assert.That(api.Calls.Exists(static call => call.StartsWith("post", StringComparison.Ordinal))).IsFalse();

        api.Calls.Clear();
        api.Menu = 0;
        updater.Show(Window, 0, 0);
        await Assert.That(api.Calls.Contains("track")).IsFalse();
    }

    /// <summary>The size message and the right button release on the caption are frame messages of a window with a chrome.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SizeAndCaptionRightClickAreFrameMessages()
    {
        await Assert.That(WindowsChromeFrame.IsFrameMessage(WindowsChromeFrame.SizeChanged)).IsTrue();
        await Assert.That(WindowsChromeFrame.IsFrameMessage(WindowsChromeFrame.NonClientRightButtonUp)).IsTrue();
    }
}
