// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks that registration queries remain local to their dispatcher thread.</summary>
[NotInParallel]
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class AccessKeyManagerDispatcherTests
{
    /// <summary>Bounds coordination so a failed worker cannot leave the test waiting indefinitely.</summary>
    private const int WorkerTimeoutSeconds = 30;

    /// <summary>The mnemonic registered independently by both dispatcher threads.</summary>
    private const string DispatcherKey = "J";

    /// <summary>Verifies that foreign registrations are ignored before accessing their UI properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegistrationQueriesIgnoreOtherDispatchers()
    {
        using var ready = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var foreignScope = new object();
        var foreignQueries = 0;
        Exception? workerFailure = null;
        var worker = CreateForeignWorker(
            ready,
            release,
            foreignScope,
            () => Interlocked.Increment(ref foreignQueries),
            exception => workerFailure = exception);

        worker.Start();
        var localScope = new object();
        var local = new Border();
        var localQueries = 0;
        AccessKeyManager.AddAccessKeyPressedHandler(local, (_, args) =>
        {
            _ = Interlocked.Increment(ref localQueries);
            args.Scope = localScope;
            args.Target = local;
        });
        AccessKeyManager.Register(DispatcherKey, local);
        var registeredHere = false;
        var registeredThere = false;
        var workerJoined = false;
        try
        {
            if (!ready.Wait(TimeSpan.FromSeconds(WorkerTimeoutSeconds)))
            {
                throw new TimeoutException("The foreign dispatcher did not publish its registration.");
            }

            registeredHere = AccessKeyManager.IsKeyRegistered(localScope, DispatcherKey);
            registeredThere = AccessKeyManager.IsKeyRegistered(foreignScope, DispatcherKey);
        }
        finally
        {
            AccessKeyManager.Unregister(DispatcherKey, local);
            release.Set();
            workerJoined = worker.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds));
        }

        await Assert.That(workerFailure).IsNull();
        await Assert.That(workerJoined).IsTrue();
        await Assert.That(registeredHere).IsTrue();
        await Assert.That(registeredThere).IsFalse();
        await Assert.That(foreignQueries).IsEqualTo(0);
        await Assert.That(localQueries > 0).IsTrue();
    }

    /// <summary>Creates an independent dispatcher with a live access-key registration.</summary>
    /// <param name="ready">Publishes registration readiness.</param>
    /// <param name="release">Releases the worker after queries finish.</param>
    /// <param name="scope">The foreign routed query scope.</param>
    /// <param name="queried">Records any foreign event dispatch.</param>
    /// <param name="failed">Retains a worker failure for the test assertions.</param>
    /// <returns>The configured worker thread.</returns>
    private static Thread CreateForeignWorker(ManualResetEventSlim ready, ManualResetEventSlim release, object scope, Action queried, Action<Exception> failed)
    {
        var worker = new Thread(() =>
        {
            try
            {
                var foreign = new Border();
                AccessKeyManager.AddAccessKeyPressedHandler(foreign, (_, args) =>
                {
                    queried();
                    args.Scope = scope;
                    args.Target = foreign;
                });
                AccessKeyManager.Register(DispatcherKey, foreign);
                try
                {
                    ready.Set();
                    if (!release.Wait(TimeSpan.FromSeconds(WorkerTimeoutSeconds)))
                    {
                        throw new TimeoutException("The registration query did not release its foreign dispatcher.");
                    }
                }
                finally
                {
                    AccessKeyManager.Unregister(DispatcherKey, foreign);
                }
            }
            catch (Exception exception)
            {
                failed(exception);
                ready.Set();
            }
        });
        if (OperatingSystem.IsWindows())
        {
            worker.SetApartmentState(ApartmentState.STA);
        }

        return worker;
    }
}
