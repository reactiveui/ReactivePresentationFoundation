// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The bounded wait for an isolated shutdown test.</summary>
    private const int ShutdownTimeoutSeconds = 10;

    /// <summary>Checks startup with a blocked initial hint during dispatcher shutdown.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyPendingHintShutdown()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        Func<string, string?> resolver = path =>
        {
            entered.Set();
            _ = release.Wait(TimeSpan.FromSeconds(ShutdownTimeoutSeconds));
            finished.Set();
            return path;
        };
        var model = new OpenFolderDialog { InitialDirectory = "/tmp", AddToRecent = false };
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null, resolver, null], null)!;
        var started = entered.Wait(TimeSpan.FromSeconds(ShutdownTimeoutSeconds));
        var accepted = false;
        var finishedBeforeReturn = false;
        Exception? observed = null;
        var dispatcher = Dispatcher.CurrentDispatcher;
        dispatcher.ShutdownStarted += (_, _) =>
        {
            try
            {
                accepted = (bool)InvokeBackend(backend, "Show")!;
            }
            catch (Exception exception)
            {
                observed = exception;
            }
            finally
            {
                finishedBeforeReturn = finished.IsSet;
            }
        };
        try
        {
            dispatcher.InvokeShutdown();
        }
        finally
        {
            release.Set();
            _ = finished.Wait(TimeSpan.FromSeconds(ShutdownTimeoutSeconds));
        }

        await Assert.That(started).IsTrue();
        await Assert.That(accepted).IsFalse();
        await Assert.That(observed).IsNull();
        await Assert.That(finishedBeforeReturn).IsFalse();
    }
}
