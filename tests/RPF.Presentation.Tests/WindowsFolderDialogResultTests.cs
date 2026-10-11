// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises native show results and subscription cleanup without displaying a dialog.</summary>
[NotInParallel]
public sealed class WindowsFolderDialogResultTests
{
    /// <summary>The reason these synthetic COM tests require Windows.</summary>
    private const string WindowsOnly = "The synthetic dialog uses the Windows modal timer and COM interop.";

    /// <summary>The synthetic owner value.</summary>
    private const int OwnerValue = 123;

    /// <summary>The subscription cookie supplied by the synthetic dialog.</summary>
    private const uint Cookie = 42;

    /// <summary>The expected Advise, Show, Unadvise sequence.</summary>
    private const int ExpectedOrder = 123;

    /// <summary>The base used to record a sequence of calls.</summary>
    private const int OrderBase = 10;

    /// <summary>The second call in the recorded sequence.</summary>
    private const int ShowStep = 2;

    /// <summary>The third call in the recorded sequence.</summary>
    private const int UnadviseStep = 3;

    /// <summary>The slot for IModalWindow.Show.</summary>
    private const int ShowSlot = 3;

    /// <summary>The slot for IFileDialog.Advise.</summary>
    private const int AdviseSlot = 7;

    /// <summary>The slot for IFileDialog.Unadvise.</summary>
    private const int UnadviseSlot = 8;

    /// <summary>The HRESULT supplied by the synthetic dialog.</summary>
    private static int _result;

    /// <summary>The HRESULT returned when unsubscribing.</summary>
    private static int _unadviseResult;

    /// <summary>The number of subscriptions.</summary>
    private static int _adviseCalls;

    /// <summary>The number of show calls.</summary>
    private static int _showCalls;

    /// <summary>The number of unsubscriptions.</summary>
    private static int _unadviseCalls;

    /// <summary>Whether a sink was supplied.</summary>
    private static bool _hadSink;

    /// <summary>The owner value received by Show.</summary>
    private static long _owner;

    /// <summary>The cookie received by Unadvise.</summary>
    private static uint _cookie;

    /// <summary>The call sequence.</summary>
    private static int _order;

    /// <summary>HRESULT success and failure are returned according to WPF and the sink is always released.</summary>
    /// <param name="result">The native show result.</param>
    /// <param name="expected">Whether the HRESULT represents success.</param>
    /// <param name="callbackFailure">Whether a managed callback failure is already recorded.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(unchecked((int)0x80004005), false, false)]
    [Arguments(unchecked((int)0x800704C7), false, false)]
    [Arguments(0, true, false)]
    [Arguments(1, true, false)]
    [Arguments(0, false, true)]
    public async Task ShowResultUsesHResultSuccessAndUnsubscribes(int result, bool expected, bool callbackFailure)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        var actual = InvokeShowCore(result, callbackFailure);
        await Assert.That(actual).IsEqualTo(expected);
        await Assert.That(_adviseCalls).IsEqualTo(1);
        await Assert.That(_showCalls).IsEqualTo(1);
        await Assert.That(_unadviseCalls).IsEqualTo(1);
        await Assert.That(_hadSink).IsTrue();
        await Assert.That(_owner).IsEqualTo((long)OwnerValue);
        await Assert.That(_cookie).IsEqualTo(Cookie);
        await Assert.That(_order).IsEqualTo(ExpectedOrder);
    }

    /// <summary>WPF propagates a failed Unadvise HRESULT after showing the dialog.</summary>
    /// <param name="unadviseResult">The HRESULT returned by Unadvise.</param>
    /// <param name="showResult">The HRESULT returned by Show.</param>
    /// <param name="callbackFailure">Whether a managed callback failure is already recorded.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(unchecked((int)0x80004005), 0, false)]
    [Arguments(unchecked((int)0x80070057), 0, false)]
    [Arguments(unchecked((int)0x80004005), unchecked((int)0x800704C7), false)]
    [Arguments(unchecked((int)0x80004005), 0, true)]
    public async Task UnadviseFailureIsPropagated(int unadviseResult, int showResult, bool callbackFailure)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        var error = await Assert.That(() => InvokeShowCore(showResult, callbackFailure, unadviseResult)).Throws<TargetInvocationException>();
        await Assert.That(error!.InnerException!.HResult).IsEqualTo(unadviseResult);
        await Assert.That(_adviseCalls).IsEqualTo(1);
        await Assert.That(_showCalls).IsEqualTo(1);
        await Assert.That(_unadviseCalls).IsEqualTo(1);
        await Assert.That(_cookie).IsEqualTo(Cookie);
        await Assert.That(_order).IsEqualTo(ExpectedOrder);
    }

    /// <summary>A nonzero success HRESULT from Unadvise does not change the show result.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnadviseSuccessDoesNotFail()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        await Assert.That(InvokeShowCore(0, false, 1)).IsTrue();
        await Assert.That(_unadviseCalls).IsEqualTo(1);
        await Assert.That(_order).IsEqualTo(ExpectedOrder);
    }

    /// <summary>Invokes the real method with a temporary synthetic COM interface.</summary>
    /// <param name="result">The HRESULT returned by the fake dialog.</param>
    /// <param name="callbackFailure">Whether a managed callback failure is already recorded.</param>
    /// <param name="unadviseResult">The HRESULT returned by Unadvise.</param>
    /// <returns>The managed show result.</returns>
    private static unsafe bool InvokeShowCore(int result, bool callbackFailure, int unadviseResult = 0)
    {
        _result = result;
        _unadviseResult = unadviseResult;
        _adviseCalls = 0;
        _showCalls = 0;
        _unadviseCalls = 0;
        _order = 0;
        _hadSink = false;
        _owner = 0;
        _cookie = 0;
        Span<nint> slots = stackalloc nint[UnadviseSlot + 1];
        slots.Clear();
        slots[ShowSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&Show;
        slots[AdviseSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, void*, uint*, int>)&Advise;
        slots[UnadviseSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, int>)&Unadvise;
        fixed (nint* table = slots)
        {
            var instance = (nint)table;
            var assembly = typeof(OpenFolderDialog).Assembly;
            var dialogType = assembly.GetType("Microsoft.Win32.WindowsFolderDialog", throwOnError: true)!;
            var callbackType = assembly.GetType("Microsoft.Win32.WindowsFolderDialogCallbackState", throwOnError: true)!;
            var callbacks = Activator.CreateInstance(callbackType, nonPublic: true)!;
            if (callbackFailure)
            {
                _ = callbackType.GetMethod("Capture", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(callbacks, [new InvalidOperationException("callback failure")]);
            }

            var method = dialogType.GetMethod("ShowCore", BindingFlags.Static | BindingFlags.NonPublic)!;
            var eventsType = assembly.GetType("Microsoft.Win32.WindowsFolderDialogEvents", throwOnError: true)!;
            var events = Activator.CreateInstance(eventsType, [new OpenFolderDialog(), callbacks])!;
            return (bool)method.Invoke(null, [(nint)(&instance), events, (nint)OwnerValue, callbacks])!;
        }
    }

    /// <summary>Records the event subscription.</summary>
    /// <param name="instance">The synthetic interface.</param>
    /// <param name="sink">The event sink.</param>
    /// <param name="cookie">Receives the subscription cookie.</param>
    /// <returns>A successful HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int Advise(nint instance, void* sink, uint* cookie)
    {
        _adviseCalls++;
        _hadSink = sink is not null;
        _order = (_order * OrderBase) + 1;
        *cookie = Cookie;
        return 0;
    }

    /// <summary>Returns a configured result without showing UI.</summary>
    /// <param name="instance">The synthetic interface.</param>
    /// <param name="owner">The supplied owner.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Show(nint instance, nint owner)
    {
        _showCalls++;
        _owner = owner;
        _order = (_order * OrderBase) + ShowStep;
        return _result;
    }

    /// <summary>Records the event unsubscription.</summary>
    /// <param name="instance">The synthetic interface.</param>
    /// <param name="cookie">The subscription cookie.</param>
    /// <returns>A successful HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Unadvise(nint instance, uint cookie)
    {
        _unadviseCalls++;
        _cookie = cookie;
        _order = (_order * OrderBase) + UnadviseStep;
        return _unadviseResult;
    }
}
