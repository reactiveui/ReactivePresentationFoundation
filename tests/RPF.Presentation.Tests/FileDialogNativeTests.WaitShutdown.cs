// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks that a nested GTK wait cannot begin during dispatcher shutdown.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyWaitDuringShutdownStarting()
    {
        var assembly = Backend.Assembly;
        var lifetimeType = assembly.GetType("Microsoft.Win32.GtkDialogOwnerLifetime", throwOnError: true)!;
        var loopType = assembly.GetType("Microsoft.Win32.GtkDialogLoop", throwOnError: true)!;
        using var lifetime = (IDisposable)Activator.CreateInstance(lifetimeType, BindingFlags.Instance | BindingFlags.NonPublic, null, [null], null)!;
        var wait = loopType.GetMethod("WaitUntil", BindingFlags.Static | BindingFlags.NonPublic)!;
        var checks = 0;
        Func<bool> complete = () =>
        {
            checks++;
            return checks > 1;
        };
        bool? ready = null;
        Exception? observed = null;
        Dispatcher.CurrentDispatcher.ShutdownStarted += (_, _) =>
        {
            try
            {
                ready = (bool)wait.Invoke(null, [complete, lifetime])!;
            }
            catch (Exception exception)
            {
                observed = exception;
            }
        };
        Dispatcher.CurrentDispatcher.InvokeShutdown();
        await Assert.That(observed).IsNull();
        await Assert.That(ready).IsFalse();
        await Assert.That(checks).IsEqualTo(0);
    }
}
