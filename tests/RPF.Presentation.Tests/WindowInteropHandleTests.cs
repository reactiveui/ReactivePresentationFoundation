// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Interop;
using RPF.Presentation;

namespace RPF.Presentation.Tests;

/// <summary>Checks the window helper's borrowed native handle.</summary>
[NotInParallel]
public sealed class WindowInteropHandleTests
{
    /// <summary>The initial borrowed handle.</summary>
    private const int InitialHandle = 17;

    /// <summary>The replacement borrowed handle.</summary>
    private const int UpdatedHandle = 29;

    /// <summary>The expected number of live handle reads.</summary>
    private const int ExpectedReads = 4;

    /// <summary>Reads the current handle throughout a window's lifetime.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HandleTracksLiveHostAcrossShowHideAndClose()
    {
        var host = new Win32Host { Handle = new(InitialHandle) };
        var (before, shown, ensured, updated, hidden, after, reads) = await RunWithHost(host, (window, helper) =>
        {
            var before = helper.Handle;
            window.Show();
            var shown = helper.Handle;
            var ensured = helper.EnsureHandle();
            host.Handle = new(UpdatedHandle);
            var updated = helper.Handle;
            window.Visibility = Visibility.Hidden;
            var hidden = helper.Handle;
            window.Close();
            return (before, shown, ensured, updated, hidden, helper.Handle, host.Reads);
        });

        await Assert.That(before).IsEqualTo(IntPtr.Zero);
        await Assert.That(shown).IsEqualTo((IntPtr)InitialHandle);
        await Assert.That(ensured).IsEqualTo((IntPtr)InitialHandle);
        await Assert.That(updated).IsEqualTo((IntPtr)UpdatedHandle);
        await Assert.That(hidden).IsEqualTo((IntPtr)UpdatedHandle);
        await Assert.That(after).IsEqualTo(IntPtr.Zero);
        await Assert.That(reads).IsEqualTo(ExpectedReads);
    }

    /// <summary>A host without the Windows capability exposes no handle.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HandleIsZeroForHostWithoutWindowsCapability()
    {
        var handle = await RunWithHost(new Host(), static (window, helper) =>
        {
            window.Show();
            return helper.Handle;
        });

        await Assert.That(handle).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>A closed host does not expose its stale handle.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HandleIsZeroWhenHostIsNotOpen()
    {
        var host = new Win32Host { Handle = new(InitialHandle) };
        var (handle, reads) = await RunWithHost(host, (window, helper) =>
        {
            window.Show();
            host.Dispose();
            return (helper.Handle, host.Reads);
        });

        await Assert.That(handle).IsEqualTo(IntPtr.Zero);
        await Assert.That(reads).IsEqualTo(0);
    }

    /// <summary>Reading a handle from another thread enforces window thread affinity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HandleRejectsAccessFromAnotherThread()
    {
        var helper = new WindowInteropHelper(new Window());
        var failure = await Task.Run(() =>
        {
            try
            {
                _ = helper.Handle;
                return null;
            }
            catch (InvalidOperationException exception)
            {
                return exception;
            }
        });

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Runs window operations on a dedicated owning thread.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="host">The host to attach.</param>
    /// <param name="operation">The scenario to observe.</param>
    /// <returns>The scenario observations.</returns>
    internal static Task<T> RunWithHost<T>(IWindowHost host, Func<Window, WindowInteropHelper, T> operation)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var previous = PresentationRuntime.HostFactory;
            PresentationRuntime.HostFactory = new HostFactory(host);
            var window = new Window();
            try
            {
                T observation;
                try
                {
                    observation = operation(window, new(window));
                }
                finally
                {
                    try
                    {
                        window.Close();
                    }
                    finally
                    {
                        PresentationRuntime.HostFactory = previous;
                    }
                }

                completion.SetResult(observation);
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        return completion.Task;
    }

    /// <summary>Composes the host lifecycle with a mutable borrowed handle.</summary>
    internal sealed class Win32Host : IWin32WindowHost
    {
        /// <summary>The managed host lifecycle.</summary>
        private readonly Host _host = new();

        /// <inheritdoc />
        public bool IsOpen => _host.IsOpen;

        /// <inheritdoc />
        public bool Topmost { get => _host.Topmost; set => _host.Topmost = value; }

        /// <inheritdoc />
        IntPtr IWin32WindowHost.WindowHandle
        {
            get
            {
                Reads++;
                return Handle;
            }
        }

        /// <summary>Gets or sets the handle returned by the host.</summary>
        internal IntPtr Handle { get; set; }

        /// <summary>Gets the number of handle reads.</summary>
        internal int Reads { get; private set; }

        /// <inheritdoc />
        public void Show() => _host.Show();

        /// <inheritdoc />
        public void Dispose() => _host.Dispose();

        /// <inheritdoc />
        public void Pump() => _host.Pump();

        /// <inheritdoc />
        public void Invalidate() => _host.Invalidate();
    }

    /// <summary>Supplies the test host.</summary>
    /// <param name="host">The host to attach.</param>
    private sealed class HostFactory(IWindowHost host) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => host;
    }

    /// <summary>Provides a managed-only host lifecycle.</summary>
    private sealed class Host : IWindowHost
    {
        /// <inheritdoc />
        public bool IsOpen { get; private set; }

        /// <inheritdoc />
        public bool Topmost { get; set; }

        /// <inheritdoc />
        public void Show() => IsOpen = true;

        /// <inheritdoc />
        public void Dispose() => IsOpen = false;

        /// <inheritdoc />
        public void Pump()
        {
        }

        /// <inheritdoc />
        public void Invalidate()
        {
        }
    }
}
