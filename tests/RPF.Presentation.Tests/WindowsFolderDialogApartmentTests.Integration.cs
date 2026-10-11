// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks COM apartment handling before a Windows folder picker is shown.</summary>
public sealed partial class WindowsFolderDialogApartmentTests
{
    /// <summary>Marks the isolated pre-display child process.</summary>
    private const string ApartmentChildVariable = "RPF_FOLDER_MTA_CONFIGURATION_CHILD";

    /// <summary>Bounds the child if a regression displays a modal picker.</summary>
    private const int ApartmentChildTimeoutSeconds = 30;

    /// <summary>Access rights for a private test desktop.</summary>
    private const uint DesktopAccess = 0x01ff;

    /// <summary>Identifies the custom-place enumeration reached before showing UI.</summary>
    private const string ConfigurationSentinel = "RPF MTA custom-place sentinel";

    /// <summary>Tests the real MTA configuration path in an isolated process.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MtaDialogReachesConfiguration()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Windows Shell dialogs require Windows.");
            return;
        }

        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("The test process path is unavailable.");
        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        if (string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            start.ArgumentList.Add(typeof(WindowsFolderDialogApartmentTests).Assembly.Location);
        }

        start.ArgumentList.Add("--treenode-filter");
        start.ArgumentList.Add("/*/*/WindowsFolderDialogApartmentTests/VerifyMtaConfigurationChild");
        start.ArgumentList.Add("--zero-tests-policy");
        start.ArgumentList.Add("strict");
        start.Environment[ApartmentChildVariable] = "1";
        using var child = new Process { StartInfo = start };
        await Assert.That(child.Start()).IsTrue();
        var stdout = child.StandardOutput.ReadToEndAsync();
        var stderr = child.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(ApartmentChildTimeoutSeconds));
        try
        {
#if NET11_0_OR_GREATER
            var status = await child.WaitForExitStatusAsync(timeout.Token);
            await Assert.That(status.Canceled).IsFalse();
            var output = await stdout + await stderr;
            await Assert.That(status.Signal).IsNull().Because(output);
            await Assert.That(status.ExitCode).IsEqualTo(0).Because(output);
#else
            await child.WaitForExitAsync(timeout.Token);
            var output = await stdout + await stderr;
            await Assert.That(child.ExitCode).IsEqualTo(0).Because(output);
#endif
        }
        finally
        {
            if (!child.HasExited)
            {
                child.Kill(entireProcessTree: true);
#if NET11_0_OR_GREATER
                _ = await child.WaitForExitStatusAsync();
#else
                await child.WaitForExitAsync();
#endif
            }
        }
    }

    /// <summary>Checks configuration on an initialized MTA on a private desktop.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VerifyMtaConfigurationChild()
    {
        if (!OperatingSystem.IsWindows() || Environment.GetEnvironmentVariable(ApartmentChildVariable) != "1")
        {
            Skip.Test("This probe runs only in the isolated Windows child process.");
            return;
        }

        var desktop = NativeMethods.CreateDesktop($"RPF-MTA-{Guid.NewGuid():N}", null, 0, 0, DesktopAccess, 0);
        if (desktop == 0)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        var completion = new TaskCompletionSource<(int Initialize, Exception? Failure, int ApartmentResult, int Apartment)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() => RunMtaConfiguration(desktop, completion)) { IsBackground = true };
        var started = false;
        var closeError = 0;
        try
        {
            thread.SetApartmentState(ApartmentState.MTA);
            thread.Start();
            started = true;
            var result = await completion.Task;
            await Assert.That(result.Initialize).IsGreaterThanOrEqualTo(0);
            await Assert.That(result.Failure).IsTypeOf<InvalidOperationException>();
            await Assert.That(result.Failure?.Message).IsEqualTo(ConfigurationSentinel);
            await Assert.That(result.ApartmentResult).IsEqualTo(0);
            await Assert.That(result.Apartment).IsEqualTo(1);
        }
        finally
        {
            if (started)
            {
                thread.Join();
            }

            closeError = NativeMethods.CloseDesktop(desktop) ? 0 : Marshal.GetLastPInvokeError();
        }

        await Assert.That(closeError).IsEqualTo(0);
    }

    /// <summary>Invokes the picker on the private desktop and reports its COM state.</summary>
    /// <param name="desktop">The private desktop.</param>
    /// <param name="completion">Receives the observations.</param>
    private static void RunMtaConfiguration(nint desktop, TaskCompletionSource<(int Initialize, Exception? Failure, int ApartmentResult, int Apartment)> completion)
    {
        if (!NativeMethods.SetThreadDesktop(desktop))
        {
            completion.SetException(new Win32Exception(Marshal.GetLastPInvokeError()));
            return;
        }

        var initialized = NativeMethods.CoInitializeEx(0, 0);
        Exception? failure = null;
        try
        {
            SentinelPlaces places = new();
            var dialog = new OpenFolderDialog { CustomPlaces = places };
            _ = dialog.ShowDialog();
        }
        catch (Exception exception)
        {
            failure = exception;
        }
        finally
        {
            var apartmentResult = NativeMethods.CoGetApartmentType(out var apartment, out _);
            if (initialized >= 0)
            {
                NativeMethods.CoUninitialize();
            }

            completion.SetResult((initialized, failure, apartmentResult, apartment));
        }
    }

    /// <summary>Native operations for the isolated desktop.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Creates a private desktop in the current window station.</summary>
        /// <param name="name">The unique desktop name.</param>
        /// <param name="device">Unused.</param>
        /// <param name="deviceMode">Unused.</param>
        /// <param name="flags">Desktop flags.</param>
        /// <param name="access">Requested access.</param>
        /// <param name="security">Default security attributes.</param>
        /// <returns>The desktop handle.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll", EntryPoint = "CreateDesktopW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
        internal static partial nint CreateDesktop(string name, string? device, nint deviceMode, uint flags, uint access, nint security);

        /// <summary>Assigns the current thread to the private desktop.</summary>
        /// <param name="desktop">The desktop handle.</param>
        /// <returns>Whether the assignment succeeded.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool SetThreadDesktop(nint desktop);

        /// <summary>Closes a desktop after the probe thread exits.</summary>
        /// <param name="desktop">The desktop handle.</param>
        /// <returns>Whether the close succeeded.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool CloseDesktop(nint desktop);
    }

    /// <summary>Stops configuration at a known point before the native modal call.</summary>
    private sealed class SentinelPlaces : Collection<FileDialogCustomPlace>, IEnumerable<FileDialogCustomPlace>
    {
        /// <summary>Initializes a new instance of the <see cref="SentinelPlaces"/> class.</summary>
        internal SentinelPlaces() => Add(new(string.Empty));

        /// <inheritdoc/>
        IEnumerator<FileDialogCustomPlace> IEnumerable<FileDialogCustomPlace>.GetEnumerator() => throw new InvalidOperationException(ConfigurationSentinel);

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<FileDialogCustomPlace>)this).GetEnumerator();
    }
}
