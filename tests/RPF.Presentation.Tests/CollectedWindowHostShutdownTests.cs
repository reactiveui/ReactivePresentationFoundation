// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Verifies dispatcher cleanup retains a real host without independently retaining its Window.</summary>
[NotInParallel]
public sealed partial class CollectedWindowHostShutdownTests
{
    /// <summary>The finite isolated owner-thread deadline.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Collects a genuine shown Window and later retires its surviving host once on the owner dispatcher.</summary>
    /// <param name="throwAfterDispose">Whether the real host reports a failure after retiring its owned resource.</param>
    /// <returns>The asynchronous behavioral assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CollectedWindowHostIsDisposedExactlyOnceAtDispatcherShutdown(bool throwAfterDispose)
    {
        var result = await OnUiThread(() =>
        {
            var expectedFailure = throwAfterDispose ? new InvalidOperationException("collected host disposal failure") : null;
            var factory = new HostFactory(expectedFailure);
            PresentationRuntime.HostFactory = factory;
            var reference = MakeShownWindow();
            Collect();
            var collected = !reference.TryGetTarget(out _);
            var heldBeforeShutdown = factory.Host is { IsOpen: true, Disposals: 0 };
            var first = CaptureFailure(Dispatcher.CurrentDispatcher.InvokeShutdown);
            var repeated = CaptureFailure(Dispatcher.CurrentDispatcher.InvokeShutdown);
            return (Collected: collected, Held: heldBeforeShutdown,
                First: expectedFailure is null ? first is null : ReferenceEquals(first, expectedFailure),
                Repeated: repeated is null, factory.Host!.Disposals,
                Retired: !factory.Host.IsOpen, Finished: Dispatcher.CurrentDispatcher.HasShutdownFinished);
        });
        await Assert.That(result.Collected).IsTrue();
        await Assert.That(result.Held).IsTrue();
        await Assert.That(result.First).IsTrue();
        await Assert.That(result.Repeated).IsTrue();
        await Assert.That(result.Disposals).IsEqualTo(1);
        await Assert.That(result.Retired).IsTrue();
        await Assert.That(result.Finished).IsTrue();
    }

    /// <summary>Returns no strong owner after showing and draining its genuine loaded callbacks.</summary>
    /// <returns>The weak Window target.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<Window> MakeShownWindow()
    {
        var window = new Window();
        window.Show();
        window.Dispatcher.Pump();
        return new(window);
    }

    /// <summary>Uses the established three-step forced collection sequence without timing retries.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [SuppressMessage(
        "Performance",
        "PSH1021",
        Justification = "The actual dispatcher-retention regression requires collection of the shown Window while its real host stays owned until dispatcher shutdown.")]
    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Captures a real public lifecycle failure without changing its identity.</summary>
    /// <param name="operation">The real dispatcher operation.</param>
    /// <returns>The failure, if any.</returns>
    private static Exception? CaptureFailure(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Runs a finite owner-thread scenario without any activated application.</summary>
    /// <typeparam name="T">The value-only observed result.</typeparam>
    /// <param name="operation">The actual lifecycle scenario.</param>
    /// <returns>The completed scenario result.</returns>
    private static async Task<T> OnUiThread<T>(Func<T> operation)
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var currentField = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The established application publication seam is missing.");
        var previousApplication = currentField.GetValue(null);
        currentField.SetValue(null, null);
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            T result = default!;
            System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
            try
            {
                result = operation();
            }
            catch (Exception exception)
            {
                failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }

            try
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
            catch (Exception exception)
            {
                failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }

            if (failure is null)
            {
                completion.SetResult(result);
            }
            else
            {
                completion.SetException(failure.SourceException);
            }
        }) { IsBackground = true };
        thread.Start();
        try
        {
            return await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            currentField.SetValue(null, previousApplication);
        }
    }

    /// <summary>Retains the actual returned host without storing any Window reference.</summary>
    /// <param name="disposeFailure">The optional error after real host retirement.</param>
    private sealed class HostFactory(Exception? disposeFailure) : IPresentationHostFactory
    {
        /// <summary>Gets the actual surviving host for resource-lifetime observations.</summary>
        internal Host? Host { get; private set; }

        /// <inheritdoc/>
        public IWindowHost Create(Window window) => Host = new(disposeFailure);
    }

    /// <summary>Owns a genuine IWindowHost resource without an independent strong Window reference.</summary>
    /// <param name="disposeFailure">The optional error after resource retirement.</param>
    private sealed class Host(Exception? disposeFailure) : IWindowHost
    {
        /// <summary>Gets whether the host is open.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Gets or sets the actual host topmost value.</summary>
        public bool Topmost { get; set; }

        /// <summary>Gets the actual host retirement call count.</summary>
        internal int Disposals { get; private set; }

        /// <inheritdoc/>
        public void Show() => IsOpen = true;

        /// <inheritdoc/>
        public void Pump()
        {
        }

        /// <inheritdoc/>
        public void Invalidate()
        {
        }

        /// <inheritdoc/>
        [SuppressMessage(
            "Reliability",
            "SST1485",
            Justification = "The fixture reports an intentional callback failure after actual host resource retirement to check first-EDI preservation on a collected-target path.")]
        public void Dispose()
        {
            Disposals++;
            IsOpen = false;
            if (disposeFailure is not { } failure)
            {
                return;
            }

            throw failure;
        }
    }
}
