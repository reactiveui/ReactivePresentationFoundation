// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises the lifetime of a Wayland owner exported for a GTK dialog.</summary>
[NotInParallel]
public sealed class GtkDialogParentLifecycleTests
{
    /// <summary>The deferred callback arrives after two owner pump iterations.</summary>
    private const int DeferredPumpCount = 2;

    /// <summary>The maximum wait for an isolated owner thread.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>A pending export pumps the owner and retains the lease until the parent is disposed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AsynchronousExportPumpsOwnerAndRetainsLease()
    {
        var host = new ExportHost { Token = "wayland-handle", CompleteAfterPumps = DeferredPumpCount };
        var (parentCreated, pumps, disposedBefore, disposedAfter) = await RunWithOwner(host, owner =>
        {
            var parent = CreateParent(owner);
            var before = host.Lease.DisposeCount;
            var created = parent is not null;
            var pumpCount = host.ExportPumps;
            parent?.Dispose();
            return (created, pumpCount, before, host.Lease.DisposeCount);
        });

        await Assert.That(parentCreated).IsTrue();
        await Assert.That(pumps).IsEqualTo(DeferredPumpCount);
        await Assert.That(disposedBefore).IsEqualTo(0);
        await Assert.That(disposedAfter).IsEqualTo(1);
    }

    /// <summary>A dispatcher frame exit request does not abandon a pending native parent export.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExportContinuesAfterExitAllFrames()
    {
        var host = new ExportHost { Token = "wayland-handle", CompleteAfterPumps = DeferredPumpCount, ExitOnFirstPump = true };
        var (created, pumps, disposals) = await RunWithOwner(host, owner =>
        {
            using var parent = CreateParent(owner);
            return (parent is not null, host.ExportPumps, host.Lease.DisposeCount);
        });

        await Assert.That(created).IsTrue();
        await Assert.That(pumps).IsEqualTo(DeferredPumpCount);
        await Assert.That(disposals).IsEqualTo(0);
        await Assert.That(host.Lease.DisposeCount).IsEqualTo(1);
    }

    /// <summary>A dispatcher shutdown still terminates an incomplete parent export.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownTerminatesExport()
    {
        var host = new ExportHost { ShutdownOnFirstPump = true };
        var (failure, pumps, disposals) = await RunWithOwner(host, owner =>
        {
            Exception? failure = null;
            try
            {
                CreateParent(owner)?.Dispose();
            }
            catch (TargetInvocationException exception)
            {
                failure = exception.InnerException;
            }

            return (failure, host.ExportPumps, host.Lease.DisposeCount);
        }).WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(pumps).IsEqualTo(1);
        await Assert.That(disposals).IsEqualTo(1);
    }

    /// <summary>An unsupported export returns no parent without pumping the host.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnsupportedExportReturnsNull()
    {
        var host = new ExportHost { Unsupported = true };
        var (parent, pumps, disposals) = await RunWithOwner(host, owner =>
        {
            var parent = CreateParent(owner);
            return (parent, host.ExportPumps, host.Lease.DisposeCount);
        });

        await Assert.That(parent).IsNull();
        await Assert.That(pumps).IsEqualTo(0);
        await Assert.That(disposals).IsEqualTo(0);
    }

    /// <summary>Invalid compositor tokens fail and release their export lease.</summary>
    /// <param name="token">The invalid token.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("")]
    [Arguments("invalid\0token")]
    public async Task InvalidTokenReleasesLease(string token)
    {
        var host = new ExportHost { Token = token, CompleteAfterPumps = 1 };
        var (failure, disposals) = await RunWithOwner(host, owner =>
        {
            Exception? failure = null;
            try
            {
                CreateParent(owner)?.Dispose();
            }
            catch (TargetInvocationException exception)
            {
                failure = exception.InnerException;
            }

            return (failure, host.Lease.DisposeCount);
        });

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(disposals).IsEqualTo(1);
    }

    /// <summary>Closing the owner before a token arrives terminates the wait and releases the lease.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerClosingDuringExportReleasesLease()
    {
        var host = new ExportHost { CloseOnPump = true };
        var (failure, pumps, open, disposals) = await RunWithOwner(host, owner =>
        {
            host.OnClose = owner.Close;
            Exception? failure = null;
            try
            {
                CreateParent(owner)?.Dispose();
            }
            catch (TargetInvocationException exception)
            {
                failure = exception.InnerException;
            }

            return (failure, host.ExportPumps, host.IsOpen, host.Lease.DisposeCount);
        });

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(pumps).IsEqualTo(1);
        await Assert.That(open).IsFalse();
        await Assert.That(disposals).IsEqualTo(1);
    }

    /// <summary>Invokes the internal parent helper without changing production visibility.</summary>
    /// <param name="owner">The managed owner.</param>
    /// <returns>The exported parent's disposable lifetime, when supported.</returns>
    private static IDisposable? CreateParent(Window owner)
    {
        var type = typeof(CommonDialog).Assembly.GetType("Microsoft.Win32.GtkDialogParent", throwOnError: true)!;
        var method = type.GetMethod("TryCreate", BindingFlags.Static | BindingFlags.NonPublic)!;
        return (IDisposable?)method.Invoke(null, [owner]);
    }

    /// <summary>Runs a window scenario on a dedicated thread while restoring the global factory.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="host">The fake owner host.</param>
    /// <param name="operation">The synchronous scenario.</param>
    /// <returns>The scenario result.</returns>
    private static Task<T> RunWithOwner<T>(ExportHost host, Func<Window, T> operation)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var previous = PresentationRuntime.HostFactory;
            try
            {
                PresentationRuntime.HostFactory = new HostFactory(host);
                var owner = new Window();
                T observation;
                try
                {
                    owner.Show();
                    observation = operation(owner);
                }
                finally
                {
                    owner.Close();
                }

                PresentationRuntime.HostFactory = previous;
                completion.SetResult(observation);
            }
            catch (Exception exception)
            {
                _ = completion.TrySetException(exception);
            }
            finally
            {
                PresentationRuntime.HostFactory = previous;
            }
        }) { IsBackground = true };
        thread.Start();
        return completion.Task;
    }

    /// <summary>Supplies the fake window host.</summary>
    /// <param name="host">The host to attach.</param>
    private sealed class HostFactory(ExportHost host) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => host;
    }

    /// <summary>Models an export callback delivered by the owner event pump.</summary>
    private sealed class ExportHost : IWaylandDialogParentHost
    {
        /// <summary>The pending compositor callback.</summary>
        private Action<string>? _callback;

        /// <inheritdoc />
        public bool IsOpen { get; private set; }

        /// <inheritdoc />
        public bool Topmost { get; set; }

        /// <summary>Gets or sets whether exporting is unsupported.</summary>
        internal bool Unsupported { get; set; }

        /// <summary>Gets or sets the returned token.</summary>
        internal string Token { get; set; } = "token";

        /// <summary>Gets or sets the number of export pump iterations before delivery.</summary>
        internal int CompleteAfterPumps { get; set; }

        /// <summary>Gets or sets whether to close the owner on the first export pump.</summary>
        internal bool CloseOnPump { get; set; }

        /// <summary>Gets or sets whether to request dispatcher frame exit on the first export pump.</summary>
        internal bool ExitOnFirstPump { get; set; }

        /// <summary>Gets or sets whether to shut down the dispatcher on the first export pump.</summary>
        internal bool ShutdownOnFirstPump { get; set; }

        /// <summary>Gets or sets the owner close action.</summary>
        internal Action? OnClose { get; set; }

        /// <summary>Gets the count of pump iterations during export.</summary>
        internal int ExportPumps { get; private set; }

        /// <summary>Gets the export lease.</summary>
        internal Lease Lease { get; } = new();

        /// <inheritdoc />
        public IDisposable? TryExportDialogParent(Action<string> handleReady)
        {
            if (Unsupported)
            {
                return null;
            }

            _callback = handleReady;
            return Lease;
        }

        /// <inheritdoc />
        public void Show() => IsOpen = true;

        /// <inheritdoc />
        public void Dispose() => IsOpen = false;

        /// <inheritdoc />
        public void Invalidate()
        {
        }

        /// <inheritdoc />
        public void Pump()
        {
            if (_callback is null)
            {
                return;
            }

            ExportPumps++;
            if (ExitOnFirstPump && ExportPumps == 1)
            {
                System.Windows.Threading.Dispatcher.ExitAllFrames();
            }

            if (ShutdownOnFirstPump && ExportPumps == 1)
            {
                System.Windows.Threading.Dispatcher.CurrentDispatcher.InvokeShutdown();
            }

            if (CloseOnPump)
            {
                OnClose?.Invoke();
            }
            else if (ExportPumps == CompleteAfterPumps)
            {
                var callback = _callback;
                _callback = null;
                callback(Token);
            }
        }
    }

    /// <summary>Records export-lease disposal.</summary>
    private sealed class Lease : IDisposable
    {
        /// <summary>Gets the number of disposal calls.</summary>
        internal int DisposeCount { get; private set; }

        /// <inheritdoc />
        public void Dispose() => DisposeCount++;
    }
}
