// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF FrameworkElement Initialized event-store interoperability.</summary>
public sealed class UIElementIsVisibleParityInitializedStoreTests
{
    /// <summary>The maximum time allowed for a sequential worker operation.</summary>
    private const int WorkerJoinSeconds = 5;

    /// <summary>The event-store argument name for a null handler.</summary>
    private const string HandlerParameterName = "handler";

    /// <summary>Sequential foreign-thread accessors affect owner-thread initialization.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WorkerAccessorsAndOwnerInitialization()
    {
        const int expectedCalls = 1;
        var element = new FrameworkElement();
        var calls = 0;
        var payloadMatches = true;
        EventHandler handler = (sender, args) =>
        {
            calls++;
            payloadMatches &= ReferenceEquals(sender, element) && ReferenceEquals(args, EventArgs.Empty) && element.IsInitialized;
        };
        var added = RunOnWorker(() => element.Initialized += handler);
        (bool Joined, Exception? Failure) removed = default;
        if (added.Joined && added.Failure is null)
        {
            element.BeginInit();
            element.EndInit();
            removed = RunOnWorker(() => element.Initialized -= handler);
        }

        if (removed.Joined && removed.Failure is null)
        {
            element.BeginInit();
            element.EndInit();
        }

        await Assert.That(added.Joined).IsTrue();
        await Assert.That(added.Failure).IsNull();
        await Assert.That(removed.Joined).IsTrue();
        await Assert.That(removed.Failure).IsNull();
        await Assert.That(calls).IsEqualTo(expectedCalls);
        await Assert.That(payloadMatches).IsTrue();
    }

    /// <summary>A worker can remove a subscription before the owner initializes the element.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WorkerRemovalBeforeInitializationPreventsCallback()
    {
        var element = new FrameworkElement();
        var calls = 0;
        EventHandler handler = (_, _) => calls++;
        var added = RunOnWorker(() => element.Initialized += handler);
        (bool Joined, Exception? Failure) removed = default;
        if (added.Joined && added.Failure is null)
        {
            removed = RunOnWorker(() => element.Initialized -= handler);
        }

        if (removed.Joined && removed.Failure is null)
        {
            element.BeginInit();
            element.EndInit();
        }

        await Assert.That(added.Joined).IsTrue();
        await Assert.That(added.Failure).IsNull();
        await Assert.That(removed.Joined).IsTrue();
        await Assert.That(removed.Failure).IsNull();
        await Assert.That(calls).IsEqualTo(0);
    }

    /// <summary>A failed null add allocates the store until a UIElement or routed removal reclaims it.</summary>
    /// <param name="routed">Whether reclamation uses a routed event.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FailedNullAddAllocatesUntilCoreRemoval(bool routed)
    {
        var element = new FrameworkElement();
        var freshRemove = CaptureFailure(() => element.Initialized -= null!);
        var failedAdd = CaptureFailure(() => element.Initialized += null!);
        var allocatedRemove = CaptureFailure(() => element.Initialized -= null!);
        EventHandler absent = static (_, _) => { };
        element.Initialized -= absent;
        var frameworkRemovalKeepsStore = CaptureFailure(() => element.Initialized -= null!);
        if (routed)
        {
            RoutedEventHandler missing = static (_, _) => { };
            element.GotFocus -= missing;
        }
        else
        {
            DependencyPropertyChangedEventHandler missing = static (_, _) => { };
            element.FocusableChanged -= missing;
        }

        var reclaimedRemove = CaptureFailure(() => element.Initialized -= null!);

        await Assert.That(freshRemove).IsNull();
        await Assert.That(failedAdd).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)failedAdd!).ParamName).IsEqualTo(HandlerParameterName);
        await Assert.That(allocatedRemove).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)allocatedRemove!).ParamName).IsEqualTo(HandlerParameterName);
        await Assert.That(frameworkRemovalKeepsStore).IsTypeOf<ArgumentNullException>();
        await Assert.That(reclaimedRemove).IsNull();
    }

    /// <summary>Removing the last real Initialized handler still leaves an allocated empty store.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LastInitializedRemovalDoesNotReclaimStore()
    {
        var element = new FrameworkElement();
        EventHandler initialized = static (_, _) => { };
        DependencyPropertyChangedEventHandler absent = static (_, _) => { };
        element.Initialized += initialized;
        element.Initialized -= initialized;
        var afterFrameworkRemoval = CaptureFailure(() => element.Initialized -= null!);
        var coreSeesAllocatedStore = CaptureFailure(() => element.IsVisibleChanged -= null!);
        element.IsVisibleChanged -= absent;
        var afterCoreRemoval = CaptureFailure(() => element.Initialized -= null!);

        await Assert.That(afterFrameworkRemoval).IsTypeOf<ArgumentNullException>();
        await Assert.That(coreSeesAllocatedStore).IsTypeOf<ArgumentNullException>();
        await Assert.That(afterCoreRemoval).IsNull();
    }

    /// <summary>Framework and UIElement registrations keep the same store alive in both directions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FrameworkAndCoreHandlersPreserveSharedStore()
    {
        const int expectedCalls = 1;
        var element = new FrameworkElement();
        var initializedCalls = 0;
        EventHandler initialized = (_, _) => initializedCalls++;
        DependencyPropertyChangedEventHandler visible = static (_, _) => { };
        DependencyPropertyChangedEventHandler focusable = static (_, _) => { };
        RoutedEventHandler routed = static (_, _) => { };
        element.Initialized += initialized;
        element.IsVisibleChanged += visible;
        element.FocusableChanged += focusable;
        element.GotFocus += routed;
        element.IsVisibleChanged -= visible;
        element.FocusableChanged -= focusable;
        element.GotFocus -= routed;
        var initializedKeepsStore = CaptureFailure(() => element.IsVisibleChanged -= null!);
        element.BeginInit();
        element.EndInit();
        element.Initialized -= initialized;
        var emptyFrameworkStore = CaptureFailure(() => element.Initialized -= null!);
        element.FocusableChanged -= focusable;
        var reclaimed = CaptureFailure(() => element.Initialized -= null!);

        element.IsVisibleChanged += visible;
        element.FocusableChanged += focusable;
        element.GotFocus += routed;
        element.Initialized += initialized;
        element.Initialized -= initialized;
        var allCoreHandlersKeepStore = CaptureFailure(() => element.Initialized -= null!);
        element.IsVisibleChanged -= visible;
        var focusableAndRoutedKeepStore = CaptureFailure(() => element.Initialized -= null!);
        element.FocusableChanged -= focusable;
        var routedKeepsStore = CaptureFailure(() => element.Initialized -= null!);
        element.GotFocus -= routed;
        var lastCoreRemovalReclaims = CaptureFailure(() => element.Initialized -= null!);

        await Assert.That(initializedCalls).IsEqualTo(expectedCalls);
        await Assert.That(initializedKeepsStore).IsTypeOf<ArgumentNullException>();
        await Assert.That(emptyFrameworkStore).IsTypeOf<ArgumentNullException>();
        await Assert.That(reclaimed).IsNull();
        await Assert.That(allCoreHandlersKeepStore).IsTypeOf<ArgumentNullException>();
        await Assert.That(focusableAndRoutedKeepStore).IsTypeOf<ArgumentNullException>();
        await Assert.That(routedKeepsStore).IsTypeOf<ArgumentNullException>();
        await Assert.That(lastCoreRemovalReclaims).IsNull();
    }

    /// <summary>Multicast removal removes the last pair; dispatch retains its captured invocation list.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [SuppressMessage("Usage", "SST2448:Delegate subtraction", Justification = "This test verifies WPF's removal of the last contiguous multicast sequence.")]
    public async Task MulticastRemovalAndMutationUseSnapshotAndInitializeOnce()
    {
        var element = new FrameworkElement();
        var calls = new List<string>();
        EventHandler second = (_, _) => calls.Add("second");
        EventHandler middle = (_, _) => calls.Add("middle");
        EventHandler added = (_, _) => calls.Add("added");
        EventHandler first = null!;
        first = (_, _) =>
        {
            calls.Add("first");
            element.Initialized -= first;
            element.Initialized -= second;
            element.Initialized += added;
        };
        var pair = first + second;
        element.Initialized += pair;
        element.Initialized += middle;
        element.Initialized += pair;
        element.Initialized -= pair;
        element.BeginInit();
        element.EndInit();
        element.BeginInit();
        element.EndInit();
        element.Initialized -= added;
        element.Initialized -= middle;
        var result = string.Join(",", calls);

        await Assert.That(result).IsEqualTo("first,second,middle");
    }

    /// <summary>Runs an operation on a worker without concurrent owner-thread access.</summary>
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
}
