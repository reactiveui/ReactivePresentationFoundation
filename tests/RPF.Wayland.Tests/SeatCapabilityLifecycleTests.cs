// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Tests;

/// <summary>Exercises seat capability changes against a small scripted compositor.</summary>
public partial class SeatCapabilityLifecycleTests
{
    /// <summary>Both pointer and keyboard capabilities.</summary>
    private const uint BothCapabilities = 3;

    /// <summary>The version introducing repeat settings.</summary>
    private const uint RepeatInfoVersion = 4;

    /// <summary>The default repeat rate.</summary>
    private const int DefaultRepeatRate = 25;

    /// <summary>The version introducing device release.</summary>
    private const uint ReleaseVersion = 3;

    /// <summary>The version introducing seat release.</summary>
    private const uint SeatReleaseVersion = 5;

    /// <summary>The first advertised seat name.</summary>
    private const uint FirstSeatGlobal = 4;

    /// <summary>A second advertised seat name.</summary>
    private const uint SecondSeatGlobal = 5;

    /// <summary>The number of devices requested after reacquisition.</summary>
    private const int ReacquiredCount = 2;

    /// <summary>The first input serial.</summary>
    private const uint FirstSerial = 101;

    /// <summary>The stale input serial.</summary>
    private const uint StaleSerial = 201;

    /// <summary>The offset from an enter serial to its following key serial.</summary>
    private const uint SerialKeyOffset = 2;

    /// <summary>The first repeat rate.</summary>
    private const uint FirstRepeatRate = 33;

    /// <summary>The stale repeat rate.</summary>
    private const uint StaleRepeatRate = 77;

    /// <summary>The shift modifier flag.</summary>
    private const uint ShiftModifier = 4;

    /// <summary>The control modifier flag.</summary>
    private const uint ControlModifier = 2;

    /// <summary>The current seat protocol version.</summary>
    private const uint CurrentSeatVersion = 8;

    /// <summary>The test window size.</summary>
    private const int WindowSize = 64;

    /// <summary>The time to wait for a scripted event to reach the client socket, in microseconds.</summary>
    private const int EventArrivalTimeout = 1_000_000;

    /// <summary>A surface id distinct from the focused test window.</summary>
    private const uint UnfocusedSurface = 1000;

    /// <summary>Native close requests are ignored until every dialog modal scope is released.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DialogModalScopesBlockNativeCloseUntilLastScopeEnds()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, "owner"u8, WindowSize, WindowSize);
        bool openWithBoth;
        bool openWithOuter;
        bool openAfterRelease;
        using (var outer = window.EnterDialogModal())
        {
            using var inner = window.EnterDialogModal();
            compositor.SendToplevelClose();
            Synchronize(client);
            openWithBoth = window.IsOpen;

            inner.Dispose();
            inner.Dispose();
            compositor.SendToplevelClose();
            Synchronize(client);
            openWithOuter = window.IsOpen;

            outer.Dispose();
            openAfterRelease = window.IsOpen;
        }

        compositor.SendToplevelClose();
        Synchronize(client);
        await Assert.That(openWithBoth).IsTrue();
        await Assert.That(openWithOuter).IsTrue();
        await Assert.That(openAfterRelease).IsTrue();
        await Assert.That(window.IsOpen).IsFalse();
    }

    /// <summary>Programmatic disposal remains available while the owner is modal.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DialogModalScopeAllowsProgrammaticDispose()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        var window = WaylandWindow.Open(client, "owner"u8, WindowSize, WindowSize);
        bool openAfterDispose;
        try
        {
            using (window.EnterDialogModal())
            {
                window.Dispose();
                openAfterDispose = window.IsOpen;
            }
        }
        finally
        {
            if (window.IsOpen)
            {
                window.Dispose();
            }
        }

        await Assert.That(openAfterDispose).IsFalse();
    }

    /// <summary>Input delivered by the compositor is discarded while the window queue is suppressed.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SuppressedWindowDiscardsCompositorInputUntilResumed()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, "input-owner"u8, WindowSize, WindowSize);
        var keyboard = compositor.Snapshot().Keyboards[0];
        window.SetInputSuppressed(true);
        compositor.SendControlPress(keyboard, window.SurfaceId);
        Synchronize(client);
        var suppressedCount = window.Input.Count;
        window.SetInputSuppressed(false);
        compositor.SendControlPress(keyboard, window.SurfaceId);
        Synchronize(client);
        var resumedCount = window.Input.Count;
        await Assert.That(suppressedCount).IsEqualTo(0);
        await Assert.That(resumedCount).IsGreaterThan(0);
    }

    /// <summary>Suppressed key repeats, pointer buttons and partial scrolls cannot leak after resuming.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ResumingSuppressedWindowClearsPartialNativeInput()
    {
        const int wheelDelta = 120;
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, "gesture-owner"u8, WindowSize, WindowSize);
        var devices = compositor.Snapshot();
        window.SetInputSuppressed(true);
        compositor.SendWindowInput(devices.Pointers[0], devices.Keyboards[0], window.SurfaceId);
        Synchronize(client);
        var wasPressed = window.LeftButtonDown;
        window.SetInputSuppressed(true);
        var pressedAfterRepeatedSuppression = window.LeftButtonDown;
        window.OnScroll(0, 1);
        window.OnWheel(1, wheelDelta);
        window.SetInputSuppressed(false);
        var pressedAfter = window.LeftButtonDown;
        window.Update();
        var pending = window.Input.Count;
        await Assert.That(wasPressed).IsTrue();
        await Assert.That(pressedAfterRepeatedSuppression).IsTrue();
        await Assert.That(pressedAfter).IsFalse();
        await Assert.That(pending).IsEqualTo(0);
    }

    /// <summary>Focus is known only while one current seat and keyboard identify a live surface.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DialogOwnerFocusTracksSeatAndKeyboardLifecycle()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var first = WaylandWindow.Open(client, "first"u8, WindowSize, WindowSize);
        using var second = WaylandWindow.Open(client, "second"u8, WindowSize, WindowSize);
        var keyboard = compositor.Snapshot().Keyboards[0];
        await Assert.That(client.HasDialogOwnerFocus(first) is null).IsTrue();
        compositor.SendControlPress(keyboard, first.SurfaceId);
        Synchronize(client);
        await Assert.That(client.HasDialogOwnerFocus(first) is true).IsTrue();
        await Assert.That(client.HasDialogOwnerFocus(second) is false).IsTrue();
        await Assert.That(first.IsActive).IsFalse();

        compositor.SendSeatGlobal(SecondSeatGlobal);
        Synchronize(client);
        await Assert.That(client.HasDialogOwnerFocus(first) is null).IsTrue();
        compositor.RemoveGlobal(SecondSeatGlobal);
        Synchronize(client);
        await Assert.That(client.HasDialogOwnerFocus(first) is true).IsTrue();
        compositor.SendCapabilities(0);
        Synchronize(client);
        await Assert.That(client.HasDialogOwnerFocus(first) is null).IsTrue();
        compositor.SendCapabilities(BothCapabilities);
        Synchronize(client);
        var replacement = compositor.Snapshot().Keyboards[1];
        await Assert.That(client.HasDialogOwnerFocus(first) is null).IsTrue();
        compositor.SendControlPress(replacement, UnfocusedSurface);
        Synchronize(client);
        await Assert.That(client.HasDialogOwnerFocus(first) is null).IsTrue();
        compositor.SendControlPress(replacement, second.SurfaceId);
        Synchronize(client);
        await Assert.That(client.HasDialogOwnerFocus(first) is false).IsTrue();
        await Assert.That(client.HasDialogOwnerFocus(second) is true).IsTrue();
        compositor.SendKeyboardLeave(replacement, second.SurfaceId);
        Synchronize(client);
        await Assert.That(client.HasDialogOwnerFocus(second) is null).IsTrue();
        compositor.RemoveGlobal(FirstSeatGlobal);
        Synchronize(client);
        await Assert.That(client.HasDialogOwnerFocus(first) is null).IsTrue();
    }

    /// <summary>Popup focus follows a complete live owner chain and rejects detached ancestors.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DialogOwnerFocusResolvesPopupAncestors()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var first = WaylandWindow.Open(client, "first"u8, WindowSize, WindowSize);
        using var second = WaylandWindow.Open(client, "second"u8, WindowSize, WindowSize);
        using var popup = WaylandWindow.OpenPopup(client, first, new(0, 0, WindowSize, WindowSize));
        using var nested = WaylandWindow.OpenPopup(client, popup, new(0, 0, WindowSize, WindowSize));
        var keyboard = compositor.Snapshot().Keyboards[0];
        compositor.SendControlPress(keyboard, nested.SurfaceId);
        Synchronize(client);
        await Assert.That(client.HasDialogOwnerFocus(first) is true).IsTrue();
        await Assert.That(client.HasDialogOwnerFocus(popup) is true).IsTrue();
        await Assert.That(client.HasDialogOwnerFocus(nested) is true).IsTrue();
        await Assert.That(client.HasDialogOwnerFocus(second) is false).IsTrue();
        client.Detach(popup.SurfaceId);
        await Assert.That(client.HasDialogOwnerFocus(first) is null).IsTrue();
        await Assert.That(client.HasDialogOwnerFocus(second) is null).IsTrue();
        await Assert.That(client.HasDialogOwnerFocus(popup) is null).IsTrue();
        client.Detach(nested.SurfaceId);
        await Assert.That(client.HasDialogOwnerFocus(first) is null).IsTrue();
    }

    /// <summary>Repeated announcements retain devices; removal retires them and reappearance creates new devices.</summary>
    /// <param name="seatVersion">The advertised seat protocol version.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments(8U)]
    [Arguments(2U)]
    public async Task CapabilitiesRetireAndReacquireDevices(uint seatVersion)
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(seatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        var initial = compositor.Snapshot();
        await Assert.That(initial.Pointers.Length).IsEqualTo(1);
        await Assert.That(initial.Keyboards.Length).IsEqualTo(1);
        var pointer = initial.Pointers[0];
        var keyboard = initial.Keyboards[0];

        compositor.SendCapabilities(BothCapabilities);
        Synchronize(client);
        var repeated = compositor.Snapshot();
        await Assert.That(repeated.Pointers.Length).IsEqualTo(1);
        await Assert.That(repeated.Keyboards.Length).IsEqualTo(1);

        compositor.SendInput(pointer, keyboard, FirstSerial, FirstRepeatRate);
        Synchronize(client);
        await Assert.That(client.Modifiers).IsEqualTo(ShiftModifier);
        await Assert.That(client.RepeatRate).IsEqualTo(seatVersion >= RepeatInfoVersion ? (int)FirstRepeatRate : DefaultRepeatRate);

        compositor.SendKeyboardLeave(keyboard);
        Synchronize(client);
        await Assert.That(client.Modifiers).IsEqualTo(0U);
        compositor.SendInput(pointer, keyboard, FirstSerial, FirstRepeatRate);
        Synchronize(client);
        await Assert.That(client.Modifiers).IsEqualTo(ShiftModifier);

        compositor.SendCapabilities(0);
        Synchronize(client);
        var removed = compositor.Snapshot();
        await Assert.That(removed.PointerReleases).IsEqualTo(seatVersion >= ReleaseVersion ? 1 : 0);
        await Assert.That(removed.KeyboardReleases).IsEqualTo(seatVersion >= ReleaseVersion ? 1 : 0);
        await Assert.That(client.Modifiers).IsEqualTo(0U);
        var serial = client.Connection.InputSerial;

        compositor.SendInput(pointer, keyboard, StaleSerial, StaleRepeatRate);
        Synchronize(client);
        await Assert.That(client.Connection.InputSerial).IsEqualTo(serial);
        await Assert.That(client.Modifiers).IsEqualTo(0U);
        await Assert.That(client.RepeatRate).IsEqualTo(DefaultRepeatRate);

        compositor.SendCapabilities(BothCapabilities);
        Synchronize(client);
        var reacquired = compositor.Snapshot();
        await Assert.That(reacquired.Pointers.Length).IsEqualTo(ReacquiredCount);
        await Assert.That(reacquired.Keyboards.Length).IsEqualTo(ReacquiredCount);
        await Assert.That(reacquired.Pointers[1] == pointer).IsFalse();
        await Assert.That(reacquired.Keyboards[1] == keyboard).IsFalse();
        await Assert.That(reacquired.PointerReleases).IsEqualTo(seatVersion >= ReleaseVersion ? 1 : 0);
        await Assert.That(reacquired.KeyboardReleases).IsEqualTo(seatVersion >= ReleaseVersion ? 1 : 0);
    }

    /// <summary>Capability loss cancels pointer input and stops repeating keys on the focused window.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task CapabilityLossCancelsFocusedInput()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, "test"u8, WindowSize, WindowSize);
        var devices = compositor.Snapshot();
        compositor.SendWindowInput(devices.Pointers[0], devices.Keyboards[0], window.SurfaceId);
        Synchronize(client);
        await Assert.That(window.LeftButtonDown).IsTrue();

        while (window.Input.TryDequeue(out _) == 1)
        {
            // Discard input that preceded the capability change.
        }

        compositor.SendCapabilities(0);
        Synchronize(client);
        await Assert.That(window.LeftButtonDown).IsFalse();
        await Assert.That(window.Input.TryDequeue(out var canceled)).IsEqualTo(1);
        await Assert.That(canceled.Kind).IsEqualTo(InputPacket.PointerCanceled);
        await Assert.That(window.Input.TryDequeue(out var exited)).IsEqualTo(1);
        await Assert.That(exited.Kind).IsEqualTo(InputPacket.PointerExited);
        window.Update();
        await Assert.That(window.Input.Count).IsEqualTo(0);
    }

    /// <summary>Closing the focused surface clears modifiers even when no leave arrives first.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DetachingFocusedSurfaceClearsModifiers()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, "test"u8, WindowSize, WindowSize);
        var devices = compositor.Snapshot();
        var keyboard = devices.Keyboards[0];
        compositor.SendWindowInput(devices.Pointers[0], keyboard, window.SurfaceId);
        compositor.SendShiftPress(keyboard);
        Synchronize(client);
        await Assert.That(client.Modifiers).IsEqualTo(ShiftModifier);
        while (window.Input.TryDequeue(out _) == 1)
        {
            // Discard input that preceded the detach.
        }

        client.Detach(UnfocusedSurface);
        await Assert.That(client.Modifiers).IsEqualTo(ShiftModifier);

        client.Detach(window.SurfaceId);
        await Assert.That(client.Modifiers).IsEqualTo(0U);
        window.Update();
        await Assert.That(window.Input.Count).IsEqualTo(0);
        compositor.SendControlPress(keyboard, UnfocusedSurface);
        compositor.SendKeyboardLeave(keyboard, window.SurfaceId);
        Synchronize(client);
        await Assert.That(client.Modifiers).IsEqualTo(ControlModifier);
    }

    /// <summary>A seat announced after startup is bound and its devices become usable.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task LateSeatGlobalIsBound()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion, advertiseSeat: false);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        await Assert.That(client.Seat is null).IsTrue();
        compositor.SendSeatGlobal(FirstSeatGlobal);
        Synchronize(client);
        Synchronize(client);
        var devices = compositor.Snapshot();
        await Assert.That(client.Seat is null).IsFalse();
        await Assert.That(devices.Seats.Length).IsEqualTo(1);
        await Assert.That(devices.Pointers.Length).IsEqualTo(1);
        await Assert.That(devices.Keyboards.Length).IsEqualTo(1);
        compositor.SendInput(devices.Pointers[0], devices.Keyboards[0], FirstSerial, FirstRepeatRate);
        Synchronize(client);
        await Assert.That(client.Modifiers).IsEqualTo(ShiftModifier);
    }

    /// <summary>Removing the active seat retires it and binds an already advertised replacement.</summary>
    /// <param name="seatVersion">The advertised version of each seat.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments(8U)]
    [Arguments(3U)]
    [Arguments(2U)]
    public async Task ActiveSeatRemovalUsesAdvertisedReplacement(uint seatVersion)
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(seatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        var initial = compositor.Snapshot();
        compositor.SendInput(initial.Pointers[0], initial.Keyboards[0], FirstSerial, FirstRepeatRate);
        Synchronize(client);
        await Assert.That(client.Modifiers).IsEqualTo(ShiftModifier);
        compositor.SendSeatGlobal(SecondSeatGlobal);
        compositor.SendSeatGlobal(SecondSeatGlobal);
        Synchronize(client);
        await Assert.That(compositor.Snapshot().Seats.Length).IsEqualTo(1);

        compositor.RemoveGlobal(FirstSeatGlobal);
        Synchronize(client);
        Synchronize(client);
        var replaced = compositor.Snapshot();
        await Assert.That(replaced.Seats.Length).IsEqualTo(ReacquiredCount);
        await Assert.That(replaced.Pointers.Length).IsEqualTo(ReacquiredCount);
        await Assert.That(replaced.Keyboards.Length).IsEqualTo(ReacquiredCount);
        await Assert.That(replaced.PointerReleases).IsEqualTo(seatVersion >= ReleaseVersion ? 1 : 0);
        await Assert.That(replaced.KeyboardReleases).IsEqualTo(seatVersion >= ReleaseVersion ? 1 : 0);
        await Assert.That(replaced.SeatReleases).IsEqualTo(seatVersion >= SeatReleaseVersion ? 1 : 0);
        await Assert.That(client.Modifiers).IsEqualTo(0U);
        await Assert.That(client.RepeatRate).IsEqualTo(DefaultRepeatRate);
        await Assert.That(client.Connection.InputSerial).IsEqualTo(0U);

        compositor.RemoveGlobal(FirstSeatGlobal);
        compositor.SendCapabilities(initial.Seats[0], BothCapabilities);
        compositor.SendInput(initial.Pointers[0], initial.Keyboards[0], StaleSerial, StaleRepeatRate);
        Synchronize(client);
        var stale = compositor.Snapshot();
        await Assert.That(stale.Seats.Length).IsEqualTo(ReacquiredCount);
        await Assert.That(stale.Pointers.Length).IsEqualTo(ReacquiredCount);
        await Assert.That(stale.Keyboards.Length).IsEqualTo(ReacquiredCount);
        await Assert.That(stale.PointerReleases).IsEqualTo(replaced.PointerReleases);
        await Assert.That(stale.KeyboardReleases).IsEqualTo(replaced.KeyboardReleases);
        await Assert.That(stale.SeatReleases).IsEqualTo(replaced.SeatReleases);
        await Assert.That(client.Connection.InputSerial).IsEqualTo(0U);
        await Assert.That(client.Modifiers).IsEqualTo(0U);
        await Assert.That(client.RepeatRate).IsEqualTo(DefaultRepeatRate);

        compositor.SendInput(replaced.Pointers[1], replaced.Keyboards[1], FirstSerial, FirstRepeatRate);
        Synchronize(client);
        await Assert.That(client.Modifiers).IsEqualTo(ShiftModifier);
        await Assert.That(client.Connection.InputSerial).IsEqualTo(FirstSerial + SerialKeyOffset);
    }

    /// <summary>Removing an inactive seat does not replace or disturb the active seat.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task InactiveSeatRemovalLeavesActiveSeatUntouched()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        var initial = compositor.Snapshot();
        compositor.SendInput(initial.Pointers[0], initial.Keyboards[0], FirstSerial, FirstRepeatRate);
        compositor.SendSeatGlobal(SecondSeatGlobal);
        compositor.RemoveGlobal(SecondSeatGlobal);
        Synchronize(client);
        var current = compositor.Snapshot();
        await Assert.That(current.Seats.Length).IsEqualTo(1);
        await Assert.That(current.PointerReleases).IsEqualTo(0);
        await Assert.That(current.KeyboardReleases).IsEqualTo(0);
        await Assert.That(current.SeatReleases).IsEqualTo(0);
        await Assert.That(client.Modifiers).IsEqualTo(ShiftModifier);
        await Assert.That(client.Connection.InputSerial).IsEqualTo(FirstSerial + SerialKeyOffset);
        compositor.RemoveGlobal(FirstSeatGlobal);
        Synchronize(client);
        Synchronize(client);
        await Assert.That(client.Seat is null).IsTrue();
        await Assert.That(compositor.Snapshot().Seats.Length).IsEqualTo(1);
    }

    /// <summary>Clipboard creation recovers after a late seat and reuses its manager after replacement.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ClipboardRecoversAndReusesManagerAfterSeatReplacement()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion, advertiseSeat: false);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        await Assert.That(client.GetClipboard() is null).IsTrue();
        compositor.SendSeatGlobal(FirstSeatGlobal);
        Synchronize(client);
        Synchronize(client);
        var first = client.GetClipboard();
        await Assert.That(first is null).IsFalse();
        compositor.SendSeatGlobal(SecondSeatGlobal);
        compositor.RemoveGlobal(FirstSeatGlobal);
        Synchronize(client);
        Synchronize(client);
        var replacement = client.GetClipboard();
        await Assert.That(replacement is null).IsFalse();
        await Assert.That(ReferenceEquals(first, replacement)).IsFalse();
        Synchronize(client);
        var clipboard = compositor.ClipboardSnapshot();
        await Assert.That(clipboard.ManagerBindings).IsEqualTo(1);
        await Assert.That(clipboard.Devices).IsEqualTo(ReacquiredCount);
        await Assert.That(clipboard.DeviceReleases).IsEqualTo(1);
    }

    /// <summary>Clipboard operations stop when their initial pump retires the seat.</summary>
    /// <param name="operation">The operation: get, set, or clear.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments("get")]
    [Arguments("set")]
    [Arguments("clear")]
    public async Task ClipboardOperationStopsWhenPumpRetiresSeat(string operation)
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var socket = compositor.Connect();
        using var client = new WaylandClient(new WaylandConnection(socket));
        var devices = compositor.Snapshot();
        compositor.SendInput(devices.Pointers[0], devices.Keyboards[0], FirstSerial, FirstRepeatRate);
        Synchronize(client);
        var clipboard = client.GetClipboard()!;
        List<(string Name, byte[] Data)> records = [("text/plain", [1])];
        await Assert.That(clipboard.Set(records)).IsTrue();
        Synchronize(client);
        var before = compositor.ClipboardSnapshot();
        compositor.RemoveGlobal(FirstSeatGlobal);
        await Assert.That(socket.Poll(EventArrivalTimeout, SelectMode.SelectRead)).IsTrue();
        if (operation == "get")
        {
            await Assert.That(clipboard.Get() is null).IsTrue();
        }
        else if (operation == "set")
        {
            await Assert.That(clipboard.Set(records)).IsFalse();
        }
        else
        {
            await Assert.That(clipboard.Clear()).IsFalse();
        }

        Synchronize(client);
        var after = compositor.ClipboardSnapshot();
        await Assert.That(after.Selections).IsEqualTo(before.Selections);
        await Assert.That(after.DeviceReleases).IsEqualTo(1);
    }

    /// <summary>Retirement during clipboard creation cannot publish a clipboard for the removed seat.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SeatRemovalDuringClipboardCreationDiscardsDevice()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        compositor.RemoveSeatWhenDataDeviceCreated();
        await Assert.That(client.GetClipboard() is null).IsTrue();
        Synchronize(client);
        await Assert.That(client.Seat is null).IsTrue();
        await Assert.That(compositor.ClipboardSnapshot().DeviceReleases).IsEqualTo(1);
        compositor.SendSeatGlobal(SecondSeatGlobal);
        Synchronize(client);
        Synchronize(client);
        await Assert.That(client.GetClipboard() is null).IsFalse();
        var state = compositor.ClipboardSnapshot();
        await Assert.That(state.ManagerBindings).IsEqualTo(1);
        await Assert.That(state.Devices).IsEqualTo(ReacquiredCount);
    }

    /// <summary>Synchronizes events and their generated requests.</summary>
    /// <param name="client">The client connection.</param>
    private static void Synchronize(WaylandClient client)
    {
        // The first trip dispatches events; the second sends requests produced by those events.
        client.Connection.Roundtrip();
        client.Connection.Roundtrip();
    }

    /// <summary>Small in-process server implementing the required Wayland messages.</summary>
    private sealed partial class ScriptedCompositor : IDisposable
    {
        /// <summary>The socket timeout.</summary>
        private const int SocketTimeoutMilliseconds = 15_000;

        /// <summary>The server stop timeout.</summary>
        private const int StopTimeoutSeconds = 2;

        /// <summary>The wire header size.</summary>
        private const int HeaderSize = 8;

        /// <summary>The wire word size.</summary>
        private const int WordSize = 4;

        /// <summary>The maximum message size.</summary>
        private const int MaximumMessageSize = 65_535;

        /// <summary>The input surface.</summary>
        private const uint SurfaceId = 100;

        /// <summary>The key event opcode.</summary>
        private const int KeyEvent = 3;

        /// <summary>The repeat event opcode.</summary>
        private const int RepeatEvent = 5;

        /// <summary>The left shift key.</summary>
        private const uint ShiftKey = 42;

        /// <summary>The left control key.</summary>
        private const uint ControlKey = 29;

        /// <summary>The repeat delay.</summary>
        private const uint RepeatDelay = 500;

        /// <summary>The shared memory global name.</summary>
        private const uint ShmGlobal = 2;

        /// <summary>The shell global name.</summary>
        private const uint ShellGlobal = 3;

        /// <summary>The data-device manager global name.</summary>
        private const uint DataManagerGlobal = 6;

        /// <summary>The supported data-device manager version.</summary>
        private const uint DataManagerVersion = 3;

        /// <summary>The data-device release request opcode.</summary>
        private const int DataDeviceReleaseRequest = 2;

        /// <summary>The compositor and shell version.</summary>
        private const uint GlobalVersion = 6;

        /// <summary>The xdg surface creation request.</summary>
        private const int GetXdgSurfaceRequest = 2;

        /// <summary>The xdg surface top-level creation request.</summary>
        private const int GetToplevelRequest = 1;

        /// <summary>The top-level close event.</summary>
        private const int ToplevelCloseEvent = 1;

        /// <summary>The surface commit request.</summary>
        private const int CommitRequest = 6;

        /// <summary>The keyboard leave event.</summary>
        private const int KeyboardLeaveEvent = 2;

        /// <summary>The pointer button event.</summary>
        private const int ButtonEvent = 3;

        /// <summary>The seat release request opcode.</summary>
        private const int SeatReleaseRequest = 3;

        /// <summary>The Linux primary pointer button.</summary>
        private const uint LeftButton = 272;

        /// <summary>The Linux A key.</summary>
        private const uint LetterKey = 30;

        /// <summary>The listening socket.</summary>
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

        /// <summary>Protects server output and recorded requests.</summary>
        private readonly Lock _gate = new();

        /// <summary>The requested pointers.</summary>
        private readonly List<uint> _pointers = [];

        /// <summary>The requested keyboards.</summary>
        private readonly List<uint> _keyboards = [];

        /// <summary>The bound seats.</summary>
        private readonly List<uint> _seats = [];

        /// <summary>The data devices requested from the manager.</summary>
        private readonly List<uint> _dataDevices = [];

        /// <summary>The advertised seat version.</summary>
        private readonly uint _seatVersion;

        /// <summary>Whether to advertise the first seat during initial registry enumeration.</summary>
        private readonly bool _advertiseSeat;

        /// <summary>The server side socket.</summary>
        private Socket? _peer;

        /// <summary>The server loop.</summary>
        private Task? _worker;

        /// <summary>The compositor object id.</summary>
        private uint _compositor;

        /// <summary>The desktop shell object id.</summary>
        private uint _shell;

        /// <summary>The window surface object id.</summary>
        private uint _surface;

        /// <summary>The window shell surface object id.</summary>
        private uint _xdgSurface;

        /// <summary>The most recently created top-level object id, protected by the gate.</summary>
        private uint _toplevel;

        /// <summary>The registry object id.</summary>
        private uint _registry;

        /// <summary>The seat object id.</summary>
        private uint _seat;

        /// <summary>The bound data-device manager object id.</summary>
        private uint _dataManager;

        /// <summary>Whether the next device request should withdraw the active seat.</summary>
        private bool _removeSeatOnDataDevice;

        /// <summary>The number of manager bindings.</summary>
        private int _managerBindings;

        /// <summary>The number of data-device release requests.</summary>
        private int _dataDeviceReleases;

        /// <summary>The number of selection requests.</summary>
        private int _selections;

        /// <summary>The number of pointer releases.</summary>
        private int _pointerReleases;

        /// <summary>The number of keyboard releases.</summary>
        private int _keyboardReleases;

        /// <summary>The number of seat releases.</summary>
        private int _seatReleases;

        /// <summary>Initializes a new instance of the <see cref="ScriptedCompositor"/> class.</summary>
        /// <param name="seatVersion">The advertised version.</param>
        /// <param name="advertiseSeat">Whether to advertise a seat at startup.</param>
        internal ScriptedCompositor(uint seatVersion, bool advertiseSeat = true)
        {
            _seatVersion = seatVersion;
            _advertiseSeat = advertiseSeat;
            _listener.Start();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _peer?.Dispose();
            _listener.Dispose();
            _ = _worker?.Wait(TimeSpan.FromSeconds(StopTimeoutSeconds));
        }

        /// <summary>Connects a client and starts the server.</summary>
        /// <returns>The connected client socket.</returns>
        internal Socket Connect()
        {
            var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            socket.Connect(_listener.LocalEndpoint);
            _peer = _listener.AcceptSocket();
            _peer.ReceiveTimeout = SocketTimeoutMilliseconds;
            _peer.SendTimeout = SocketTimeoutMilliseconds;
            _worker = Task.Run(Serve);
            return socket;
        }

        /// <summary>Copies the recorded requests.</summary>
        /// <returns>The devices and release counts.</returns>
        internal (uint[] Pointers, uint[] Keyboards, int PointerReleases, int KeyboardReleases, uint[] Seats, int SeatReleases) Snapshot()
        {
            lock (_gate)
            {
                return (_pointers.ToArray(), _keyboards.ToArray(), _pointerReleases, _keyboardReleases, _seats.ToArray(), _seatReleases);
            }
        }

        /// <summary>Announces the available seat capabilities.</summary>
        /// <param name="capabilities">The capability mask.</param>
        internal void SendCapabilities(uint capabilities) => Send(_seat, 0, capabilities);

        /// <summary>Announces capabilities on a specific seat object.</summary>
        /// <param name="seat">The seat object id.</param>
        /// <param name="capabilities">The capability mask.</param>
        internal void SendCapabilities(uint seat, uint capabilities) => Send(seat, 0, capabilities);

        /// <summary>Sends a close request to the most recently created top-level.</summary>
        internal void SendToplevelClose()
        {
            uint toplevel;
            lock (_gate)
            {
                toplevel = _toplevel;
            }

            Send(toplevel, ToplevelCloseEvent);
        }

        /// <summary>Advertises a seat global.</summary>
        /// <param name="name">The registry name.</param>
        internal void SendSeatGlobal(uint name) => SendGlobal(name, "wl_seat", _seatVersion);

        /// <summary>Withdraws a global.</summary>
        /// <param name="name">The registry name.</param>
        internal void RemoveGlobal(uint name) => Send(_registry, 1, name);

        /// <summary>Withdraws the initial seat while the next data device is being created.</summary>
        internal void RemoveSeatWhenDataDeviceCreated()
        {
            lock (_gate)
            {
                _removeSeatOnDataDevice = true;
            }
        }

        /// <summary>Copies clipboard-related request counts.</summary>
        /// <returns>The manager, device, release, and selection counts.</returns>
        internal (int ManagerBindings, int Devices, int DeviceReleases, int Selections) ClipboardSnapshot()
        {
            lock (_gate)
            {
                return (_managerBindings, _dataDevices.Count, _dataDeviceReleases, _selections);
            }
        }

        /// <summary>Announces pointer and keyboard input.</summary>
        /// <param name="pointer">The pointer id.</param>
        /// <param name="keyboard">The keyboard id.</param>
        /// <param name="serial">The input serial.</param>
        /// <param name="rate">The repeat rate.</param>
        internal void SendInput(uint pointer, uint keyboard, uint serial, uint rate)
        {
            Send(pointer, 0, serial, SurfaceId, 0, 0);
            Send(keyboard, 1, serial + 1, SurfaceId, 0);
            Send(keyboard, KeyEvent, serial + SerialKeyOffset, 0, ShiftKey, 1);
            if (_seatVersion < RepeatInfoVersion)
            {
                return;
            }

            Send(keyboard, RepeatEvent, rate, RepeatDelay);
        }

        /// <summary>Sends a matching keyboard leave.</summary>
        /// <param name="keyboard">The keyboard id.</param>
        /// <param name="surface">The surface losing focus.</param>
        internal void SendKeyboardLeave(uint keyboard, uint surface = SurfaceId) => Send(keyboard, KeyboardLeaveEvent, FirstSerial, surface);

        /// <summary>Presses shift on the focused surface.</summary>
        /// <param name="keyboard">The keyboard id.</param>
        internal void SendShiftPress(uint keyboard) => Send(keyboard, KeyEvent, FirstSerial, 0, ShiftKey, 1);

        /// <summary>Focuses a surface and presses control.</summary>
        /// <param name="keyboard">The keyboard id.</param>
        /// <param name="surface">The focused surface id.</param>
        internal void SendControlPress(uint keyboard, uint surface)
        {
            Send(keyboard, 1, FirstSerial, surface, 0);
            Send(keyboard, KeyEvent, FirstSerial, 0, ControlKey, 1);
        }

        /// <summary>Enters a window, presses a pointer button, and starts an immediately repeating key.</summary>
        /// <param name="pointer">The pointer id.</param>
        /// <param name="keyboard">The keyboard id.</param>
        /// <param name="surface">The focused surface id.</param>
        internal void SendWindowInput(uint pointer, uint keyboard, uint surface)
        {
            Send(pointer, 0, FirstSerial, surface, 0, 0);
            Send(pointer, ButtonEvent, FirstSerial, 0, LeftButton, 1);
            Send(keyboard, 1, FirstSerial, surface, 0);
            Send(keyboard, RepeatEvent, 1, 0);
            Send(keyboard, KeyEvent, FirstSerial, 0, LetterKey, 1);
        }

        /// <summary>Reads a wire word.</summary>
        /// <param name="bytes">The message body.</param>
        /// <param name="offset">The byte offset.</param>
        /// <returns>The value.</returns>
        private static uint Word(byte[] bytes, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(offset));

        /// <summary>Reads requests until the connection closes.</summary>
        private void Serve()
        {
            try
            {
                using var stream = new NetworkStream(_peer!, ownsSocket: false);
                var header = new byte[HeaderSize];
                while (true)
                {
                    stream.ReadExactly(header);
                    var target = BinaryPrimitives.ReadUInt32LittleEndian(header);
                    var word = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(WordSize));
                    var size = (int)(word >> 16);
                    if (size is < HeaderSize or > MaximumMessageSize)
                    {
                        throw new InvalidDataException("Invalid Wayland request size.");
                    }

                    var body = new byte[size - HeaderSize];
                    stream.ReadExactly(body);
                    Process(target, (int)(word & 0xffff), body);
                }
            }
            catch (Exception error) when (error is EndOfStreamException or IOException or ObjectDisposedException or SocketException)
            {
                // The client or fixture closed the socket.
            }
        }

        /// <summary>Handles a request from the client.</summary>
        /// <param name="target">The target object.</param>
        /// <param name="opcode">The request opcode.</param>
        /// <param name="body">The request arguments.</param>
        private void Process(uint target, int opcode, byte[] body)
        {
            if (target == 1 && opcode == 1)
            {
                _registry = Word(body, 0);
                SendGlobal(1, "wl_compositor", GlobalVersion);
                SendGlobal(ShmGlobal, "wl_shm", 1);
                SendGlobal(ShellGlobal, "xdg_wm_base", GlobalVersion);
                SendGlobal(DataManagerGlobal, "wl_data_device_manager", DataManagerVersion);
                if (_advertiseSeat)
                {
                    SendSeatGlobal(FirstSeatGlobal);
                }
            }
            else if (target == 1 && opcode == 0)
            {
                Send(Word(body, 0), 0, 0);
            }
            else if (target == _registry && opcode == 0)
            {
                BindGlobal(body);
            }
            else
            {
                ProcessObjectRequest(target, opcode, body);
            }
        }

        /// <summary>Records a global binding.</summary>
        /// <param name="body">The registry bind arguments.</param>
        private void BindGlobal(byte[] body)
        {
            var name = Word(body, 0);
            var id = Word(body, body.Length - WordSize);
            if (name == 1)
            {
                _compositor = id;
            }
            else if (name == ShellGlobal)
            {
                _shell = id;
            }
            else if (name == DataManagerGlobal)
            {
                lock (_gate)
                {
                    _dataManager = id;
                    _managerBindings++;
                }
            }
            else if (name is FirstSeatGlobal or SecondSeatGlobal)
            {
                _seat = id;
                lock (_gate)
                {
                    _seats.Add(id);
                }

                SendCapabilities(BothCapabilities);
            }
        }

        /// <summary>Handles surface creation and seat device requests.</summary>
        /// <param name="target">The target object.</param>
        /// <param name="opcode">The request opcode.</param>
        /// <param name="body">The request arguments.</param>
        private void ProcessObjectRequest(uint target, int opcode, byte[] body)
        {
            if (target == _dataManager && opcode == 1)
            {
                RecordDataDevice(body);
            }
            else if (target == _compositor && opcode == 0)
            {
                _surface = Word(body, 0);
            }
            else if (target == _shell && opcode == GetXdgSurfaceRequest)
            {
                _xdgSurface = Word(body, 0);
            }
            else if (target == _xdgSurface)
            {
                RecordXdgSurfaceRequest(opcode, body);
            }
            else if (target == _surface && opcode == CommitRequest)
            {
                Send(_xdgSurface, 0, 1);
            }
            else
            {
                RecordDeviceRequest(target, opcode, body);
            }
        }

        /// <summary>Records the role created for an xdg surface.</summary>
        /// <param name="opcode">The request opcode.</param>
        /// <param name="body">The request arguments.</param>
        private void RecordXdgSurfaceRequest(int opcode, byte[] body)
        {
            const int getPopupRequest = 2;
            if (opcode == getPopupRequest)
            {
                lock (_gate)
                {
                    _configuredPopup = Word(body, 0);
                }

                return;
            }

            if (opcode != GetToplevelRequest)
            {
                return;
            }

            lock (_gate)
            {
                _toplevel = Word(body, 0);
            }
        }

        /// <summary>Records a data device and optionally withdraws its seat during creation.</summary>
        /// <param name="body">The request arguments.</param>
        private void RecordDataDevice(byte[] body)
        {
            bool remove;
            lock (_gate)
            {
                _dataDevices.Add(Word(body, 0));
                remove = _removeSeatOnDataDevice;
                _removeSeatOnDataDevice = false;
            }

            if (!remove)
            {
                return;
            }

            RemoveGlobal(FirstSeatGlobal);
        }

        /// <summary>Records device creation and release requests.</summary>
        /// <param name="target">The target object.</param>
        /// <param name="opcode">The request opcode.</param>
        /// <param name="body">The request arguments.</param>
        private void RecordDeviceRequest(uint target, int opcode, byte[] body)
        {
            lock (_gate)
            {
                if (_seats.Contains(target))
                {
                    RecordSeatRequest(opcode, body);
                }
                else if (_dataDevices.Contains(target))
                {
                    RecordDataDeviceRequest(opcode);
                }
                else if (_pointers.Contains(target) && opcode == 1)
                {
                    _pointerReleases++;
                }
                else if (_keyboards.Contains(target) && opcode == 0)
                {
                    _keyboardReleases++;
                }
            }
        }

        /// <summary>Records a data-device request while the gate is held.</summary>
        /// <param name="opcode">The request opcode.</param>
        private void RecordDataDeviceRequest(int opcode)
        {
            if (opcode == 1)
            {
                _selections++;
            }
            else if (opcode == DataDeviceReleaseRequest)
            {
                _dataDeviceReleases++;
            }
        }

        /// <summary>Records a request for a seat, while the gate is held.</summary>
        /// <param name="opcode">The request opcode.</param>
        /// <param name="body">The request arguments.</param>
        private void RecordSeatRequest(int opcode, byte[] body)
        {
            if (opcode is 0 or 1)
            {
                (opcode == 0 ? _pointers : _keyboards).Add(Word(body, 0));
            }
            else if (opcode == SeatReleaseRequest)
            {
                _seatReleases++;
            }
        }

        /// <summary>Advertises a global.</summary>
        /// <param name="name">The global name.</param>
        /// <param name="interfaceName">The interface.</param>
        /// <param name="version">The advertised version.</param>
        private void SendGlobal(uint name, string interfaceName, uint version)
        {
            var writer = new WireWriter();
            writer.Begin(_registry, 0);
            writer.WriteUInt(name);
            writer.WriteString(interfaceName);
            writer.WriteUInt(version);
            writer.End();
            SendBytes(writer.Written.ToArray());
        }

        /// <summary>Sends an event composed of words.</summary>
        /// <param name="target">The target id.</param>
        /// <param name="opcode">The event opcode.</param>
        /// <param name="words">The event arguments.</param>
        private void Send(uint target, int opcode, params uint[] words)
        {
            var writer = new WireWriter();
            writer.Begin(target, opcode);
            foreach (var word in words)
            {
                writer.WriteUInt(word);
            }

            writer.End();
            SendBytes(writer.Written.ToArray());
        }

        /// <summary>Sends all bytes of an event.</summary>
        /// <param name="bytes">The message.</param>
        private void SendBytes(byte[] bytes)
        {
            lock (_gate)
            {
                var offset = 0;
                while (offset < bytes.Length)
                {
                    offset += _peer!.Send(bytes, offset, bytes.Length - offset, SocketFlags.None);
                }
            }
        }
    }
}
