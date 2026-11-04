// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks default dialog owners against real Windows HWNDs.</summary>
/// <remarks>Set RPF_WINDOWS_COMMON_DIALOG_OWNER_TESTS=1 on an interactive Windows desktop.</remarks>
[NotInParallel]
public sealed partial class CommonDialogDefaultOwnerWindowsTests
{
    /// <summary>The reason native owner tests require an interactive desktop.</summary>
    private const string InteractiveDesktopRequired = "Requires an interactive Windows desktop and RPF_WINDOWS_COMMON_DIALOG_OWNER_TESTS=1.";

    /// <summary>The built-in Win32 test window class.</summary>
    private const string StaticWindowClass = "STATIC";

    /// <summary>The backing field reset around isolated application probes.</summary>
    private const string CurrentFieldName = "_current";

    /// <summary>Uses the calling thread's active native window for both default-owner overloads.</summary>
    /// <param name="passNull">Whether to call the overload with a null owner.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ActiveNativeWindowIsBorrowedAsDefaultOwner(bool passNull)
    {
        if (!Enabled())
        {
            Skip.Test(InteractiveDesktopRequired);
            return;
        }

        var (window, active, received, aliveDuring, aliveAfter) = await RunOnThread(() =>
        {
            const uint overlappedWindow = 0x00CF0000;
            const int size = 100;
            const int showWithoutActivation = 4;
            var window = NativeMethods.CreateWindowEx(0, StaticWindowClass, "RPF common dialog owner test", overlappedWindow, 0, 0, size, size, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
            if (window == IntPtr.Zero)
            {
                throw new InvalidOperationException("Unable to create the native owner window.");
            }

            try
            {
                _ = NativeMethods.ShowWindow(window, showWithoutActivation);
                _ = NativeMethods.SetActiveWindow(window);
                var active = NativeMethods.GetActiveWindow();
                var received = IntPtr.Zero;
                var aliveDuring = false;
                var dialog = new ProbeDialog(handle =>
                {
                    received = handle;
                    aliveDuring = NativeMethods.IsWindow(handle);
                    return true;
                });
                _ = passNull ? dialog.ShowDialog(null!) : dialog.ShowDialog();
                return (window, active, received, aliveDuring, NativeMethods.IsWindow(window));
            }
            finally
            {
                _ = NativeMethods.DestroyWindow(window);
            }
        });

        await Assert.That(active).IsEqualTo(window);
        await Assert.That(received).IsEqualTo(window);
        await Assert.That(aliveDuring).IsTrue();
        await Assert.That(aliveAfter).IsTrue();
    }

    /// <summary>The active secondary HWND is passed without changing managed enabled state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ActiveSecondaryNativeWindowMapsToManagedOwner()
    {
        if (!Enabled())
        {
            Skip.Test(InteractiveDesktopRequired);
            return;
        }

        var (secondaryHandle, active, received, mainEnabledDuring, secondaryEnabledDuring, secondaryEnabledAfter) = await RunOnThread(ProbeActiveSecondaryOwner);
        await Assert.That(active).IsEqualTo(secondaryHandle);
        await Assert.That(received).IsEqualTo(secondaryHandle);
        await Assert.That(mainEnabledDuring).IsTrue();
        await Assert.That(secondaryEnabledDuring).IsTrue();
        await Assert.That(secondaryEnabledAfter).IsTrue();
    }

    /// <summary>A temporary HWND remains alive through presentation and is destroyed afterward.</summary>
    /// <param name="throwFromDialog">Whether presentation throws.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NoActiveWindowCreatesAndDisposesTemporaryOwner(bool throwFromDialog)
    {
        if (!Enabled())
        {
            Skip.Test(InteractiveDesktopRequired);
            return;
        }

        var (active, received, aliveDuring, visibleDuring, aliveAfter, message) = await RunOnThread(() =>
        {
            var active = NativeMethods.GetActiveWindow();
            var received = IntPtr.Zero;
            var aliveDuring = false;
            var visibleDuring = true;
            var dialog = new ProbeDialog(handle =>
            {
                received = handle;
                aliveDuring = NativeMethods.IsWindow(handle);
                visibleDuring = NativeMethods.IsWindowVisible(handle);
                return throwFromDialog ? throw new InvalidOperationException("run failure") : true;
            });
            string? message = null;
            try
            {
                _ = dialog.ShowDialog();
            }
            catch (InvalidOperationException exception)
            {
                message = exception.Message;
            }

            return (active, received, aliveDuring, visibleDuring, NativeMethods.IsWindow(received), message);
        });

        await Assert.That(active).IsEqualTo(IntPtr.Zero);
        await Assert.That(received).IsNotEqualTo(IntPtr.Zero);
        await Assert.That(aliveDuring).IsTrue();
        await Assert.That(visibleDuring).IsFalse();
        await Assert.That(aliveAfter).IsFalse();
        await Assert.That(message).IsEqualTo(throwFromDialog ? "run failure" : null);
    }

    /// <summary>An application run supplies one hidden owner until its exit callbacks finish.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RunningApplicationReusesParkingOwnerUntilExit()
    {
        if (!Enabled())
        {
            Skip.Test(InteractiveDesktopRequired);
            return;
        }

        var observed = await RunOnThread(ProbeParkingOwner);
        await Assert.That(observed.Active).IsEqualTo(IntPtr.Zero);
        await Assert.That(observed.Before).IsNotEqualTo(IntPtr.Zero);
        await Assert.That(observed.BeforeAliveAfter).IsFalse();
        await Assert.That(observed.First).IsNotEqualTo(IntPtr.Zero);
        await Assert.That(observed.Second).IsEqualTo(observed.First);
        await Assert.That(observed.Foreign).IsEqualTo(observed.First);
        await Assert.That(observed.AtExit).IsEqualTo(observed.First);
        await Assert.That(observed.Visible).IsFalse();
        await Assert.That(observed.AliveAtExit).IsTrue();
        await Assert.That(observed.AliveAfter).IsFalse();
    }

    /// <summary>The hidden owner is destroyed even when an application exit handler fails.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParkingOwnerIsDestroyedWhenExitHandlerThrows()
    {
        if (!Enabled())
        {
            Skip.Test(InteractiveDesktopRequired);
            return;
        }

        var (handle, aliveAfter, message) = await RunOnThread(ProbeParkingOwnerExitFailure);
        await Assert.That(handle).IsNotEqualTo(IntPtr.Zero);
        await Assert.That(aliveAfter).IsFalse();
        await Assert.That(message).IsEqualTo("exit failure");
    }

    /// <summary>Exits an application through a failing handler and observes its parking window.</summary>
    /// <returns>The parking handle, its final state and the propagated error.</returns>
    private static (IntPtr Handle, bool AliveAfter, string? Message) ProbeParkingOwnerExitFailure()
    {
        var current = typeof(Application).GetField(CurrentFieldName, BindingFlags.Static | BindingFlags.NonPublic)!;
        var previousApplication = current.GetValue(null);
        current.SetValue(null, null);
        try
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var handle = IntPtr.Zero;
            app.Exit += static (_, _) => throw new InvalidOperationException("exit failure");
            _ = app.Dispatcher.BeginInvoke(() =>
            {
                handle = CaptureDefaultOwner();
                app.Shutdown();
            });
            string? message = null;
            try
            {
                _ = app.Run();
            }
            catch (InvalidOperationException exception)
            {
                message = exception.Message;
            }

            return (handle, NativeMethods.IsWindow(handle), message);
        }
        finally
        {
            current.SetValue(null, previousApplication);
        }
    }

    /// <summary>Captures owner handles before, during and after the application run.</summary>
    /// <returns>The native observations.</returns>
    private static (IntPtr Active, IntPtr Before, bool BeforeAliveAfter, IntPtr First, IntPtr Second,
        IntPtr Foreign, IntPtr AtExit, bool Visible, bool AliveAtExit, bool AliveAfter) ProbeParkingOwner()
    {
        var current = typeof(Application).GetField(CurrentFieldName, BindingFlags.Static | BindingFlags.NonPublic)!;
        var previousApplication = current.GetValue(null);
        current.SetValue(null, null);
        try
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var active = NativeMethods.GetActiveWindow();
            var before = CaptureDefaultOwner();
            var beforeAliveAfter = NativeMethods.IsWindow(before);
            IntPtr first = 0;
            IntPtr second = 0;
            IntPtr foreign = 0;
            IntPtr atExit = 0;
            var visible = true;
            var aliveAtExit = false;
            app.Exit += (_, _) =>
            {
                atExit = CaptureDefaultOwner();
                aliveAtExit = NativeMethods.IsWindow(atExit);
            };
            _ = app.Dispatcher.BeginInvoke(() =>
            {
                first = CaptureDefaultOwner();
                second = CaptureDefaultOwner();
                visible = NativeMethods.IsWindowVisible(first);
                var thread = new Thread(() => foreign = CaptureDefaultOwner());
                thread.Start();
                thread.Join();
                app.Shutdown();
            });
            _ = app.Run();
            return (active, before, beforeAliveAfter, first, second, foreign, atExit, visible, aliveAtExit, NativeMethods.IsWindow(first));
        }
        finally
        {
            current.SetValue(null, previousApplication);
        }
    }

    /// <summary>Records the native handle provided to an ownerless dialog.</summary>
    /// <returns>The borrowed handle.</returns>
    private static IntPtr CaptureDefaultOwner()
    {
        var owner = IntPtr.Zero;
        var dialog = new ProbeDialog(handle =>
        {
            owner = handle;
            return true;
        });
        _ = dialog.ShowDialog();
        return owner;
    }

    /// <summary>Observes owner mapping while two managed windows have real native handles.</summary>
    /// <returns>The captured handles and enabled states.</returns>
    private static (IntPtr SecondaryHandle, IntPtr Active, IntPtr Received, bool MainEnabledDuring, bool SecondaryEnabledDuring, bool SecondaryEnabledAfter) ProbeActiveSecondaryOwner()
    {
        const uint overlappedWindow = 0x00CF0000;
        const int size = 100;
        var mainHandle = NativeMethods.CreateWindowEx(0, StaticWindowClass, "RPF main owner test", overlappedWindow, 0, 0, size, size, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        var secondaryHandle = NativeMethods.CreateWindowEx(0, StaticWindowClass, "RPF secondary owner test", overlappedWindow, 0, 0, size, size, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        var previousFactory = PresentationRuntime.HostFactory;
        var current = typeof(Application).GetField(CurrentFieldName, BindingFlags.Static | BindingFlags.NonPublic)!;
        var previousApplication = current.GetValue(null);
        try
        {
            if (mainHandle == IntPtr.Zero || secondaryHandle == IntPtr.Zero)
            {
                throw new InvalidOperationException("Unable to create the native owner windows.");
            }

            current.SetValue(null, null);
            return ObserveActiveSecondaryOwner(mainHandle, secondaryHandle);
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            current.SetValue(null, previousApplication);
            if (secondaryHandle != IntPtr.Zero)
            {
                _ = NativeMethods.DestroyWindow(secondaryHandle);
            }

            if (mainHandle != IntPtr.Zero)
            {
                _ = NativeMethods.DestroyWindow(mainHandle);
            }
        }
    }

    /// <summary>Presents a probe while the secondary native window is active.</summary>
    /// <param name="mainHandle">The main window handle.</param>
    /// <param name="secondaryHandle">The secondary window handle.</param>
    /// <returns>The captured handles and enabled states.</returns>
    private static (IntPtr SecondaryHandle, IntPtr Active, IntPtr Received, bool MainEnabledDuring, bool SecondaryEnabledDuring, bool SecondaryEnabledAfter) ObserveActiveSecondaryOwner(
        IntPtr mainHandle,
        IntPtr secondaryHandle)
    {
        const int showWithoutActivation = 4;
        var main = new Window();
        var secondary = new Window();
        PresentationRuntime.HostFactory = new NativeHandleHostFactory(main, mainHandle, secondaryHandle);
        var app = new Application { MainWindow = main, ShutdownMode = ShutdownMode.OnExplicitShutdown };
        using var session = PresentationRuntime.StartExternalApplication(app);
        _ = session.Pump();
        main.Show();
        secondary.Show();
        _ = NativeMethods.ShowWindow(mainHandle, showWithoutActivation);
        _ = NativeMethods.ShowWindow(secondaryHandle, showWithoutActivation);
        _ = NativeMethods.SetActiveWindow(secondaryHandle);
        var active = NativeMethods.GetActiveWindow();
        var received = IntPtr.Zero;
        var mainEnabledDuring = false;
        var secondaryEnabledDuring = true;
        var dialog = new ProbeDialog(handle =>
        {
            received = handle;
            mainEnabledDuring = main.IsEnabled;
            secondaryEnabledDuring = secondary.IsEnabled;
            return true;
        });
        _ = dialog.ShowDialog();
        return (secondaryHandle, active, received, mainEnabledDuring, secondaryEnabledDuring, secondary.IsEnabled);
    }

    /// <summary>Checks whether the interactive Windows tests were explicitly enabled.</summary>
    /// <returns>Whether native tests are enabled.</returns>
    private static bool Enabled() => OperatingSystem.IsWindows() &&
        (Environment.GetEnvironmentVariable("RPF_WINDOWS_COMMON_DIALOG_OWNER_TESTS") == "1" ||
         Environment.GetCommandLineArgs().Contains("RPF_WINDOWS_COMMON_DIALOG_OWNER_TESTS=1", StringComparer.Ordinal));

    /// <summary>Runs a probe on a dedicated thread with its own Win32 active-window state.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="operation">The synchronous probe.</param>
    /// <returns>The probe result.</returns>
    private static Task<T> RunOnThread<T>(Func<T> operation)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(operation());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        return completion.Task;
    }

    /// <summary>Windows native owner operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Creates a native test window.</summary>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll", EntryPoint = "CreateWindowExW", StringMarshalling = StringMarshalling.Utf16)]
        internal static partial IntPtr CreateWindowEx(
            uint exStyle, string className, string windowName, uint style, int x, int y, int width, int height,
            IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);

        /// <summary>Calls the corresponding Win32 window operation.</summary>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool ShowWindow(IntPtr window, int command);

        /// <summary>Activates a window on this thread.</summary>
        /// <param name="window">The window to activate.</param>
        /// <returns>The previously active window.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll")]
        internal static partial IntPtr SetActiveWindow(IntPtr window);

        /// <summary>Gets the active window for the calling thread.</summary>
        /// <returns>The active window handle, or zero.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll")]
        internal static partial IntPtr GetActiveWindow();

        /// <summary>Calls the corresponding Win32 window operation.</summary>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool IsWindow(IntPtr window);

        /// <summary>Calls the corresponding Win32 window operation.</summary>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool IsWindowVisible(IntPtr window);

        /// <summary>Calls the corresponding Win32 window operation.</summary>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool DestroyWindow(IntPtr window);
    }

    /// <summary>A dialog that observes the native owner passed to presentation.</summary>
    /// <param name="operation">The presentation probe.</param>
    private sealed class ProbeDialog(Func<IntPtr, bool> operation) : CommonDialog
    {
        /// <inheritdoc />
        public override void Reset()
        {
        }

        /// <inheritdoc />
        protected override bool RunDialog(IntPtr hwndOwner) => operation(hwndOwner);
    }

    /// <summary>Associates each managed window with its borrowed native test handle.</summary>
    /// <param name="main">The main application window.</param>
    /// <param name="mainHandle">The main window handle.</param>
    /// <param name="secondaryHandle">The secondary window handle.</param>
    private sealed class NativeHandleHostFactory(Window main, IntPtr mainHandle, IntPtr secondaryHandle) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => new NativeHandleHost(ReferenceEquals(window, main) ? mainHandle : secondaryHandle);
    }

    /// <summary>Tracks the managed lifecycle without owning the supplied HWND.</summary>
    /// <param name="handle">The borrowed native window handle.</param>
    private sealed class NativeHandleHost(IntPtr handle) : IWin32WindowHost
    {
        /// <inheritdoc />
        public bool IsOpen { get; private set; }

        /// <inheritdoc />
        public bool Topmost { get; set; }

        /// <inheritdoc />
        IntPtr IWin32WindowHost.WindowHandle => handle;

        /// <inheritdoc />
        public void Show() => IsOpen = true;

        /// <inheritdoc />
        public void Pump()
        {
        }

        /// <inheritdoc />
        public void Invalidate()
        {
        }

        /// <inheritdoc />
        public void Dispose() => IsOpen = false;
    }
}
