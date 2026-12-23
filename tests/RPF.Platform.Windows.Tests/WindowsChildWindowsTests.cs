// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Checks the child window manager of the Windows backend against a recording fake of the Win32 calls.</summary>
public sealed class WindowsChildWindowsTests
{
    /// <summary>The handle of the parent window.</summary>
    private const nint Parent = 100;

    /// <summary>The handle of another parent window.</summary>
    private const nint OtherParent = 101;

    /// <summary>The handle of the child window.</summary>
    private const nint Child = 200;

    /// <summary>The style bit WS_CHILD.</summary>
    private const nint ChildStyle = 0x40000000;

    /// <summary>The message WM_NCDESTROY.</summary>
    private const uint NcDestroy = 0x82;

    /// <summary>A message the tests send that has no meaning.</summary>
    private const uint AnyMessage = 0x400;

    /// <summary>The parent HWND_MESSAGE.</summary>
    private const nint MessageParent = -3;

    /// <summary>The result the fake window procedure returns.</summary>
    private const nint DefaultResult = 77;

    /// <summary>The result of the hook.</summary>
    private const nint HookResult = 55;

    /// <summary>The left edge the bounds tests send.</summary>
    private const int BoundsX = 1;

    /// <summary>The top edge the bounds tests send.</summary>
    private const int BoundsY = 3;

    /// <summary>The width the bounds tests send.</summary>
    private const int BoundsWidth = 5;

    /// <summary>The height the bounds tests send.</summary>
    private const int BoundsHeight = 7;

    /// <summary>The left edge the clip tests send.</summary>
    private const int ClipX = 11;

    /// <summary>The top edge the clip tests send.</summary>
    private const int ClipY = 13;

    /// <summary>The width the clip tests send.</summary>
    private const int ClipWidth = 17;

    /// <summary>The height the clip tests send.</summary>
    private const int ClipHeight = 19;

    /// <summary>The size of the native structure WINDOWPOS on a 64-bit system.</summary>
    private const int WindowPosSize64 = 40;

    /// <summary>The size of the native structure WINDOWPOS on a 32-bit system.</summary>
    private const int WindowPosSize32 = 28;

    /// <summary>The number of bytes of a pointer on a 32-bit system.</summary>
    private const int Pointer32 = 4;

    /// <summary>The offset of the X field on a 64-bit system.</summary>
    private const int XOffset64 = 16;

    /// <summary>The offset of the flags field on a 64-bit system.</summary>
    private const int FlagsOffset64 = 32;

    /// <summary>A handle that is not a window is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachRejectsAHandleThatIsNotAWindow()
    {
        var manager = Create(out var api);
        api.Exists = false;

        await Assert.That(manager.Attach(Parent, Child, null)).IsEqualTo(NativeChildAttachResult.NotAWindow);
    }

    /// <summary>A window without WS_CHILD is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachRejectsAWindowThatIsNotAChild()
    {
        var manager = Create(out _, style: 0);

        await Assert.That(manager.Attach(Parent, Child, null)).IsEqualTo(NativeChildAttachResult.NotAChildWindow);
    }

    /// <summary>A child of another parent is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachRejectsAChildOfAnotherParent()
    {
        var manager = Create(out _, parent: OtherParent);

        await Assert.That(manager.Attach(Parent, Child, null)).IsEqualTo(NativeChildAttachResult.WrongParent);
    }

    /// <summary>An attached child starts hidden until the element shows it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachHidesTheChildUntilTheElementShowsIt()
    {
        var manager = Create(out var api);

        var result = manager.Attach(Parent, Child, null);

        await Assert.That(result).IsEqualTo(NativeChildAttachResult.Attached);
        await Assert.That(api.Calls[^1]).IsEqualTo($"show:{Child}:False");
    }

    /// <summary>Detaching hides the child, removes the subclass and parks the window under HWND_MESSAGE, and a later attach moves it to the new parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DetachParksTheChildAndAttachReparentsIt()
    {
        var manager = Create(out var api);
        _ = manager.Attach(Parent, Child, static (hwnd, msg, wordParameter, longParameter, ref handled) => IntPtr.Zero);
        api.Calls.Clear();

        manager.Detach(Child);
        var detached = string.Join(",", api.Calls);
        api.Calls.Clear();
        var result = manager.Attach(OtherParent, Child, null);

        await Assert.That(detached).IsEqualTo($"remove:{Child},show:{Child}:False,parent:{Child}:{MessageParent}");
        await Assert.That(result).IsEqualTo(NativeChildAttachResult.Attached);
        await Assert.That(api.Calls[0]).IsEqualTo($"parent:{Child}:{OtherParent}");
    }

    /// <summary>Only regions installed by this host can be released when detaching.</summary>
    /// <param name="accepted">Whether the clip was installed.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task DetachClearsOnlyAnInstalledClip(bool accepted)
    {
        var manager = Create(out var api);
        _ = manager.Attach(Parent, Child, null);
        api.AcceptRegion = accepted;
        manager.SetClip(Child, ClipX, ClipY, ClipWidth, ClipHeight);
        manager.Detach(Child);
        await Assert.That(api.Calls.Contains($"clear:{Child}")).IsEqualTo(accepted);
    }

    /// <summary>The geometry, visibility and focus calls go straight to the window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsClipVisibilityAndFocusReachTheWindow()
    {
        var manager = Create(out var api);
        manager.SetBounds(Child, BoundsX, BoundsY, BoundsWidth, BoundsHeight);
        manager.SetClip(Child, ClipX, ClipY, ClipWidth, ClipHeight);
        manager.ClearClip(Child);
        manager.SetVisible(Child, true);
        manager.SetEnabled(Child, false);
        var focused = manager.Focus(Child);
        var expected = $"bounds:{Child}:{BoundsX},{BoundsY},{BoundsWidth},{BoundsHeight},"
            + $"region:{Child}:{ClipX},{ClipY},{ClipWidth},{ClipHeight},clear:{Child},"
            + $"show:{Child}:True,enable:{Child}:False,focus:{Child}";

        await Assert.That(string.Join(",", api.Calls)).IsEqualTo(expected);
        await Assert.That(focused).IsTrue();
        await Assert.That(manager.HasFocus(Child)).IsTrue();
    }

    /// <summary>The subclass is installed only for a window of this thread with a hook.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyAHookedWindowOfThisThreadIsSubclassed()
    {
        var manager = Create(out var api);
        _ = manager.Attach(Parent, Child, null);
        var without = api.Subclassed;
        manager.Detach(Child);
        api.OwnThread = false;
        _ = manager.Attach(Parent, Child, static (hwnd, msg, wordParameter, longParameter, ref handled) => IntPtr.Zero);
        var foreign = api.Subclassed;
        manager.Detach(Child);
        api.OwnThread = true;
        _ = manager.Attach(Parent, Child, static (hwnd, msg, wordParameter, longParameter, ref handled) => IntPtr.Zero);

        await Assert.That(without).IsFalse();
        await Assert.That(foreign).IsFalse();
        await Assert.That(api.Subclassed).IsTrue();
    }

    /// <summary>The subclass procedure, called through its function pointer, gives a handled message to the hook only.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheSubclassProcedureStopsAtAHandlingHook()
    {
        var manager = Create(out var api);
        _ = manager.Attach(Parent, Child, static (hwnd, msg, wordParameter, longParameter, ref handled) =>
        {
            handled = true;
            return HookResult;
        });

        var result = CallSubclassProcedure(api.Reference, AnyMessage);

        await Assert.That(result).IsEqualTo(HookResult);
        await Assert.That(api.DefaultCalls).IsEqualTo(0);
    }

    /// <summary>An unhandled message reaches the window procedure the subclass replaced.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnUnhandledMessageReachesTheReplacedProcedure()
    {
        var manager = Create(out var api);
        _ = manager.Attach(Parent, Child, static (hwnd, msg, wordParameter, longParameter, ref handled) => HookResult);

        var result = CallSubclassProcedure(api.Reference, AnyMessage);

        await Assert.That(result).IsEqualTo(DefaultResult);
        await Assert.That(api.DefaultCalls).IsEqualTo(1);
    }

    /// <summary>A hook that throws does not unwind into the system: the message goes to the replaced procedure and the failure is recorded.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AThrowingHookIsContained()
    {
        var manager = Create(out var api);
        _ = manager.Attach(Parent, Child, static (hwnd, msg, wordParameter, longParameter, ref handled) => throw new InvalidOperationException("boom"));

        var result = CallSubclassProcedure(api.Reference, AnyMessage);

        await Assert.That(result).IsEqualTo(DefaultResult);
        await Assert.That(manager.LastFailure).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>WM_NCDESTROY removes the subclass, so the window is not detached a second time.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NcDestroyForgetsTheChild()
    {
        var manager = Create(out var api);
        _ = manager.Attach(Parent, Child, static (hwnd, msg, wordParameter, longParameter, ref handled) => IntPtr.Zero);

        _ = CallSubclassProcedure(api.Reference, NcDestroy);
        api.Calls.Clear();
        manager.Detach(Child);

        await Assert.That(api.Subclassed).IsFalse();
        await Assert.That(api.Calls.Count).IsEqualTo(0);
    }

    /// <summary>The WINDOWPOS layout of the framework matches the native structure the system passes to the window procedure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheWindowPosLayoutMatchesTheNativeStructure()
    {
        var expected = IntPtr.Size == Pointer32 ? WindowPosSize32 : WindowPosSize64;
        var size = Marshal.SizeOf<HwndHostWindowPos>();
        var leftOffset = (int)Marshal.OffsetOf<HwndHostWindowPos>("_x");
        var flagsOffset = (int)Marshal.OffsetOf<HwndHostWindowPos>("_flags");

        await Assert.That(size).IsEqualTo(expected);
        if (IntPtr.Size != Pointer32)
        {
            await Assert.That(leftOffset).IsEqualTo(XOffset64);
            await Assert.That(flagsOffset).IsEqualTo(FlagsOffset64);
        }
    }

    /// <summary>Creates a manager over a fake with a child that has the given parent and style.</summary>
    /// <param name="api">Receives the fake.</param>
    /// <param name="parent">The parent of the child.</param>
    /// <param name="style">The style of the child.</param>
    /// <returns>The manager.</returns>
    private static WindowsChildWindows Create(out FakeApi api, nint parent = Parent, nint style = ChildStyle)
    {
        api = new() { ChildParent = parent, ChildStyleBits = style };
        return new(api);
    }

    /// <summary>Calls the subclass procedure through its native function pointer, as the system does.</summary>
    /// <param name="reference">The reference the subclass was installed with.</param>
    /// <param name="message">The message.</param>
    /// <returns>The result of the procedure.</returns>
    private static unsafe nint CallSubclassProcedure(nuint reference, uint message)
    {
        delegate* unmanaged[Stdcall]<nint, uint, nuint, nint, nuint, nuint, nint> procedure = &WindowsChildWindows.SubclassProcedure;
        return procedure(Child, message, 0, 0, WindowsChildWindows.SubclassIdentifier, reference);
    }

    /// <summary>Records the calls of the manager and answers them from fixed state.</summary>
    private sealed class FakeApi : IWindowsChildApi
    {
        /// <summary>Gets the calls as text.</summary>
        internal List<string> Calls { get; } = [];

        /// <summary>Gets or sets whether the operating system accepts a new clipping region.</summary>
        internal bool AcceptRegion { get; set; } = true;

        /// <summary>Gets or sets whether the child exists.</summary>
        internal bool Exists { get; set; } = true;

        /// <summary>Gets or sets the parent of the child.</summary>
        internal nint ChildParent { get; set; }

        /// <summary>Gets or sets the style of the child.</summary>
        internal nint ChildStyleBits { get; set; }

        /// <summary>Gets or sets whether the child belongs to the calling thread.</summary>
        internal bool OwnThread { get; set; } = true;

        /// <summary>Gets whether a subclass is installed.</summary>
        internal bool Subclassed { get; private set; }

        /// <summary>Gets the reference the subclass was installed with.</summary>
        internal nuint Reference { get; private set; }

        /// <summary>Gets the number of calls of the replaced procedure.</summary>
        internal int DefaultCalls { get; private set; }

        /// <inheritdoc/>
        public bool IsWindow(nint window) => Exists;

        /// <inheritdoc/>
        public nint GetParent(nint window) => ChildParent;

        /// <inheritdoc/>
        public void SetParent(nint window, nint parent)
        {
            ChildParent = parent;
            Calls.Add($"parent:{window}:{parent}");
        }

        /// <inheritdoc/>
        public nint ReadStyle(nint window) => ChildStyleBits;

        /// <inheritdoc/>
        public bool TryGetSize(nint window, out int width, out int height)
        {
            width = 1;
            height = 1;
            return true;
        }

        /// <inheritdoc/>
        public void SetBounds(nint window, int x, int y, int width, int height) => Calls.Add($"bounds:{window}:{x},{y},{width},{height}");

        /// <inheritdoc/>
        public bool SetRegion(nint window, int x, int y, int width, int height)
        {
            Calls.Add($"region:{window}:{x},{y},{width},{height}");
            return AcceptRegion;
        }

        /// <inheritdoc/>
        public void ClearRegion(nint window) => Calls.Add($"clear:{window}");

        /// <inheritdoc/>
        public void Show(nint window, bool visible) => Calls.Add($"show:{window}:{visible}");

        /// <inheritdoc/>
        public void Enable(nint window, bool enabled) => Calls.Add($"enable:{window}:{enabled}");

        /// <inheritdoc/>
        public void SetFocus(nint window) => Calls.Add($"focus:{window}");

        /// <inheritdoc/>
        public bool HasFocus(nint window) => true;

        /// <inheritdoc/>
        public bool IsOwnThread(nint window) => OwnThread;

        /// <inheritdoc/>
        public bool Subclass(nint window, nuint reference)
        {
            Subclassed = true;
            Reference = reference;
            return true;
        }

        /// <inheritdoc/>
        public void RemoveSubclass(nint window)
        {
            Subclassed = false;
            Calls.Add($"remove:{window}");
        }

        /// <inheritdoc/>
        public nint DefaultProcedure(nint window, uint message, nuint wordParameter, nint longParameter)
        {
            DefaultCalls++;
            return DefaultResult;
        }
    }
}
