// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the order in which the hooks of a source see window messages, what handled does, and that hooks are kept without a window.</summary>
[NotInParallel]
public sealed class HwndSourceHookTests
{
    /// <summary>The message WM_PAINT.</summary>
    private const int PaintMessage = 0x000F;

    /// <summary>The message WM_DESTROY.</summary>
    private const int DestroyMessage = 0x0002;

    /// <summary>The result of the hook that handles messages.</summary>
    private const int HandledResult = 99;

    /// <summary>The first message parameter.</summary>
    private const int WordValue = 2;

    /// <summary>The second message parameter.</summary>
    private const int LongValue = 3;

    /// <summary>The window of the message that checks the arguments.</summary>
    private const int OtherWindow = 7;

    /// <summary>The first parameter of that message.</summary>
    private const int OtherWord = 8;

    /// <summary>The second parameter of that message.</summary>
    private const int OtherLong = 9;

    /// <summary>The hooks of the parameters are called in the order of their invocation list, after the hooks that were added later, the last added first.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HooksAreCalledLastAddedFirstAndParameterHooksLast()
    {
        using var scope = new HwndSourceWindowTests.FakeScope();
        var order = new List<string>();
        var parameters = new HwndSourceParameters("ordered") { HwndSourceHook = Recorder(order, "p1") + Recorder(order, "p2") };
        using var source = new HwndSource(parameters);
        source.AddHook(Recorder(order, "a"));
        source.AddHook(Recorder(order, "b"));
        var handled = false;
        _ = scope.Factory.Client!.OnWindowMessage(new(1), PaintMessage, WordValue, LongValue, ref handled);
        await Assert.That(string.Join(",", order)).IsEqualTo("b,a,p1,p2");
        await Assert.That(handled).IsFalse();
    }

    /// <summary>A hook that sets handled ends the chain, and its result is the result of the message.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandledStopsTheChainAndReturnsTheResult()
    {
        using var scope = new HwndSourceWindowTests.FakeScope();
        var order = new List<string>();
        using var source = new HwndSource(new HwndSourceParameters("handled"));
        source.AddHook(Recorder(order, "first"));
        source.AddHook(static (IntPtr hwnd, int msg, IntPtr wordParameter, IntPtr longParameter, ref bool handled) =>
        {
            handled = msg == PaintMessage;
            return new(HandledResult);
        });
        var wasHandled = false;
        var result = scope.Factory.Client!.OnWindowMessage(new(1), PaintMessage, WordValue, LongValue, ref wasHandled);
        await Assert.That(wasHandled).IsTrue();
        await Assert.That(result).IsEqualTo(new(HandledResult));
        await Assert.That(order.Count).IsEqualTo(0);
        wasHandled = false;
        _ = scope.Factory.Client.OnWindowMessage(new(1), DestroyMessage, WordValue, LongValue, ref wasHandled);
        await Assert.That(order).IsEquivalentTo(["first"]);
    }

    /// <summary>The arguments of the message reach the hook unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArgumentsReachTheHook()
    {
        using var scope = new HwndSourceWindowTests.FakeScope();
        using var source = new HwndSource(new HwndSourceParameters("args"));
        (IntPtr Hwnd, int Msg, IntPtr WParam, IntPtr LParam) seen = default;
        source.AddHook((IntPtr hwnd, int msg, IntPtr wordParameter, IntPtr longParameter, ref bool handled) =>
        {
            seen = (hwnd, msg, wordParameter, longParameter);
            return IntPtr.Zero;
        });
        var wasHandled = false;
        _ = scope.Factory.Client!.OnWindowMessage(new(OtherWindow), PaintMessage, OtherWord, OtherLong, ref wasHandled);
        await Assert.That(seen).IsEqualTo((new IntPtr(OtherWindow), PaintMessage, new IntPtr(OtherWord), new IntPtr(OtherLong)));
    }

    /// <summary>Removing a hook removes its last occurrence, and a removed hook is not called again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemoveHookRemovesTheLastOccurrence()
    {
        using var scope = new HwndSourceWindowTests.FakeScope();
        var order = new List<string>();
        var hook = Recorder(order, "x");
        using var source = new HwndSource(new HwndSourceParameters("remove"));
        source.AddHook(hook);
        source.AddHook(hook);
        source.RemoveHook(hook);
        var handled = false;
        _ = scope.Factory.Client!.OnWindowMessage(new(1), PaintMessage, 0, 0, ref handled);
        await Assert.That(order.Count).IsEqualTo(1);
        source.RemoveHook(hook);
        source.RemoveHook(hook);
        _ = scope.Factory.Client.OnWindowMessage(new(1), PaintMessage, 0, 0, ref handled);
        await Assert.That(order.Count).IsEqualTo(1);
    }

    /// <summary>The hooks see the messages of the destruction of the window while the source is disposed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HooksSeeTheDestroyMessageOfADisposedSource()
    {
        using var scope = new HwndSourceWindowTests.FakeScope();
        var source = new HwndSource(new HwndSourceParameters("destroy"));
        var seen = 0;
        source.AddHook((IntPtr hwnd, int msg, IntPtr wordParameter, IntPtr longParameter, ref bool handled) =>
        {
            seen = msg;
            return IntPtr.Zero;
        });
        scope.Factory.Window!.DestroyMessage = DestroyMessage;
        source.Dispose();
        await Assert.That(seen).IsEqualTo(DestroyMessage);
    }

    /// <summary>A source without a native window keeps its hooks and never calls them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HooksWithoutAWindowAreKept()
    {
        HwndSourceRuntime.WindowFactory = null;
        var called = 0;
        using var source = new HwndSource(new HwndSourceParameters("none"));
        source.AddHook((IntPtr hwnd, int msg, IntPtr wordParameter, IntPtr longParameter, ref bool handled) =>
        {
            called++;
            return IntPtr.Zero;
        });
        await Assert.That(source.Handle).IsNotEqualTo(IntPtr.Zero);
        await Assert.That(called).IsEqualTo(0);
    }

    /// <summary>Creates a hook that records its name and leaves the message to the next hook.</summary>
    /// <param name="order">The list that receives the names in the order the hooks run.</param>
    /// <param name="name">The name of the hook.</param>
    /// <returns>The hook.</returns>
    private static HwndSourceHook Recorder(List<string> order, string name) =>
        (IntPtr hwnd, int msg, IntPtr wordParameter, IntPtr longParameter, ref bool handled) =>
        {
            order.Add(name);
            return IntPtr.Zero;
        };
}
