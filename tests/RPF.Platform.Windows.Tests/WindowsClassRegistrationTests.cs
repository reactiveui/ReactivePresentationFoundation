// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;

namespace RPF.Platform.Windows.Tests;

/// <summary>Exercises concurrent first use of the native class in a fresh process.</summary>
public partial class WindowsClassRegistrationTests
{
    /// <summary>Identifies the isolated registration probe process.</summary>
    private const string ChildVariable = "RPF_WINDOW_CLASS_REGISTRATION_CHILD";

    /// <summary>The number of simultaneous first callers.</summary>
    private const int WorkerCount = 32;

    /// <summary>The maximum duration of the isolated native registration probe in seconds.</summary>
    private const int ChildTimeoutSeconds = 60;

    /// <summary>Registers once under contention and creates valid windows for every caller.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConcurrentFirstUseCreatesHiddenWindows(CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("The Win32 backend runs only on Windows.");
            return;
        }

        if (Environment.GetEnvironmentVariable(ChildVariable) == "1")
        {
            await VerifyConcurrentFirstUse();
            return;
        }

        using var child = new Process
        {
            StartInfo = new(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            },
        };
        child.StartInfo.ArgumentList.Add(typeof(WindowsClassRegistrationTests).Assembly.Location);
        child.StartInfo.ArgumentList.Add("--treenode-filter");
        child.StartInfo.ArgumentList.Add("/*/*/WindowsClassRegistrationTests/ConcurrentFirstUseCreatesHiddenWindows");
        child.StartInfo.ArgumentList.Add("--zero-tests-policy");
        child.StartInfo.ArgumentList.Add("strict");
        child.StartInfo.Environment[ChildVariable] = "1";
        await Assert.That(child.Start()).IsTrue();
        var stdout = child.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = child.StandardError.ReadToEndAsync(cancellationToken);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(ChildTimeoutSeconds));
        try
        {
            await child.WaitForExitAsync(timeout.Token);
        }
        finally
        {
            if (!child.HasExited)
            {
                child.Kill(entireProcessTree: true);
                await child.WaitForExitAsync(CancellationToken.None);
            }
        }

        var output = await stdout + await stderr;
#if NET11_0_OR_GREATER
        var status = await child.WaitForExitStatusAsync(cancellationToken);
        await Assert.That(status.Signal).IsNull().Because(output);
        await Assert.That(status.ExitCode).IsEqualTo(0).Because(output);
#else
        await Assert.That(child.ExitCode).IsEqualTo(0).Because(output);
#endif
    }

    /// <summary>Starts native callers together without mutating the registered window routing table.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyConcurrentFirstUse()
    {
        var windowType = typeof(WindowsNativeWindowBackend).Assembly.GetType("RPF.Platform.Windows.WindowsWindow", throwOnError: true)!;
        var create = windowType.GetMethod("CreateHiddenOwner", BindingFlags.Static | BindingFlags.NonPublic)!.CreateDelegate<Func<nint>>();
        var scale = windowType.GetMethod("SystemScale", BindingFlags.Static | BindingFlags.NonPublic)!.CreateDelegate<Func<double>>();
        using var ready = new CountdownEvent(WorkerCount);
        using var start = new ManualResetEventSlim();
        var results = new Task<(nint Handle, int Destroyed, double Scale)>[WorkerCount];
        for (var index = 0; index < WorkerCount; index++)
        {
            var completion = new TaskCompletionSource<(nint Handle, int Destroyed, double Scale)>(TaskCreationOptions.RunContinuationsAsynchronously);
            results[index] = completion.Task;
            var thread = new Thread(() =>
            {
                _ = ready.Signal();
                start.Wait();
                try
                {
                    var observedScale = scale();
                    var handle = create();
                    completion.SetResult((handle, NativeMethods.DestroyWindow(handle), observedScale));
                }
                catch (Exception exception)
                {
                    completion.SetException(exception);
                }
            });
            thread.Start();
        }

        ready.Wait();
        start.Set();
        foreach (var result in await Task.WhenAll(results))
        {
            await Assert.That(result.Handle).IsNotEqualTo(nint.Zero);
            await Assert.That(result.Destroyed).IsNotEqualTo(0);
            await Assert.That(result.Scale).IsGreaterThan(0D);
        }
    }

    /// <summary>Native lifecycle operations for windows owned by the calling thread.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Destroys the probe window on its creating thread.</summary>
        /// <param name="window">The native handle.</param>
        /// <returns>Nonzero on success.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int DestroyWindow(nint window);
    }
}
