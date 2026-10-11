// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace RPF.Presentation.Tests;

/// <summary>Exercises window retirement when the automation bridge fails during dispatcher shutdown.</summary>
[NotInParallel]
public sealed class WindowRetirementAutomationTests
{
    /// <summary>The deadline for the isolated dispatcher thread.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>The number of windows in the retirement scenario.</summary>
    private const int WindowCount = 2;

    /// <summary>Both automation failure points preserve the first error and allow other resources to retire.</summary>
    /// <param name="failListening">Whether the listening check, rather than event delivery, fails.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AutomationFailureDoesNotInterruptDispatcherRetirement(bool failListening)
    {
        var expected = new InvalidOperationException("automation retirement failure");
        var result = await OnUiThread(() =>
        {
            var sinkField = typeof(AutomationInteropProvider).GetField("_sink", BindingFlags.Static | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException("The automation bridge seam is missing.");
            var previousSink = sinkField.GetValue(null);
            var sink = (SinkProxy)DispatchProxy.Create(sinkField.FieldType, typeof(SinkProxy));
            sinkField.SetValue(null, sink);
            try
            {
                var factory = new HostFactory();
                PresentationRuntime.HostFactory = factory;
                var first = new Window();
                var second = new Window();
                var managedClosed = 0;
                first.Closed += (_, _) => managedClosed++;
                second.Closed += (_, _) => managedClosed++;
                first.Show();
                second.Show();
                var roots = sink.Opened.ToArray();
                var registeredBefore = roots.Length == WindowCount && IsRegistered(roots[0]) && IsRegistered(roots[1]);
                var dispatcher = first.Dispatcher;
                var pending = dispatcher.BeginInvoke(static () => { });
                var aborted = 0;
                pending.Aborted += (_, _) => aborted++;
                sink.Failure = expected;
                sink.FailListening = failListening;
                var failure = CaptureFailure(dispatcher.InvokeShutdown);
                var repeated = CaptureFailure(dispatcher.InvokeShutdown);
                return (failure, repeated, registeredBefore, Removed: roots.Length == WindowCount && !IsRegistered(roots[0]) && !IsRegistered(roots[1]),
                    factory.Disposals, Retired: first.NativeHost is null && second.NativeHost is null && !first.IsVisible && !second.IsVisible,
                    Finished: dispatcher.HasShutdownFinished, aborted, managedClosed, sink.ListeningFailures, sink.CloseAttempts);
            }
            finally
            {
                sinkField.SetValue(null, previousSink);
            }
        });

        await Assert.That(result.failure).IsSameReferenceAs(expected);
        await Assert.That(result.repeated).IsNull();
        await Assert.That(result.registeredBefore).IsTrue();
        await Assert.That(result.Removed).IsTrue();
        await Assert.That(result.Disposals).IsEqualTo(WindowCount);
        await Assert.That(result.Retired).IsTrue();
        await Assert.That(result.Finished).IsTrue();
        await Assert.That(result.aborted).IsEqualTo(1);
        await Assert.That(result.managedClosed).IsEqualTo(0);
        await Assert.That(result.ListeningFailures).IsEqualTo(failListening ? 1 : 0);
        await Assert.That(result.CloseAttempts).IsEqualTo(failListening ? 1 : WindowCount);
    }

    /// <summary>Checks the actual provider registry while retaining the observed provider.</summary>
    /// <param name="provider">The provider observed at window opening.</param>
    /// <returns>Whether the provider is currently registered.</returns>
    private static bool IsRegistered(object provider)
    {
        var registry = typeof(AutomationInteropProvider).Assembly.GetType("System.Windows.Automation.Provider.AutomationRootRegistry")
            ?? throw new InvalidOperationException("The automation root registry is missing.");
        var snapshot = registry.GetMethod("Snapshot", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The automation registry snapshot is missing.");
        foreach (var root in (Array)snapshot.Invoke(null, null)!)
        {
            if (ReferenceEquals(root, provider))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Captures the original public lifecycle exception.</summary>
    /// <param name="operation">The dispatcher operation.</param>
    /// <returns>The exception, or null on success.</returns>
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

    /// <summary>Runs the scenario without an application on an isolated dispatcher thread.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="operation">The owner-thread scenario.</param>
    /// <returns>The scenario result.</returns>
    private static async Task<T> OnUiThread<T>(Func<T> operation)
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var currentField = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The application publication seam is missing.");
        var previousApplication = currentField.GetValue(null);
        currentField.SetValue(null, null);
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            T result = default!;
            Exception? failure = null;
            try
            {
                result = operation();
            }
            catch (Exception exception)
            {
                failure = exception;
            }

            var cleanupFailure = CaptureFailure(Dispatcher.CurrentDispatcher.InvokeShutdown);
            failure ??= cleanupFailure;
            if (failure is null)
            {
                completion.SetResult(result);
            }
            else
            {
                completion.SetException(failure);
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

    /// <summary>Implements the internal bridge through a runtime proxy and records actual event attempts.</summary>
    public class SinkProxy : DispatchProxy
    {
        /// <summary>Gets the providers observed during opening.</summary>
        internal List<object> Opened { get; } = [];

        /// <summary>Gets or sets the one failure to inject after both windows have opened.</summary>
        internal Exception? Failure { get; set; }

        /// <summary>Gets or sets whether the listening property fails instead of delivery.</summary>
        internal bool FailListening { get; set; }

        /// <summary>Gets the number of failed listening checks.</summary>
        internal int ListeningFailures { get; private set; }

        /// <summary>Gets the number of actual window-closed delivery attempts.</summary>
        internal int CloseAttempts { get; private set; }

        /// <inheritdoc/>
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == "get_ClientsAreListening")
            {
                if (FailListening && Failure is { } failure)
                {
                    Failure = null;
                    ListeningFailures++;
                    throw failure;
                }

                return true;
            }

            if (targetMethod?.Name != "Raise" || args is not [var provider, AutomationEventArgs eventArgs])
            {
                return null;
            }

            RecordEvent(provider!, eventArgs);
            return null;
        }

        /// <summary>Records a provider event and injects the requested close-delivery failure.</summary>
        /// <param name="provider">The event source.</param>
        /// <param name="eventArgs">The delivered event.</param>
        private void RecordEvent(object provider, AutomationEventArgs eventArgs)
        {
            if (ReferenceEquals(eventArgs.EventId, WindowPatternIdentifiers.WindowOpenedEvent))
            {
                Opened.Add(provider);
                return;
            }

            if (!ReferenceEquals(eventArgs.EventId, WindowPatternIdentifiers.WindowClosedEvent))
            {
                return;
            }

            CloseAttempts++;
            if (FailListening || Failure is not { } failure)
            {
                return;
            }

            Failure = null;
            throw failure;
        }
    }

    /// <summary>Creates independent observable presentation hosts.</summary>
    private sealed class HostFactory : IPresentationHostFactory
    {
        /// <summary>Gets the number of retired hosts.</summary>
        internal int Disposals { get; private set; }

        /// <inheritdoc/>
        public IWindowHost Create(Window window) => new Host(this);

        /// <summary>Records a host retirement.</summary>
        internal void RecordDisposal() => Disposals++;
    }

    /// <summary>Provides a real managed host lifetime without native desktop dependencies.</summary>
    /// <param name="factory">The observer of host retirement.</param>
    private sealed class Host(HostFactory factory) : IWindowHost
    {
        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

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
        public void Dispose()
        {
            IsOpen = false;
            factory.RecordDisposal();
        }
    }
}
