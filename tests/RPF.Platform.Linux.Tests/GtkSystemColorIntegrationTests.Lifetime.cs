// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media;
using System.Windows.Threading;

namespace RPF.Platform.Linux.Tests;

/// <summary>Verifies palette publication survives dispatcher reentrancy during native startup.</summary>
public sealed partial class GtkSystemColorIntegrationTests
{
    /// <summary>The timeout for synchronizing the native startup barrier.</summary>
    private const int StartupBarrierTimeoutSeconds = 10;

    /// <summary>A host source installed while native initialization is pending retains precedence.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantHostSourceWinsDuringPaletteInitialization()
    {
        RequirePaletteDesktop();
        var result = await OnApplicationThread(static () => ProbeReentrantInitialization(shutdown: false));
        await Assert.That(result.HostPreserved).IsTrue();
        await Assert.That(result.NoGtkSource).IsTrue();
    }

    /// <summary>Shutdown while waiting for GTK prevents installation and reclaims the candidate source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownDuringPaletteInitializationDoesNotPublishSource()
    {
        RequirePaletteDesktop();
        var result = await OnApplicationThread(static () => ProbeReentrantInitialization(shutdown: true));
        await Task.WhenAll(result.Cleanup);
        await Assert.That(result.NoGtkSource).IsTrue();
        await Assert.That(result.ShutdownFinished).IsTrue();
    }

    /// <summary>Replacing an installed GTK palette survives destruction of its application's dispatcher.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownPreservesAReplacementHostSource()
    {
        RequirePaletteDesktop();
        var result = await OnApplicationThread(static () =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            var host = new HostColorSource();
            try
            {
                LinuxSystemColors.Initialize();
                var installed = PresentationRuntime.SystemColorSource is not null;
                PresentationRuntime.SystemColorSource = host;
                dispatcher.InvokeShutdown();
                return (Installed: installed, Preserved: ReferenceEquals(PresentationRuntime.SystemColorSource, host));
            }
            finally
            {
                dispatcher.InvokeShutdown();
                PresentationRuntime.SystemColorSource = null;
            }
        });
        await Assert.That(result.Installed).IsTrue();
        await Assert.That(result.Preserved).IsTrue();
    }

    /// <summary>Uses a blocked native worker so application work deterministically runs during initialization.</summary>
    /// <param name="shutdown">Whether the reentrant callback shuts the dispatcher down.</param>
    /// <returns>The final host, GTK source and dispatcher lifetime observations.</returns>
    private static (bool HostPreserved, bool NoGtkSource, bool ShutdownFinished, Task[] Cleanup) ProbeReentrantInitialization(bool shutdown)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var host = new HostColorSource();
        using var blocked = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var blocker = OnGtkWorkerAsync(() =>
        {
            blocked.Set();
            return release.Wait(TimeSpan.FromSeconds(StartupBarrierTimeoutSeconds));
        });
        try
        {
            if (!blocked.Wait(TimeSpan.FromSeconds(StartupBarrierTimeoutSeconds)))
            {
                throw new TimeoutException("The GTK worker did not enter the startup barrier.");
            }

            _ = dispatcher.BeginInvoke(() =>
            {
                if (shutdown)
                {
                    dispatcher.InvokeShutdown();
                }
                else
                {
                    PresentationRuntime.SystemColorSource = host;
                    LinuxSystemColors.Initialize();
                }

                release.Set();
            });
            LinuxSystemColors.Initialize();
            var gtkSource = typeof(LinuxSystemColors).GetField("_source", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null);
            var sourceType = typeof(LinuxSystemColors).GetNestedType("GtkSystemColorSource", BindingFlags.NonPublic)!;
            var cleanupGate = (Lock)sourceType.GetField("CleanupGate", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            var pending = (HashSet<Task>)sourceType.GetField("PendingCleanup", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            Task[] cleanup;
            lock (cleanupGate)
            {
                cleanup = [.. pending];
            }

            return (ReferenceEquals(PresentationRuntime.SystemColorSource, host), gtkSource is null, dispatcher.HasShutdownFinished, cleanup);
        }
        finally
        {
            release.Set();
            GC.KeepAlive(blocker);
            dispatcher.InvokeShutdown();
            PresentationRuntime.SystemColorSource = null;
        }
    }

    /// <summary>Restricts native palette tests to their dedicated Linux desktop process.</summary>
    private static void RequirePaletteDesktop()
    {
        if (OperatingSystem.IsLinux() && Environment.GetEnvironmentVariable(OptInVariable) == "1")
        {
            return;
        }

        Skip.Test("Run in an isolated Linux desktop with RPF_TEST_GTK_COLORS=1.");
    }

    /// <summary>Runs a native reference operation through the production GTK owner.</summary>
    /// <typeparam name="T">The managed result type.</typeparam>
    /// <param name="action">The native reference operation.</param>
    /// <returns>The managed result.</returns>
    private static T OnGtkWorker<T>(Func<T> action) => WorkerMethod("Invoke").MakeGenericMethod(typeof(T)).CreateDelegate<Func<Func<T>, T>>()(action);

    /// <summary>Queues a native reference operation without pumping the application dispatcher.</summary>
    /// <typeparam name="T">The managed result type.</typeparam>
    /// <param name="action">The native reference operation.</param>
    /// <returns>The eventual managed result.</returns>
    private static Task<T> OnGtkWorkerAsync<T>(Func<T> action) => WorkerMethod("InvokeAsync").MakeGenericMethod(typeof(T)).CreateDelegate<Func<Func<T>, Task<T>>>()(action);

    /// <summary>Finds the uncancelled worker overload used for native lifecycle operations.</summary>
    /// <param name="name">The shared worker method name.</param>
    /// <returns>The generic method definition.</returns>
    private static MethodInfo WorkerMethod(string name)
    {
        var worker = typeof(LinuxSystemColors).Assembly.GetType("Microsoft.Win32.GtkSharedDispatcher", throwOnError: true)!;
        MethodInfo? match = null;
        foreach (var method in worker.GetMethods(BindingFlags.Static | BindingFlags.NonPublic))
        {
            if (method.Name != name || !method.IsGenericMethodDefinition || method.GetParameters().Length != 1 ||
                method.GetParameters()[0].ParameterType.GetGenericTypeDefinition() != typeof(Func<>))
            {
                continue;
            }

            if (match is not null)
            {
                throw new InvalidOperationException("Sequence contains more than one matching element");
            }

            match = method;
        }

        return match ?? throw new InvalidOperationException("Sequence contains no matching element");
    }

    /// <summary>Uses a fresh application dispatcher rather than a previously shut-down pool thread.</summary>
    /// <typeparam name="T">The managed result type.</typeparam>
    /// <param name="action">The application dispatcher probe.</param>
    /// <returns>The eventual probe result.</returns>
    private static Task<T> OnApplicationThread<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        return completion.Task;
    }

    /// <summary>Destroys a reference widget on its native owner.</summary>
    /// <param name="widget">The reference widget.</param>
    private static void DestroyOnGtkWorker(nint widget) => _ = OnGtkWorker(() =>
    {
        NativeMethods.Destroy(widget);
        return true;
    });

    /// <summary>Changes the GTK theme on its native owner.</summary>
    /// <param name="theme">The process-local GTK theme.</param>
    private static void SetTheme(string theme) => _ = OnGtkWorker(() =>
    {
        NativeMethods.SetStringProperty(NativeMethods.GetSettings(), "gtk-theme-name", theme, "RPF test");
        return true;
    });

    /// <summary>A host palette override used to verify source precedence.</summary>
    private sealed class HostColorSource : ISystemColorSource
    {
        /// <inheritdoc />
        public bool TryGetColor(string name, out Color color)
        {
            color = Colors.Beige;
            return true;
        }
    }
}
