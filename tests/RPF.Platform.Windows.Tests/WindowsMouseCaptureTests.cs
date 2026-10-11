// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Checks native mouse capture without requiring physical pointer input.</summary>
[NotInParallel]
public sealed class WindowsMouseCaptureTests
{
    /// <summary>The reason for skipping the native Windows fixture on other platforms.</summary>
    private const string WindowsRequired = "Requires Win32 mouse capture.";

    /// <summary>The hidden test window width.</summary>
    private const int WindowWidth = 80;

    /// <summary>The hidden test window height.</summary>
    private const int WindowHeight = 60;

    /// <summary>The existing version-one ordered input packet contract size.</summary>
    private const uint EventPacketSize = 48;

    /// <summary>The optional backend exposes mouse loss provenance without changing the native packet ABI.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BackendExposesQueuedCaptureProvenanceAndRejectsUnavailableWindows()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsRequired);
            return;
        }

        var result = ObserveBackendProvenance();
        await Assert.That(result.FoundLoss).IsTrue();
        await Assert.That(result.StaleCapture).IsTrue();
        await Assert.That(result.GestureRecorded).IsTrue();
        await Assert.That(result.UnknownRejected).IsTrue();
        await Assert.That(result.ClosedRejected).IsTrue();
    }

    /// <summary>Queued genuine loss retains its old ownership while a later acquisition gets a new generation.</summary>
    /// <param name="theft">Whether another HWND takes capture instead of an intentional release.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReacquisitionBeforeQueueDrainPreservesOwnershipProvenance(bool theft)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsRequired);
            return;
        }

        var result = ObserveReacquisition(theft);
        await Assert.That(result.Reacquired).IsTrue();
        await Assert.That(result.NativeOwned).IsTrue();
        await Assert.That(result.GenerationChanged).IsTrue();
        await Assert.That(result.Cancellations).IsEqualTo(theft ? 1 : 0);
        await Assert.That(result.OriginalCaptureProvenance).IsTrue();
        await Assert.That(result.OriginalGestureProvenance).IsTrue();
    }

    /// <summary>Explicit capture survives button release, reports theft, and protects its replacement owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitCaptureSurvivesReleaseAndReportsNativeTheft()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsRequired);
            return;
        }

        var result = ObserveCapture();
        await Assert.That(result.Acquired).IsTrue();
        await Assert.That(result.BeforePress).IsTrue();
        await Assert.That(result.AfterRelease).IsTrue();
        await Assert.That(result.Cancellations).IsEqualTo(1);
        await Assert.That(result.StaleReleaseProtected).IsTrue();
        await Assert.That(result.Released).IsTrue();
        await Assert.That(result.ClosedRejected).IsTrue();
    }

    /// <summary>Runs all HWND operations synchronously on the same thread.</summary>
    /// <returns>The native observations.</returns>
    private static (bool Acquired, bool BeforePress, bool AfterRelease, int Cancellations, bool StaleReleaseProtected, bool Released, bool ClosedRejected) ObserveCapture()
    {
        using var first = WindowsWindow.Create("capture", WindowWidth, WindowHeight, show: false);
        using var second = WindowsWindow.Create("replacement", WindowWidth, WindowHeight, show: false);
        var acquired = first.TryCaptureMouse();
        var beforePress = UnsafeNativeMethods.GetCapture() == first.Handle;
        _ = UnsafeNativeMethods.SendMessage(first.Handle, Win32.WmLeftButtonDown, 1, 0);
        _ = UnsafeNativeMethods.SendMessage(first.Handle, Win32.WmLeftButtonUp, 0, 0);
        var afterRelease = UnsafeNativeMethods.GetCapture() == first.Handle;
        _ = second.TryCaptureMouse();
        var cancellations = 0;
        while (first.Input.TryDequeue(out var packet) > 0)
        {
            if (packet.Kind == RPF.Platform.Input.InputPacket.PointerCanceled)
            {
                cancellations++;
            }
        }

        first.ReleaseMouseCapture();
        var protectedOwner = UnsafeNativeMethods.GetCapture() == second.Handle;
        second.ReleaseMouseCapture();
        var released = UnsafeNativeMethods.GetCapture() == 0;
        first.Dispose();
        return (acquired, beforePress, afterRelease, cancellations, protectedOwner, released, !first.TryCaptureMouse());
    }

    /// <summary>Performs release or theft and a new acquisition before reading old input.</summary>
    /// <param name="theft">Whether another HWND takes capture.</param>
    /// <returns>The queued ownership observations.</returns>
    private static (bool Reacquired, bool NativeOwned, bool GenerationChanged, int Cancellations, bool OriginalCaptureProvenance, bool OriginalGestureProvenance) ObserveReacquisition(bool theft)
    {
        using var first = WindowsWindow.Create("old gesture", WindowWidth, WindowHeight, show: false);
        using var second = WindowsWindow.Create("thief", WindowWidth, WindowHeight, show: false);
        _ = UnsafeNativeMethods.SendMessage(first.Handle, Win32.WmLeftButtonDown, 1, 0);
        _ = first.TryCaptureMouse();
        var oldCapture = first.MouseCaptureGeneration;
        var oldGesture = first.MouseGestureGeneration;
        if (theft)
        {
            _ = second.TryCaptureMouse();
        }
        else
        {
            first.ReleaseMouseCapture();
        }

        var acquired = first.TryCaptureMouse();
        var owned = UnsafeNativeMethods.GetCapture() == first.Handle;
        var cancellations = 0;
        var captureMatches = true;
        var gestureMatches = true;
        while (first.Input.TryDequeue(out var packet) > 0)
        {
            if (packet.Kind != InputPacket.PointerCanceled)
            {
                continue;
            }

            cancellations++;
            captureMatches &= packet.MouseCaptureGeneration == oldCapture;
            gestureMatches &= packet.MouseGestureGeneration == oldGesture;
        }

        return (acquired, owned, first.MouseCaptureGeneration > oldCapture, cancellations, captureMatches, gestureMatches);
    }

    /// <summary>Observes the optional backend's managed provenance alongside its unchanged native event packet.</summary>
    /// <returns>The backend ownership observations.</returns>
    private static (bool FoundLoss, bool StaleCapture, bool GestureRecorded, bool UnknownRejected, bool ClosedRejected) ObserveBackendProvenance()
    {
        using var backend = new WindowsNativeWindowBackend();
        var first = backend.CreateHidden("capture owner"u8, WindowWidth, WindowHeight);
        var second = backend.CreateHidden("replacement owner"u8, WindowWidth, WindowHeight);
        _ = UnsafeNativeMethods.SendMessage(backend.GetWindowHandle(first), Win32.WmLeftButtonDown, 1, 0);
        _ = backend.TryCaptureMouse(first);
        _ = backend.TryCaptureMouse(second);
        _ = backend.TryCaptureMouse(first);
        var found = false;
        var stale = false;
        var gesture = false;
        while (backend.NextEvent(first, 1, EventPacketSize, out var packet) == 1)
        {
            if (packet.Kind != InputPacket.PointerCanceled)
            {
                continue;
            }

            var provenance = backend.GetMouseInputProvenance(first);
            found = true;
            stale = !backend.IsCurrentMouseCapture(first, provenance.CaptureGeneration);
            gesture = provenance.GestureGeneration != 0;
        }

        var unknownRejected = !backend.TryCaptureMouse(ulong.MaxValue);
        backend.ReleaseMouseCapture(ulong.MaxValue);
        _ = backend.Close(first);
        return (found, stale, gesture, unknownRejected, !backend.TryCaptureMouse(first));
    }
}
