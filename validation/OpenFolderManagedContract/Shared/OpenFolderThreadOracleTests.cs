// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using Microsoft.Win32;

namespace RPF.OpenFolderManagedContract;

/// <summary>Compares native chooser access from separate, sequential caller threads.</summary>
[NotInParallel]
public sealed class OpenFolderThreadOracleTests
{
    /// <summary>The deadline for each interactive chooser and thread exit.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    /// <summary>The interval between caller-thread exit checks.</summary>
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(10);

    /// <summary>Separate instances can show after the previous instance's thread has exited.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SeparateCallerThreadsCanShowSequentialFolders()
    {
        if (!OperatingSystem.IsWindows() ||
            (Environment.GetEnvironmentVariable("RPF_FOLDER_THREAD_ORACLE") != "1" &&
             !Environment.GetCommandLineArgs().Contains("RPF_FOLDER_THREAD_ORACLE=1", StringComparer.Ordinal)))
        {
            Skip.Test("Requires an interactive Windows desktop and the RPF_FOLDER_THREAD_ORACLE=1 test parameter or environment variable.");
            return;
        }

        var first = await ShowAndCancel("RPF thread oracle first").WaitAsync(Timeout);
        await WaitForExit(first.Caller);
        var second = await ShowAndCancel("RPF thread oracle second").WaitAsync(Timeout);
        await WaitForExit(second.Caller);
        await Assert.That(first.Result).IsFalse();
        await Assert.That(second.Result).IsFalse();
        await Assert.That(second.Caller).IsNotSameReferenceAs(first.Caller);
    }

    /// <summary>Shows an ownerless chooser on a fresh STA thread.</summary>
    /// <param name="title">The unique title used by the test driver.</param>
    /// <returns>The dialog result and its caller thread.</returns>
    private static Task<(bool? Result, Thread Caller)> ShowAndCancel(string title)
    {
        var completion = new TaskCompletionSource<(bool?, Thread)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = new Thread(() =>
        {
            try
            {
                var dialog = new OpenFolderDialog { Title = title, AddToRecent = false };
                _ = completion.TrySetResult((dialog.ShowDialog(), Thread.CurrentThread));
            }
            catch (Exception exception)
            {
                _ = completion.TrySetException(exception);
            }
        }) { IsBackground = true };
        if (OperatingSystem.IsWindows())
        {
            caller.SetApartmentState(ApartmentState.STA);
        }

        caller.Start();
        return completion.Task;
    }

    /// <summary>Waits for the prior caller to terminate before creating the next dialog.</summary>
    /// <param name="caller">The prior caller.</param>
    /// <returns>The asynchronous wait.</returns>
    private static async Task WaitForExit(Thread caller)
    {
        var started = Stopwatch.GetTimestamp();
        using var timer = new PeriodicTimer(PollInterval);
        while (caller.IsAlive)
        {
            if (Stopwatch.GetElapsedTime(started) >= Timeout)
            {
                throw new TimeoutException("The previous dialog caller did not exit.");
            }

            _ = await timer.WaitForNextTickAsync();
        }
    }
}
