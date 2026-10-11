// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies canonical layout entrypoints and measurement resource boundaries.</summary>
[NotInParallel]
public sealed partial class LayoutEntrypointTests
{
    /// <summary>Public layout methods belong to UIElement and are not extension slots.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicLayoutEntriesAreInheritedNonvirtualMethods()
    {
        var measure = typeof(UIElement).GetMethod(nameof(UIElement.Measure), [typeof(Size)])!;
        var arrange = typeof(UIElement).GetMethod(nameof(UIElement.Arrange), [typeof(Rect)])!;
        var frameworkMeasure = typeof(FrameworkElement).GetMethod(nameof(UIElement.Measure), [typeof(Size)])!;
        var frameworkArrange = typeof(FrameworkElement).GetMethod(nameof(UIElement.Arrange), [typeof(Rect)])!;
        await Assert.That(measure.IsVirtual).IsFalse();
        await Assert.That(arrange.IsVirtual).IsFalse();
        await Assert.That(frameworkMeasure.DeclaringType).IsEqualTo(typeof(UIElement));
        await Assert.That(frameworkArrange.DeclaringType).IsEqualTo(typeof(UIElement));
    }

    /// <summary>Uncached resources refresh before both retained and collapsed measurement gates.</summary>
    /// <param name="collapsed">Whether the already measured element is collapsed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CachedAndCollapsedMeasureRefreshResources(bool collapsed)
    {
        var (element, resources, log) = CreateProbe();
        Layout(element);
        if (collapsed)
        {
            element.Visibility = Visibility.Collapsed;
            element.Measure(Available);
        }

        resources.Cache = false;
        AdvanceResourceVersionOnForeignThread();
        element.Measure(availableSize: Available);
        element.Measure(availableSize: Available);
        var callbacksOnOwner = resources.Threads.TrueForAll(static value => value == Environment.CurrentManagedThreadId);
        await Assert.That(resources.Calls).IsEqualTo(ThreeCalls);
        await Assert.That(element.MeasureCount).IsEqualTo(1);
        await Assert.That(element.ArrangeCount).IsEqualTo(1);
        await Assert.That(element.DesiredSize).IsEqualTo(collapsed ? default : Desired);
        await Assert.That(log[0]).IsEqualTo(ResourceStep);
        await Assert.That(log[1]).IsEqualTo(MeasureStep);
        await Assert.That(element.IsInitialized).IsFalse();
        await Assert.That(callbacksOnOwner).IsTrue();
    }

    /// <summary>Arrange refreshes measurement resources only when measurement is actually invalid.</summary>
    /// <param name="invalidateMeasure">Whether Arrange must measure first.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ArrangeOnlyRefreshesResourcesThroughRequiredMeasurement(bool invalidateMeasure)
    {
        var (element, resources, _) = CreateProbe();
        Layout(element);
        AdvanceResourceVersionOnForeignThread();
        if (invalidateMeasure)
        {
            element.InvalidateMeasure();
        }

        element.Arrange(finalRect: FinalRect);
        var expected = invalidateMeasure ? TwoCalls : 1;
        await Assert.That(resources.Calls).IsEqualTo(expected);
        await Assert.That(element.MeasureCount).IsEqualTo(expected);
        await Assert.That(element.ArrangeCount).IsEqualTo(expected);
        await Assert.That(element.IsMeasureValid).IsTrue();
        await Assert.That(element.IsArrangeValid).IsTrue();
    }

    /// <summary>A resource failure retains its identity and leaves retained layout recoverable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceFailurePreservesOriginalExceptionAndRecovers()
    {
        var (element, resources, _) = CreateProbe();
        Layout(element);
        resources.Cache = false;
        AdvanceResourceVersionOnForeignThread();
        var expected = new InvalidOperationException("original measurement resource failure");
        resources.Callback = () => throw expected;
        var actual = CaptureFailure(() => element.Measure(Available));
        element.Measure(Available);
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(resources.Calls).IsEqualTo(ThreeCalls);
        await Assert.That(element.MeasureCount).IsEqualTo(1);
        await Assert.That(element.IsMeasureValid).IsTrue();
    }

    /// <summary>Rejected foreign layout cannot initialize, measure, arrange or materialize resources.</summary>
    /// <param name="initialized">Whether the owner already completed a layout pass.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ForeignLayoutRejectsBeforeCallbacksAndOwnerCanRecover(bool initialized)
    {
        var (element, resources, log) = CreateProbe();
        if (initialized)
        {
            Layout(element);
            AdvanceResourceVersionOnForeignThread();
        }

        var beforeReads = resources.Calls;
        var beforeMeasures = element.MeasureCount;
        var beforeArranges = element.ArrangeCount;
        var beforeSteps = log.Count;
        var owner = Environment.CurrentManagedThreadId;
        var rejected = RejectForeignLayout(element);
        var retained = beforeReads == resources.Calls && beforeMeasures == element.MeasureCount &&
            beforeArranges == element.ArrangeCount && beforeSteps == log.Count;
        Layout(element);
        await Assert.That(rejected.Access).IsFalse();
        await Assert.That(rejected.Thread != owner).IsTrue();
        await Assert.That(rejected.Measure is InvalidOperationException).IsTrue();
        await Assert.That(rejected.Arrange is InvalidOperationException).IsTrue();
        await Assert.That(retained).IsTrue();
        await Assert.That(element.IsMeasureValid).IsTrue();
        await Assert.That(element.IsArrangeValid).IsTrue();
    }

    /// <summary>A failed foreign measure must not subscribe an otherwise untouched element to resource events.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectedForeignMeasureDoesNotInstallResourceSubscription()
    {
        var (element, resources, _) = CreateProbe();
        resources.Cache = false;
        _ = RejectForeignLayout(element);
        var readsAfterRejectedCall = resources.Calls;
        AdvanceResourceVersion();
        var readsAfterOwnerResourceEvent = resources.Calls;
        Layout(element);
        var callbacksOnOwner = resources.Threads.TrueForAll(static value => value == Environment.CurrentManagedThreadId);
        await Assert.That(readsAfterRejectedCall).IsEqualTo(0);
        await Assert.That(readsAfterOwnerResourceEvent).IsEqualTo(0);
        await Assert.That(resources.Calls > 0).IsTrue();
        await Assert.That(callbacksOnOwner).IsTrue();
        await Assert.That(element.IsMeasureValid).IsTrue();
        await Assert.That(element.IsArrangeValid).IsTrue();
    }

    /// <summary>Explicit initialization reentry measures once and preserves resource ordering.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitializationReentryPreservesSingleMeasure()
    {
        var (element, resources, log) = CreateProbe();
        element.Initialized += (_, _) => element.Measure(Available);
        element.BeginInit();
        element.EndInit();
        Layout(element);
        await Assert.That(log[0]).IsEqualTo(InitializedStep);
        await Assert.That(log[1]).IsEqualTo(ResourceStep);
        await Assert.That(element.IsInitialized).IsTrue();
        await Assert.That(resources.Calls).IsEqualTo(1);
        await Assert.That(element.MeasureCount).IsEqualTo(1);
        await Assert.That(element.ArrangeCount).IsEqualTo(1);
        await Assert.That(element.DesiredSize).IsEqualTo(Desired);
    }

    /// <summary>A nested resource measurement is followed by the existing accepted-style invalidation pass.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceCallbackReentryPreservesAcceptedStyleRemeasurement()
    {
        var (element, resources, log) = CreateProbe();
        resources.Callback = () => element.Measure(Available);
        Layout(element);
        await Assert.That(resources.Calls).IsEqualTo(1);
        await Assert.That(element.MeasureCount).IsEqualTo(TwoCalls);
        await Assert.That(element.ArrangeCount).IsEqualTo(1);
        await Assert.That(string.Join(",", log)).IsEqualTo("resource,measure,measure,arrange");
        await Assert.That(element.IsInitialized).IsFalse();
        await Assert.That(element.DesiredSize).IsEqualTo(Desired);
        await Assert.That(element.IsMeasureValid).IsTrue();
        await Assert.That(element.IsArrangeValid).IsTrue();
    }

    /// <summary>Native same-phase invalidation is ignored until a separate request after the completed pass.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SamePhaseInvalidationRequiresAnOutsideRequestForASecondPass()
    {
        var (element, _, _) = CreateProbe();
        element.Callback = element.InvalidateMeasure;
        element.Measure(Available);
        var firstValid = element.IsMeasureValid;
        Layout(element);
        await Assert.That(firstValid).IsTrue();
        await Assert.That(element.MeasureCount).IsEqualTo(1);
        element.InvalidateMeasure();
        Layout(element);
        await Assert.That(element.MeasureCount).IsEqualTo(TwoCalls);
        await Assert.That(element.IsMeasureValid).IsTrue();
        await Assert.That(element.IsArrangeValid).IsTrue();
    }
}
