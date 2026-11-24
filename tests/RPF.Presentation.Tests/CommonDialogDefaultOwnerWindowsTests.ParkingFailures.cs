// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks failure delivery from the application parking window.</summary>
public sealed partial class CommonDialogDefaultOwnerWindowsTests
{
    /// <summary>Native callback failures reach the dispatcher and retain their identity.</summary>
    /// <param name="handled">Whether the application handles the failure.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ParkingCallbackFailureReachesDispatcher(bool handled)
    {
        if (!Enabled())
        {
            Skip.Test(InteractiveDesktopRequired);
            return;
        }

        var result = await RunOnThread(() => ProbeParkingFailure(handled));
        await Assert.That(result.Reported).IsTrue();
        await Assert.That(result.Propagated).IsEqualTo(!handled);
        await Assert.That(result.WindowAlive).IsFalse();
    }

    /// <summary>Native destruction removes the published owner and restores the temporary-owner fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExternallyDestroyedParkingOwnerIsNotPublished()
    {
        if (!Enabled())
        {
            Skip.Test(InteractiveDesktopRequired);
            return;
        }

        var result = await RunOnThread(ProbeExternalParkingDestruction);
        await Assert.That(result.Destroyed).IsTrue();
        await Assert.That(result.Published).IsFalse();
        await Assert.That(result.TemporaryOwner).IsNotEqualTo((nint)0);
        await Assert.That(result.TemporaryOwnerAliveAfter).IsFalse();
        await Assert.That(result.Deactivated).IsTrue();
    }

    /// <summary>Destroys the owner directly and opens another ownerless probe.</summary>
    /// <returns>The native and application observations.</returns>
    private static (bool Destroyed, bool Published, nint TemporaryOwner, bool TemporaryOwnerAliveAfter, bool Deactivated) ProbeExternalParkingDestruction()
    {
        var current = typeof(Application).GetField(CurrentFieldName, BindingFlags.Static | BindingFlags.NonPublic)!;
        var previousApplication = current.GetValue(null);
        current.SetValue(null, null);
        try
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var destroyed = false;
            var published = true;
            nint temporaryOwner = 0;
            var temporaryOwnerAliveAfter = true;
            var deactivated = false;
            app.Deactivated += (_, _) => deactivated = true;
            _ = app.Dispatcher.BeginInvoke(() =>
            {
                var owner = CaptureDefaultOwner();
                _ = NativeMethods.SendMessage(owner, 0x001C, 1, 0);
                destroyed = NativeMethods.DestroyWindow(owner);
                published = PresentationRuntime.WindowsApplicationHandlesSessionEnding;
                _ = typeof(Application).GetMethod("NotifyWindowActivation", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(app, [false]);
                temporaryOwner = CaptureDefaultOwner();
                temporaryOwnerAliveAfter = NativeMethods.IsWindow(temporaryOwner);
                app.Shutdown();
            });
            _ = app.Run();
            return (destroyed, published, temporaryOwner, temporaryOwnerAliveAfter, deactivated);
        }
        finally
        {
            current.SetValue(null, previousApplication);
        }
    }

    /// <summary>Raises an activation failure through the native owner.</summary>
    /// <param name="handled">Whether to handle the dispatcher exception.</param>
    /// <returns>The exception and window observations.</returns>
    private static (bool Reported, bool Propagated, bool WindowAlive) ProbeParkingFailure(bool handled)
    {
        var current = typeof(Application).GetField(CurrentFieldName, BindingFlags.Static | BindingFlags.NonPublic)!;
        var previousApplication = current.GetValue(null);
        current.SetValue(null, null);
        try
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var failure = new InvalidOperationException("parking activation failure");
            var reported = false;
            var propagated = false;
            nint owner = 0;
            app.Activated += (_, _) => throw failure;
            app.DispatcherUnhandledException += (_, e) =>
            {
                reported = ReferenceEquals(e.Exception, failure);
                e.Handled = handled;
            };
            _ = app.Dispatcher.BeginInvoke(() =>
            {
                owner = CaptureDefaultOwner();
                _ = NativeMethods.SendMessage(owner, 0x001C, 1, 0);
                _ = app.Dispatcher.BeginInvoke(app.Shutdown);
            });
            try
            {
                _ = app.Run();
            }
            catch (InvalidOperationException error)
            {
                propagated = ReferenceEquals(error, failure);
            }

            return (reported, propagated, NativeMethods.IsWindow(owner));
        }
        finally
        {
            current.SetValue(null, previousApplication);
        }
    }

    /// <summary>Native test message operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Sends an activation message to the captured application owner.</summary>
        /// <param name="window">The target HWND.</param>
        /// <param name="message">The message identifier.</param>
        /// <param name="wordParameter">The activation state.</param>
        /// <param name="longParameter">The second argument.</param>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
        internal static partial nint SendMessage(nint window, uint message, nint wordParameter, nint longParameter);
    }
}
