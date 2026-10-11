// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;

namespace RPF.Presentation.Tests;

/// <summary>Checks preparation and ownership of an unshown window host.</summary>
[NotInParallel]
public sealed class EnsureHiddenWindowTests
{
    /// <summary>The borrowed test handle.</summary>
    private const int TestHandle = 42;

    /// <summary>The scenario timeout.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>EnsureHandle prepares only one host and Show reuses it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnsureHandlePreparesOnceAndShowReusesHost()
    {
        var result = await RunScenario(static (window, helper, factory) =>
        {
            var before = helper.Handle;
            var first = helper.EnsureHandle();
            var second = helper.EnsureHandle();
            var visibleBeforeShow = window.IsVisible;
            var showsBeforeShow = factory.Host.ShowCount;
            window.Show();
            return (before, first, second, visibleBeforeShow, showsBeforeShow, shown: helper.Handle, window.IsVisible, factory.HiddenCount, factory.CreateCount, factory.Host.ShowCount);
        });

        await Assert.That(result.before).IsEqualTo(IntPtr.Zero);
        await Assert.That(result.first).IsEqualTo((IntPtr)TestHandle);
        await Assert.That(result.second).IsEqualTo(result.first);
        await Assert.That(result.visibleBeforeShow).IsFalse();
        await Assert.That(result.showsBeforeShow).IsEqualTo(0);
        await Assert.That(result.shown).IsEqualTo(result.first);
        await Assert.That(result.IsVisible).IsTrue();
        await Assert.That(result.HiddenCount).IsEqualTo(1);
        await Assert.That(result.CreateCount).IsEqualTo(0);
        await Assert.That(result.ShowCount).IsEqualTo(1);
    }

    /// <summary>Ordinary Show initializes the source before showing the prepared host.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShowInitializesSourceBeforeShowingPreparedHost()
    {
        var result = await RunScenario(static (window, helper, factory) =>
        {
            var calls = 0;
            var shownDuringCallback = -1;
            var callbackHandle = IntPtr.Zero;
            window.SourceInitialized += (_, _) =>
            {
                calls++;
                shownDuringCallback = factory.Host.ShowCount;
                callbackHandle = helper.EnsureHandle();
            };
            window.Show();
            return (calls, shownDuringCallback, callbackHandle, shown: helper.Handle, factory.HiddenCount, factory.Host.ShowCount);
        });

        await Assert.That(result.calls).IsEqualTo(1);
        await Assert.That(result.shownDuringCallback).IsEqualTo(0);
        await Assert.That(result.callbackHandle).IsEqualTo((IntPtr)TestHandle);
        await Assert.That(result.shown).IsEqualTo(result.callbackHandle);
        await Assert.That(result.HiddenCount).IsEqualTo(1);
        await Assert.That(result.ShowCount).IsEqualTo(1);
    }

    /// <summary>Source initialization can safely reenter EnsureHandle before the host is shown.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceInitializedSeesHandleAndReentrantEnsureDoesNotNotifyAgain()
    {
        var result = await RunScenario(static (window, helper, factory) =>
        {
            var calls = 0;
            var callbackHandle = IntPtr.Zero;
            var callbackVisible = true;
            var callbackShows = -1;
            window.SourceInitialized += (_, _) =>
            {
                calls++;
                callbackHandle = helper.EnsureHandle();
                callbackVisible = window.IsVisible;
                callbackShows = factory.Host.ShowCount;
            };
            var handle = helper.EnsureHandle();
            window.Show();
            return (calls, callbackHandle, callbackVisible, callbackShows, handle, factory.HiddenCount, factory.Host.ShowCount);
        });

        await Assert.That(result.calls).IsEqualTo(1);
        await Assert.That(result.callbackHandle).IsEqualTo((IntPtr)TestHandle);
        await Assert.That(result.handle).IsEqualTo(result.callbackHandle);
        await Assert.That(result.callbackVisible).IsFalse();
        await Assert.That(result.callbackShows).IsEqualTo(0);
        await Assert.That(result.HiddenCount).IsEqualTo(1);
        await Assert.That(result.ShowCount).IsEqualTo(1);
    }

    /// <summary>A failing source callback propagates while retaining the prepared host.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceInitializedFailureLeavesHostAvailable()
    {
        var result = await RunScenario(static (window, helper, factory) =>
        {
            var expected = new InvalidOperationException("source callback");
            var calls = 0;
            window.SourceInitialized += (_, _) =>
            {
                calls++;
                throw expected;
            };
            Exception? failure = null;
            try
            {
                _ = helper.EnsureHandle();
            }
            catch (InvalidOperationException exception)
            {
                failure = exception;
            }

            var handle = helper.EnsureHandle();
            return (expected, failure, calls, handle, factory.HiddenCount, factory.Host.DisposeCount);
        });

        await Assert.That(result.failure).IsSameReferenceAs(result.expected);
        await Assert.That(result.calls).IsEqualTo(1);
        await Assert.That(result.handle).IsEqualTo((IntPtr)TestHandle);
        await Assert.That(result.HiddenCount).IsEqualTo(1);
        await Assert.That(result.DisposeCount).IsEqualTo(0);
    }

    /// <summary>Closing from the initialization callback invalidates the resulting handle.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceInitializedCanClosePreparedWindow()
    {
        var result = await RunScenario(static (window, helper, factory) =>
        {
            var calls = 0;
            window.SourceInitialized += (_, _) =>
            {
                calls++;
                window.Close();
            };
            var handle = helper.EnsureHandle();
            return (calls, handle, factory.Host.ShowCount, factory.Host.DisposeCount);
        });

        await Assert.That(result.calls).IsEqualTo(1);
        await Assert.That(result.handle).IsEqualTo(IntPtr.Zero);
        await Assert.That(result.ShowCount).IsEqualTo(0);
        await Assert.That(result.DisposeCount).IsEqualTo(1);
    }

    /// <summary>Closing allows an existing handle but rejects new native host creation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClosingCanUseExistingHandleButCannotCreateOne()
    {
        var withoutHost = await RunScenario(static (window, helper, factory) =>
        {
            Exception? failure = null;
            window.Closing += (_, _) =>
            {
                try
                {
                    _ = helper.EnsureHandle();
                }
                catch (InvalidOperationException exception)
                {
                    failure = exception;
                }
            };
            window.Close();
            return (failure, factory.HiddenCount);
        });
        var withHost = await RunScenario(static (window, helper, factory) =>
        {
            _ = helper.EnsureHandle();
            var duringClosing = IntPtr.Zero;
            window.Closing += (_, _) => duringClosing = helper.EnsureHandle();
            window.Close();
            return (duringClosing, factory.HiddenCount);
        });

        await Assert.That(withoutHost.failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(withoutHost.HiddenCount).IsEqualTo(0);
        await Assert.That(withHost.duringClosing).IsEqualTo((IntPtr)TestHandle);
        await Assert.That(withHost.HiddenCount).IsEqualTo(1);
    }

    /// <summary>Closing a prepared window retires its host without ever showing it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CloseBeforeShowRetiresPreparedHost()
    {
        var result = await RunScenario(static (window, helper, factory) =>
        {
            var handle = helper.EnsureHandle();
            window.Close();
            return (handle, after: helper.Handle, factory.Host.ShowCount, factory.Host.DisposeCount);
        });

        await Assert.That(result.handle).IsEqualTo((IntPtr)TestHandle);
        await Assert.That(result.after).IsEqualTo(IntPtr.Zero);
        await Assert.That(result.ShowCount).IsEqualTo(0);
        await Assert.That(result.DisposeCount).IsEqualTo(1);
    }

    /// <summary>Dispatcher shutdown retires an unshown prepared host.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownRetiresPreparedHost()
    {
        var result = await RunScenario(static (window, helper, factory) =>
        {
            var handle = helper.EnsureHandle();
            window.Dispatcher.InvokeShutdown();
            return (handle, after: helper.Handle, factory.Host.ShowCount, factory.Host.DisposeCount);
        });

        await Assert.That(result.handle).IsEqualTo((IntPtr)TestHandle);
        await Assert.That(result.after).IsEqualTo(IntPtr.Zero);
        await Assert.That(result.ShowCount).IsEqualTo(0);
        await Assert.That(result.DisposeCount).IsEqualTo(1);
    }

    /// <summary>Runs a scenario on its own dispatcher thread.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="scenario">The scenario to observe.</param>
    /// <returns>The scenario observations.</returns>
    private static Task<T> RunScenario<T>(Func<Window, WindowInteropHelper, HostFactory, T> scenario)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var previous = PresentationRuntime.HostFactory;
            var factory = new HostFactory(new Host());
            PresentationRuntime.HostFactory = factory;
            var window = new Window();
            try
            {
                var result = scenario(window, new(window), factory);
                window.Close();
                completion.SetResult(result);
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
            finally
            {
                PresentationRuntime.HostFactory = previous;
            }
        }) { IsBackground = true };
        thread.Start();
        return completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
    }

    /// <summary>Provides an already-open but unshown native host.</summary>
    /// <param name="host">The supplied host.</param>
    private sealed class HostFactory(Host host) : IPresentationHostFactory, IHiddenWindowHostFactory
    {
        /// <summary>Gets the host supplied by this factory.</summary>
        internal Host Host { get; } = host;

        /// <summary>Gets the hidden creation count.</summary>
        internal int HiddenCount { get; private set; }

        /// <summary>Gets the ordinary creation count.</summary>
        internal int CreateCount { get; private set; }

        /// <inheritdoc />
        public IWindowHost Create(Window window)
        {
            CreateCount++;
            return Host;
        }

        /// <inheritdoc />
        public IWindowHost? CreateHidden(Window window)
        {
            HiddenCount++;
            return Host;
        }
    }

    /// <summary>Observes the prepared host's lifetime and borrowed handle.</summary>
    private sealed class Host : IWin32WindowHost
    {
        /// <inheritdoc />
        public bool IsOpen { get; private set; } = true;

        /// <inheritdoc />
        public bool Topmost { get; set; }

        /// <inheritdoc />
        IntPtr IWin32WindowHost.WindowHandle => (IntPtr)TestHandle;

        /// <summary>Gets the show count.</summary>
        internal int ShowCount { get; private set; }

        /// <summary>Gets the disposal count.</summary>
        internal int DisposeCount { get; private set; }

        /// <inheritdoc />
        public void Show() => ShowCount++;

        /// <inheritdoc />
        public void Pump()
        {
        }

        /// <inheritdoc />
        public void Invalidate()
        {
        }

        /// <inheritdoc />
        public void Dispose()
        {
            IsOpen = false;
            DisposeCount++;
        }
    }
}
