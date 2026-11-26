// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks the internal native lifetime signal independently of managed window close events.</summary>
public sealed partial class FolderDialogOwnerCancellationTests
{
    /// <summary>The bound for the independent native owner lifetime.</summary>
    private const int RetirementTimeoutSeconds = 10;

    /// <summary>Native owner retirement cancels a platform dialog on its caller without managed close events.</summary>
    /// <returns>The asynchronous assertions over an independent owner dispatcher.</returns>
    [Test]
    public async Task DispatcherRetirementSignalsOwnerCancellationWithoutManagedClose()
    {
        var completion = new TaskCompletionSource<(bool Cancelled, bool Affinity, int Closing, int Closed, bool HostCleared)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                (bool Cancelled, bool Affinity, int Closing, int Closed, bool HostCleared) observed = default;
                FileDialogOwnerTests.WithApplicationOwner(owner =>
                {
                    var closing = 0;
                    var closed = 0;
                    owner.Closing += (_, _) => closing++;
                    owner.Closed += (_, _) => closed++;
                    var service = new RetirementService();
                    var previous = PresentationRuntime.FolderDialogService;
                    try
                    {
                        PresentationRuntime.FolderDialogService = service;
                        var dialog = new OpenFolderDialog();
                        SetOwner(dialog, owner);
                        _ = ShowPlatform(dialog);
                        observed = (service.Cancelled, service.CallbackOnCaller, closing, closed, owner.NativeHost is null);
                    }
                    finally
                    {
                        PresentationRuntime.FolderDialogService = previous;
                    }
                });
                completion.SetResult(observed);
            }
            catch (Exception exception)
            {
                _ = completion.TrySetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(RetirementTimeoutSeconds));
        await Assert.That(thread.Join(TimeSpan.FromSeconds(RetirementTimeoutSeconds))).IsTrue();
        await Assert.That(result.Cancelled).IsTrue();
        await Assert.That(result.Affinity).IsTrue();
        await Assert.That(result.Closing).IsEqualTo(0);
        await Assert.That(result.Closed).IsEqualTo(0);
        await Assert.That(result.HostCleared).IsTrue();
    }

    /// <summary>Requests dispatcher retirement while observing the public platform-service owner token.</summary>
    private sealed class RetirementService : ICancellableFolderDialogService
    {
        /// <summary>The original platform-service caller.</summary>
        private Thread? _caller;

        /// <summary>Gets whether native source retirement signalled cancellation.</summary>
        internal bool Cancelled { get; private set; }

        /// <summary>Gets whether cancellation stayed on the original caller.</summary>
        internal bool CallbackOnCaller { get; private set; }

        /// <inheritdoc />
        public bool Show(OpenFolderDialog dialog, Window? owner, Func<string[], bool> acceptSelection) => throw new InvalidOperationException("Expected cancellable overload.");

        /// <inheritdoc />
        public bool Show(OpenFolderDialog dialog, Window? owner, Func<string[], bool> acceptSelection, CancellationToken ownerClosed)
        {
            _caller = Thread.CurrentThread;
            using var registration = ownerClosed.Register(static state => ((RetirementService)state!).ObserveCancellation(), this);
            Dispatcher.CurrentDispatcher.InvokeShutdown();
            return false;
        }

        /// <summary>Records native lifetime cancellation without capturing an application callback.</summary>
        private void ObserveCancellation()
        {
            Cancelled = true;
            CallbackOnCaller = ReferenceEquals(_caller, Thread.CurrentThread);
        }
    }
}
