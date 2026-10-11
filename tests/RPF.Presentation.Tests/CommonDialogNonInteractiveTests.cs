// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks common dialogs in a genuinely noninteractive Windows process.</summary>
public sealed partial class CommonDialogNonInteractiveTests
{
    /// <summary>Marks the isolated child process.</summary>
    private const string ChildVariable = "RPF_COMMON_DIALOG_NONINTERACTIVE_CHILD";

    /// <summary>The expected guard message.</summary>
    private const string ExpectedMessage = "Cannot show a file dialog unless the application is running in UserInteractive mode.";

    /// <summary>The permission hook failure message.</summary>
    private const string PermissionFailure = "permission failure";

    /// <summary>The expected single permission call.</summary>
    private const string OnePermission = "permission:1";

    /// <summary>The expected double permission call.</summary>
    private const string TwoPermissions = "permission:1,permission:2";

    /// <summary>Window station access rights.</summary>
    private const uint WindowStationAllAccess = 0x000F037F;

    /// <summary>The maximum child execution time.</summary>
    private const int ChildTimeoutSeconds = 30;

    /// <summary>The second permission call.</summary>
    private const int SecondPermission = 2;

    /// <summary>Runs the noninteractive probe in a separate, time-limited test process.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShowDialogRejectsNonInteractiveProcess()
    {
        if (!OperatingSystem.IsWindows() || Environment.GetEnvironmentVariable("RPF_TEST_NONINTERACTIVE_WINDOW_STATION") != "1")
        {
            Skip.Test("Requires Windows and RPF_TEST_NONINTERACTIVE_WINDOW_STATION=1 on a host that permits creating a window station.");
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
            start.ArgumentList.Add(typeof(CommonDialogNonInteractiveTests).Assembly.Location);
        }

        start.ArgumentList.Add("--treenode-filter");
        start.ArgumentList.Add("/*/*/CommonDialogNonInteractiveTests/VerifyChild");
        start.ArgumentList.Add("--zero-tests-policy");
        start.ArgumentList.Add("strict");
        start.Environment[ChildVariable] = "1";
        using var child = new Process { StartInfo = start };
        await Assert.That(child.Start()).IsTrue();
        var stdout = child.StandardOutput.ReadToEndAsync();
        var stderr = child.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(ChildTimeoutSeconds));
        try
        {
#if NET11_0_OR_GREATER
            var status = await child.WaitForExitStatusAsync(timeout.Token);
            var output = await stdout + await stderr;
            await Assert.That(status.Canceled).IsFalse().Because(output);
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

    /// <summary>Runs only inside the child process after switching its window station.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VerifyChild()
    {
        if (!OperatingSystem.IsWindows() || Environment.GetEnvironmentVariable(ChildVariable) != "1")
        {
            Skip.Test("This probe runs only in the isolated child process.");
            return;
        }

        var owner = CreateForeignOwner();
        await Assert.That(owner.CheckAccess()).IsFalse();
        var result = ProbeOnStation(owner);
        await Assert.That(result.RestoreError).IsEqualTo(0);
        await Assert.That(result.CloseError).IsEqualTo(0);
        await Assert.That(result.Interactive).IsFalse();
        await VerifyResult(result.Default, ExpectedMessage, OnePermission);
        await VerifyResult(result.NullOwner, ExpectedMessage, TwoPermissions);
        await VerifyResult(result.Owner, ExpectedMessage, OnePermission);
        await VerifyResult(result.FailDefault, PermissionFailure, OnePermission);
        await VerifyResult(result.FailNullFirst, PermissionFailure, OnePermission);
        await VerifyResult(result.FailNullSecond, PermissionFailure, TwoPermissions);
        await VerifyResult(result.FailOwner, PermissionFailure, OnePermission);
    }

    /// <summary>Creates an owner associated with a different thread.</summary>
    /// <returns>The foreign-thread owner.</returns>
    private static Window CreateForeignOwner()
    {
        Window? owner = null;
        Exception? failure = null;
        Thread thread = new(() =>
        {
            try
            {
                owner = new();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        thread.Join();
        return owner ?? throw new InvalidOperationException("Could not create the owner.", failure);
    }

    /// <summary>Runs synchronously while the process owns a separate window station.</summary>
    /// <param name="owner">The foreign-thread owner.</param>
    /// <returns>The recorded guard and cleanup observations.</returns>
    private static StationResult ProbeOnStation(Window owner)
    {
        var original = GetProcessWindowStation();
        if (original == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        var station = CreateWindowStation($"RPF-test-{Guid.NewGuid():N}", 0, WindowStationAllAccess, IntPtr.Zero);
        if (station == IntPtr.Zero)
        {
            var error = Marshal.GetLastPInvokeError();
            throw new Win32Exception(error, $"CreateWindowStationW failed with Win32 error {error}; the host may deny window station creation.");
        }

        StationResult result = new();
        var switched = false;
        try
        {
            if (!SetProcessWindowStation(station))
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError());
            }

            switched = true;
            result.Interactive = Environment.UserInteractive;
            result.Default = Probe(static dialog => dialog.ShowDialog());
            result.NullOwner = Probe(static dialog => dialog.ShowDialog(null!));
            result.Owner = Probe(dialog => dialog.ShowDialog(owner));
            result.FailDefault = Probe(static dialog => dialog.ShowDialog(), 1);
            result.FailNullFirst = Probe(static dialog => dialog.ShowDialog(null!), 1);
            result.FailNullSecond = Probe(static dialog => dialog.ShowDialog(null!), SecondPermission);
            result.FailOwner = Probe(dialog => dialog.ShowDialog(owner), 1);
        }
        finally
        {
            if (switched && !SetProcessWindowStation(original))
            {
                result.RestoreError = Marshal.GetLastPInvokeError();
            }

            if (!CloseWindowStation(station))
            {
                result.CloseError = Marshal.GetLastPInvokeError();
            }
        }

        return result;
    }

    /// <summary>Captures the exception and call trace from one overload.</summary>
    /// <param name="show">The dialog invocation.</param>
    /// <param name="failPermission">The permission call to fail, or zero.</param>
    /// <returns>The captured result.</returns>
    private static ProbeResult Probe(Func<ProbeDialog, bool?> show, int failPermission = 0)
    {
        var dialog = new ProbeDialog(failPermission);
        Exception? failure = null;
        try
        {
            _ = show(dialog);
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        return new(failure, string.Join(',', dialog.Trace));
    }

    /// <summary>Verifies a failure and its preceding calls.</summary>
    /// <param name="result">The captured result.</param>
    /// <param name="message">The exact exception message.</param>
    /// <param name="trace">The expected permission calls.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyResult(ProbeResult? result, string message, string trace)
    {
        await Assert.That(result).IsNotNull();
        await Assert.That(result!.Exception?.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(result.Exception?.Message).IsEqualTo(message);
        await Assert.That(result.Trace).IsEqualTo(trace);
    }

    /// <summary>Gets the process station.</summary>
    /// <returns>The station handle.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial IntPtr GetProcessWindowStation();

    /// <summary>Creates a separate station.</summary>
    /// <param name="name">The unique station name.</param>
    /// <param name="flags">Creation flags.</param>
    /// <param name="desiredAccess">Requested access.</param>
    /// <param name="attributes">Security attributes.</param>
    /// <returns>The station handle.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll", EntryPoint = "CreateWindowStationW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    private static partial IntPtr CreateWindowStation(string name, uint flags, uint desiredAccess, IntPtr attributes);

    /// <summary>Changes the calling process station.</summary>
    /// <param name="station">The target station.</param>
    /// <returns>Whether the call succeeded.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetProcessWindowStation(IntPtr station);

    /// <summary>Closes the created station.</summary>
    /// <param name="station">The owned station.</param>
    /// <returns>Whether the call succeeded.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseWindowStation(IntPtr station);

    /// <summary>A dialog that records permission and run calls.</summary>
    /// <param name="failPermission">The permission call to fail, or zero.</param>
    private sealed class ProbeDialog(int failPermission) : CommonDialog
    {
        /// <summary>The number of permission calls.</summary>
        private int _permissionCalls;

        /// <summary>Gets the call trace.</summary>
        public List<string> Trace { get; } = [];

        /// <inheritdoc />
        public override void Reset()
        {
        }

        /// <inheritdoc />
        protected override void CheckPermissionsToShowDialog()
        {
            _permissionCalls++;
            Trace.Add($"permission:{_permissionCalls}");
            if (_permissionCalls != failPermission)
            {
                return;
            }

            throw new InvalidOperationException(PermissionFailure);
        }

        /// <inheritdoc />
        protected override bool RunDialog(IntPtr hwndOwner)
        {
            Trace.Add("run");
            return true;
        }
    }

    /// <summary>Captures the station and dialog observations.</summary>
    private sealed class StationResult
    {
        /// <summary>Gets or sets whether the station is interactive.</summary>
        public bool Interactive { get; set; }

        /// <summary>Gets or sets the restoration error.</summary>
        public int RestoreError { get; set; }

        /// <summary>Gets or sets the close error.</summary>
        public int CloseError { get; set; }

        /// <summary>Gets or sets the default invocation.</summary>
        public ProbeResult? Default { get; set; }

        /// <summary>Gets or sets the null-owner invocation.</summary>
        public ProbeResult? NullOwner { get; set; }

        /// <summary>Gets or sets the owner invocation.</summary>
        public ProbeResult? Owner { get; set; }

        /// <summary>Gets or sets the default permission failure.</summary>
        public ProbeResult? FailDefault { get; set; }

        /// <summary>Gets or sets the first null-owner permission failure.</summary>
        public ProbeResult? FailNullFirst { get; set; }

        /// <summary>Gets or sets the second null-owner permission failure.</summary>
        public ProbeResult? FailNullSecond { get; set; }

        /// <summary>Gets or sets the owner permission failure.</summary>
        public ProbeResult? FailOwner { get; set; }
    }

    /// <summary>Captures the exception and call trace for one invocation.</summary>
    /// <param name="Exception">The captured exception.</param>
    /// <param name="Trace">The call trace.</param>
    private sealed record ProbeResult(Exception? Exception, string Trace);
}
