// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Threading;
using Microsoft.Win32;
using RPF.Platform.Windows;

namespace RPF.Platform.Tests;

/// <summary>Observes actual Windows Shell dialog ownership through the production native host.</summary>
[NotInParallel]
public sealed partial class WindowsFolderOwnerTests
{
    /// <summary>The picker title used by the desktop validation driver.</summary>
    private const string DialogTitle = "RPF native folder - HWND owner";

    /// <summary>The test owner window width.</summary>
    private const int OwnerWidth = 160;

    /// <summary>The test owner window height.</summary>
    private const int OwnerHeight = 100;

    /// <summary>The interval between picker window observations.</summary>
    private const int PollIntervalMilliseconds = 25;

    /// <summary>The GetWindow command that retrieves the owner window.</summary>
    private const uint GetWindowOwner = 4;

    /// <summary>Opening the picker with a managed owner assigns the actual HWND as its native owner.</summary>
    /// <remarks>Set RPF_WINDOWS_FOLDER_DIALOG_NATIVE_TESTS=1 and cancel the titled picker with CodexComputerRun.</remarks>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeShellPickerUsesOwnerHwnd()
    {
        if (!OperatingSystem.IsWindows() || Environment.GetEnvironmentVariable("RPF_WINDOWS_FOLDER_DIALOG_NATIVE_TESTS") != "1")
        {
            Skip.Test("Requires an interactive Windows desktop and RPF_WINDOWS_FOLDER_DIALOG_NATIVE_TESTS=1.");
            return;
        }

        var observation = await OnOwnerThread();
        await Assert.That(observation.Result).IsFalse();
        await Assert.That(observation.OwnerExists).IsTrue();
        await Assert.That(observation.OwnerMatches).IsTrue();
        await Assert.That(observation.PickerExists).IsTrue();
        await Assert.That(observation.EnabledAfter).IsTrue();
        await Assert.That(observation.HandleReleased).IsTrue();
    }

    /// <summary>Runs native windows and Shell COM on the same dedicated STA thread.</summary>
    /// <returns>The completed ownership observation.</returns>
    private static Task<OwnerObservation> OnOwnerThread()
    {
        var completion = new TaskCompletionSource<OwnerObservation>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(ObserveOwner());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return completion.Task;
    }

    /// <summary>Observes native parenting while the real modal picker remains visible.</summary>
    /// <returns>The native and managed owner lifecycle observations.</returns>
    private static OwnerObservation ObserveOwner()
    {
        using var backend = new WindowsNativeWindowBackend();
        var previous = PresentationRuntime.HostFactory;
        PresentationRuntime.HostFactory = new HostFactory(backend);
        var owner = new Window { Title = "RPF native folder owner", Width = OwnerWidth, Height = OwnerHeight };
        var root = Directory.CreateTempSubdirectory("rpf-windows-owner-");
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(PollIntervalMilliseconds) };
        try
        {
            owner.Show();
            var host = (IWin32WindowHost)owner.NativeHost!;
            var expected = host.WindowHandle;
            var observed = IntPtr.Zero;
            var picker = IntPtr.Zero;
            timer.Tick += (_, _) =>
            {
                var current = NativeMethods.FindWindow(null, DialogTitle);
                if (current == IntPtr.Zero)
                {
                    return;
                }

                picker = current;
                observed = NativeMethods.GetWindow(current, GetWindowOwner);
            };
            var dialog = new OpenFolderDialog { Title = DialogTitle, InitialDirectory = root.FullName, AddToRecent = false };
            timer.Start();
            var result = dialog.ShowDialog(owner);
            var enabled = owner.IsEnabled;
            owner.Close();
            return new(result, expected != IntPtr.Zero, observed == expected, picker != IntPtr.Zero, enabled, host.WindowHandle == IntPtr.Zero);
        }
        finally
        {
            timer.Stop();
            try
            {
                owner.Close();
            }
            finally
            {
                PresentationRuntime.HostFactory = previous;
                root.Delete(recursive: true);
            }
        }
    }

    /// <summary>Captures actual native parenting and the owner lifecycle.</summary>
    /// <param name="Result">The modal picker result.</param>
    /// <param name="OwnerExists">Whether the shown managed owner has an HWND.</param>
    /// <param name="OwnerMatches">Whether the picker's native owner is the managed owner's HWND.</param>
    /// <param name="PickerExists">Whether the Shell dialog HWND was observed.</param>
    /// <param name="EnabledAfter">Whether managed input was restored.</param>
    /// <param name="HandleReleased">Whether the disposed host released its borrowed HWND.</param>
    private readonly record struct OwnerObservation(bool? Result, bool OwnerExists, bool OwnerMatches, bool PickerExists, bool EnabledAfter, bool HandleReleased);

    /// <summary>Native window operations used to inspect the picker.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Finds a top-level window by its class and title.</summary>
        /// <param name="className">The window class, or null to match any class.</param>
        /// <param name="windowName">The window title.</param>
        /// <returns>The matching window handle, or zero when no window matches.</returns>
        [LibraryImport("user32.dll", EntryPoint = "FindWindowW", StringMarshalling = StringMarshalling.Utf16)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial IntPtr FindWindow(string? className, string windowName);

        /// <summary>Retrieves a window related to the specified window.</summary>
        /// <param name="window">The window handle.</param>
        /// <param name="command">The relationship to retrieve.</param>
        /// <returns>The related window handle, or zero when none exists.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial IntPtr GetWindow(IntPtr window, uint command);
    }

    /// <summary>Supplies the production native host with a scoped Windows backend.</summary>
    /// <param name="backend">The native window backend.</param>
    private sealed class HostFactory(WindowsNativeWindowBackend backend) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => new PlatformWpfWindow(window, backend);
    }
}
