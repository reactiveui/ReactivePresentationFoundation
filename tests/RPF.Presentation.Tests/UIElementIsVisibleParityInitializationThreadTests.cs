// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks source-backed WPF initialization batching on sequential foreign threads.</summary>
public sealed class UIElementIsVisibleParityInitializationThreadTests
{
    /// <summary>The maximum time allowed for a worker operation.</summary>
    private const int WorkerJoinSeconds = 5;

    /// <summary>A worker can start a batch that the owning thread completes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WorkerBeginAndOwnerEndInitializeOnce()
    {
        const int expectedCalls = 1;
        var element = new FrameworkElement();
        var calls = 0;
        element.Initialized += (_, _) => calls++;
        var worker = RunOnWorker(element.BeginInit);
        bool? before = null;
        bool? after = null;
        if (worker.Joined && worker.Failure is null)
        {
            before = element.IsInitialized;
            element.EndInit();
            after = element.IsInitialized;
        }

        await Assert.That(worker.Joined).IsTrue();
        await Assert.That(worker.Failure).IsNull();
        await Assert.That(before == false).IsTrue();
        await Assert.That(after == true).IsTrue();
        await Assert.That(calls).IsEqualTo(expectedCalls);
    }

    /// <summary>A worker can run another batch after owner initialization without repeating the event.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WorkerBatchAfterInitializationDoesNotNotifyAgain()
    {
        const int expectedCalls = 1;
        var element = new FrameworkElement();
        var calls = 0;
        element.Initialized += (_, _) => calls++;
        element.BeginInit();
        element.EndInit();
        var worker = RunOnWorker(() =>
        {
            element.BeginInit();
            element.EndInit();
        });
        bool? initialized = worker.Joined ? element.IsInitialized : null;

        await Assert.That(worker.Joined).IsTrue();
        await Assert.That(worker.Failure).IsNull();
        await Assert.That(initialized == true).IsTrue();
        await Assert.That(calls).IsEqualTo(expectedCalls);
    }

    /// <summary>A worker can complete first initialization when a derived hook does not call base.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WorkerFirstInitializationCanUseDerivedHook()
    {
        const int expectedCalls = 1;
        var element = new DerivedHookElement();
        var worker = RunOnWorker(() =>
        {
            element.BeginInit();
            element.EndInit();
        });
        bool? initialized = worker.Joined ? element.IsInitialized : null;
        int? calls = worker.Joined ? element.HookCalls : null;

        await Assert.That(worker.Joined).IsTrue();
        await Assert.That(worker.Failure).IsNull();
        await Assert.That(initialized == true).IsTrue();
        await Assert.That(calls).IsEqualTo(expectedCalls);
    }

    /// <summary>A worker can rebatch an initialized element even while its layout is invalid.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WorkerBatchAfterInitializationDoesNotRequireValidLayout()
    {
        const int expectedCalls = 1;
        var element = new FrameworkElement();
        var calls = 0;
        element.Initialized += (_, _) => calls++;
        element.BeginInit();
        element.EndInit();
        element.InvalidateMeasure();
        var invalidBefore = !element.IsMeasureValid;
        var worker = RunOnWorker(() =>
        {
            element.BeginInit();
            element.EndInit();
        });
        bool? invalidAfter = worker.Joined ? !element.IsMeasureValid : null;
        bool? initialized = worker.Joined ? element.IsInitialized : null;

        await Assert.That(invalidBefore).IsTrue();
        await Assert.That(worker.Joined).IsTrue();
        await Assert.That(worker.Failure).IsNull();
        await Assert.That(invalidAfter == true).IsTrue();
        await Assert.That(initialized == true).IsTrue();
        await Assert.That(calls).IsEqualTo(expectedCalls);
    }

    /// <summary>A nested worker BeginInit fails for nesting, leaving the original batch open.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedWorkerBeginDoesNotConsumeOwnerBatch()
    {
        const int expectedCalls = 1;
        var element = new FrameworkElement();
        var calls = 0;
        element.Initialized += (_, _) => calls++;
        Exception? accessFailure = null;
        Exception? nestingFailure = null;
        var worker = RunOnWorker(() =>
        {
            accessFailure = CaptureFailure(element.VerifyAccess);
            element.BeginInit();
            nestingFailure = CaptureFailure(element.BeginInit);
        });
        bool? initialized = null;
        if (worker.Joined && worker.Failure is null)
        {
            element.EndInit();
            initialized = element.IsInitialized;
        }

        await Assert.That(worker.Joined).IsTrue();
        await Assert.That(worker.Failure).IsNull();
        await Assert.That(accessFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(nestingFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(nestingFailure!.Message).IsNotEqualTo(accessFailure!.Message);
        await Assert.That(initialized == true).IsTrue();
        await Assert.That(calls).IsEqualTo(expectedCalls);
    }

    /// <summary>An unmatched worker EndInit fails for the missing batch and leaves initialization usable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnmatchedWorkerEndDoesNotChangeInitializationState()
    {
        const int expectedCalls = 1;
        var element = new FrameworkElement();
        var calls = 0;
        element.Initialized += (_, _) => calls++;
        Exception? accessFailure = null;
        Exception? unmatchedFailure = null;
        var worker = RunOnWorker(() =>
        {
            accessFailure = CaptureFailure(element.VerifyAccess);
            unmatchedFailure = CaptureFailure(element.EndInit);
        });
        bool? before = null;
        bool? after = null;
        if (worker.Joined && worker.Failure is null)
        {
            before = element.IsInitialized;
            element.BeginInit();
            element.EndInit();
            after = element.IsInitialized;
        }

        await Assert.That(worker.Joined).IsTrue();
        await Assert.That(worker.Failure).IsNull();
        await Assert.That(accessFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(unmatchedFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(unmatchedFailure!.Message).IsNotEqualTo(accessFailure!.Message);
        await Assert.That(before == false).IsTrue();
        await Assert.That(after == true).IsTrue();
        await Assert.That(calls).IsEqualTo(expectedCalls);
    }

    /// <summary>Runs one operation on a worker without concurrent owner-thread access.</summary>
    /// <param name="action">The operation to run.</param>
    /// <returns>Whether the worker completed and its captured exception.</returns>
    private static (bool Joined, Exception? Failure) RunOnWorker(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => failure = CaptureFailure(action)) { IsBackground = true };
        thread.Start();
        return (thread.Join(TimeSpan.FromSeconds(WorkerJoinSeconds)), failure);
    }

    /// <summary>Captures a synchronous failure for later assertion.</summary>
    /// <param name="action">The operation to run.</param>
    /// <returns>The exception, or null if it completed.</returns>
    private static Exception? CaptureFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Records initialization without calling the framework's base hook.</summary>
    private sealed class DerivedHookElement : FrameworkElement
    {
        /// <summary>Gets the number of initialization hook calls.</summary>
        internal int HookCalls { get; private set; }

        /// <inheritdoc/>
        protected override void OnInitialized(EventArgs e) => HookCalls++;
    }
}
