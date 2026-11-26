// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows.Threading;
using Microsoft.Win32;
using RPF.Presentation;

namespace RPF.Presentation.Tests;

/// <summary>Checks the owner-close contract passed to optional folder-dialog services.</summary>
[NotInParallel]
public sealed partial class FolderDialogOwnerCancellationTests
{
    /// <summary>The selection returned by test services.</summary>
    private const string Selected = "selected";

    /// <summary>A committed close during FolderOk cancels the dialog without changing selection rollback semantics.</summary>
    /// <param name="veto">Whether FolderOk rejects the selection.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OwnerCloseDuringAcceptanceCancelsAndPreservesSelectionOutcome(bool veto)
    {
        const string Previous = "previous";
        var previous = PresentationRuntime.FolderDialogService;
        var owner = new Window();
        var service = new CallbackService(Selected);
        var dialog = new OpenFolderDialog { FolderName = Previous };
        dialog.FolderOk += (_, args) =>
        {
            owner.Close();
            args.Cancel = veto;
        };

        try
        {
            PresentationRuntime.FolderDialogService = service;
            SetOwner(dialog, owner);
            var result = ShowPlatform(dialog);
            await Assert.That(result).IsFalse();
            await Assert.That(service.CancellationObserved).IsTrue();
            await Assert.That(service.Calls).IsEqualTo(1);
            await Assert.That(dialog.FolderName).IsEqualTo(veto ? Previous : Selected);
        }
        finally
        {
            PresentationRuntime.FolderDialogService = previous;
        }
    }

    /// <summary>Owner closure still cancels when FolderOk throws after closing the owner.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OwnerCloseDuringThrowingAcceptanceCancelsAndRestoresSelection()
    {
        var previous = PresentationRuntime.FolderDialogService;
        var owner = new Window();
        var service = new CallbackService(Selected);
        var dialog = new OpenFolderDialog { FolderName = "previous" };
        dialog.FolderOk += (_, _) =>
        {
            owner.Close();
            throw new InvalidOperationException("callback failure");
        };
        try
        {
            PresentationRuntime.FolderDialogService = service;
            SetOwner(dialog, owner);
            await Assert.That(ShowPlatform(dialog)).IsFalse();
            await Assert.That(service.CancellationObserved).IsTrue();
            await Assert.That(dialog.FolderName).IsEqualTo("previous");
        }
        finally
        {
            PresentationRuntime.FolderDialogService = previous;
        }
    }

    /// <summary>A vetoed window close must not cancel the native dialog.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task VetoedOwnerCloseDoesNotCancel()
    {
        var previous = PresentationRuntime.FolderDialogService;
        var owner = new Window();
        CancelEventHandler veto = static (_, args) => args.Cancel = true;
        owner.Closing += veto;
        var service = new CallbackService(Selected);
        var dialog = new OpenFolderDialog();
        dialog.FolderOk += (_, _) => owner.Close();
        bool result;
        bool cancelled;
        try
        {
            PresentationRuntime.FolderDialogService = service;
            SetOwner(dialog, owner);
            result = ShowPlatform(dialog);
            cancelled = service.CancellationObserved;
        }
        finally
        {
            owner.Closing -= veto;
            owner.Close();
            PresentationRuntime.FolderDialogService = previous;
        }

        await Assert.That(result).IsTrue();
        await Assert.That(cancelled).IsFalse();
        await Assert.That(service.Token.IsCancellationRequested).IsFalse();
    }

    /// <summary>An owner that has already closed does not enter a cancellable platform service.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AlreadyClosedOwnerDoesNotEnterService()
    {
        var previous = PresentationRuntime.FolderDialogService;
        var owner = new Window();
        owner.Close();
        var service = new CallbackService(Selected);
        var dialog = new OpenFolderDialog();
        try
        {
            PresentationRuntime.FolderDialogService = service;
            SetOwner(dialog, owner);
            await Assert.That(ShowPlatform(dialog)).IsFalse();
            await Assert.That(service.Calls).IsEqualTo(0);
        }
        finally
        {
            PresentationRuntime.FolderDialogService = previous;
        }
    }

    /// <summary>Committed owner closure stops a service's nested dispatcher frame.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OwnerCloseStopsServiceFrame()
    {
        var previous = PresentationRuntime.FolderDialogService;
        var owner = new Window();
        var service = new FrameService();
        var dialog = new OpenFolderDialog();
        bool result;
        try
        {
            PresentationRuntime.FolderDialogService = service;
            SetOwner(dialog, owner);
            result = ShowPlatform(dialog);
        }
        finally
        {
            PresentationRuntime.FolderDialogService = previous;
        }

        await Assert.That(result).IsFalse();
        await Assert.That(service.Cancelled).IsTrue();
        await Assert.That(service.TimedOut).IsFalse();
    }

    /// <summary>Existing services without the optional capability continue to receive selections.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LegacyServiceRemainsSupported()
    {
        var previous = PresentationRuntime.FolderDialogService;
        var dialog = new OpenFolderDialog();
        bool result;
        try
        {
            PresentationRuntime.FolderDialogService = new LegacyService();
            result = ShowPlatform(dialog);
        }
        finally
        {
            PresentationRuntime.FolderDialogService = previous;
        }

        await Assert.That(result).IsTrue();
        await Assert.That(dialog.FolderName).IsEqualTo(Selected);
    }

    /// <summary>An ownerless dialog supplies a token that cannot be cancelled by owner closure.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OwnerlessDialogUsesNonCancellableToken()
    {
        var previous = PresentationRuntime.FolderDialogService;
        var service = new CallbackService(Selected);
        bool result;
        try
        {
            PresentationRuntime.FolderDialogService = service;
            result = ShowPlatform(new());
        }
        finally
        {
            PresentationRuntime.FolderDialogService = previous;
        }

        await Assert.That(result).IsTrue();
        await Assert.That(service.Token.CanBeCanceled).IsFalse();
    }

    /// <summary>Sets the owner normally assigned by the common-dialog presentation scope.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="owner">The managed owner.</param>
    private static void SetOwner(OpenFolderDialog dialog, Window owner) =>
        typeof(CommonDialog).GetProperty("DialogOwner", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(dialog, owner);

    /// <summary>Runs the platform-service branch independently of the host operating system.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <returns>The service result.</returns>
    private static bool ShowPlatform(OpenFolderDialog dialog) =>
        (bool)typeof(OpenFolderDialog).GetMethod("ShowPlatformDialog", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(dialog, null)!;

    /// <summary>Submits one selection and observes the supplied owner-close token.</summary>
    /// <param name="selected">The selected path.</param>
    private sealed class CallbackService(string selected) : ICancellableFolderDialogService
    {
        /// <summary>Gets the invocation count.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets whether closure was observed during acceptance.</summary>
        internal bool CancellationObserved { get; private set; }

        /// <summary>Gets the token supplied for the presentation.</summary>
        internal CancellationToken Token { get; private set; }

        /// <inheritdoc/>
        public bool Show(OpenFolderDialog dialog, Window? owner, Func<string[], bool> acceptSelection) => throw new InvalidOperationException("Expected cancellable overload.");

        /// <inheritdoc/>
        public bool Show(OpenFolderDialog dialog, Window? owner, Func<string[], bool> acceptSelection, CancellationToken ownerClosed)
        {
            Calls++;
            Token = ownerClosed;
            using var registration = ownerClosed.Register(static state => ((CallbackService)state!).CancellationObserved = true, this);
            return acceptSelection([selected]);
        }
    }

    /// <summary>Runs a frame like a native dialog and closes its owner from the dispatcher.</summary>
    private sealed class FrameService : ICancellableFolderDialogService
    {
        /// <summary>The bound for a broken cancellation signal.</summary>
        private const int WatchdogSeconds = 2;

        /// <summary>Gets whether the owner-close token was signalled.</summary>
        internal bool Cancelled { get; private set; }

        /// <summary>Gets whether the watchdog stopped the frame.</summary>
        internal bool TimedOut { get; private set; }

        /// <inheritdoc/>
        public bool Show(OpenFolderDialog dialog, Window? owner, Func<string[], bool> acceptSelection) => throw new InvalidOperationException("Expected cancellable overload.");

        /// <inheritdoc/>
        public bool Show(OpenFolderDialog dialog, Window? owner, Func<string[], bool> acceptSelection, CancellationToken ownerClosed)
        {
            var frame = new DispatcherFrame();
            using var registration = ownerClosed.Register(static state => ((DispatcherFrame)state!).Continue = false, frame);
            var watchdog = new DispatcherTimer { Interval = TimeSpan.FromSeconds(WatchdogSeconds) };
            watchdog.Tick += (_, _) =>
            {
                TimedOut = true;
                frame.Continue = false;
            };
            try
            {
                watchdog.Start();
                _ = Dispatcher.CurrentDispatcher.BeginInvoke(owner!.Close);
                Dispatcher.PushFrame(frame);
                Cancelled = ownerClosed.IsCancellationRequested;
                return false;
            }
            finally
            {
                watchdog.Stop();
            }
        }
    }

    /// <summary>Represents an existing service without owner-close cancellation.</summary>
    private sealed class LegacyService : IFolderDialogService
    {
        /// <inheritdoc/>
        public bool Show(OpenFolderDialog dialog, Window? owner, Func<string[], bool> acceptSelection) => acceptSelection([Selected]);
    }
}
