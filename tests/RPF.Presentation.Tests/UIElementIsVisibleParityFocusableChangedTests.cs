// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF FocusableChanged event and shared event-store behavior.</summary>
public sealed class UIElementIsVisibleParityFocusableChangedTests
{
    /// <summary>The maximum time allowed for a sequential worker operation.</summary>
    private const int WorkerJoinSeconds = 5;

    /// <summary>The argument name used by the WPF event store.</summary>
    private const string HandlerParameterName = "handler";

    /// <summary>The owner metadata exposes WPF's static Focusable change callback shape.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerMetadataCallbackHasWpfMethodShape()
    {
        const int parameterCount = 2;
        var callback = UIElement.FocusableProperty.GetMetadata(typeof(UIElement)).PropertyChangedCallback;
        await Assert.That(callback).IsNotNull();
        var method = callback!.Method;
        var parameters = method.GetParameters();
        await Assert.That(callback.Target).IsNull();
        await Assert.That(method.Name).IsEqualTo("OnFocusableChanged");
        await Assert.That(method.DeclaringType).IsEqualTo(typeof(UIElement));
        await Assert.That(method.IsStatic).IsTrue();
        await Assert.That(method.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(parameters.Length).IsEqualTo(parameterCount);
        await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(DependencyObject));
        await Assert.That(parameters[1].ParameterType).IsEqualTo(typeof(DependencyPropertyChangedEventArgs));
    }

    /// <summary>The declared public event and both accessors have WPF's delegate signatures.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicEventAndAccessorsHaveWpfSignatures()
    {
        const int parameterCount = 1;
        var eventInfo = typeof(UIElement).GetEvent(nameof(UIElement.FocusableChanged), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        await Assert.That(eventInfo).IsNotNull();
        await Assert.That(eventInfo!.DeclaringType).IsEqualTo(typeof(UIElement));
        await Assert.That(eventInfo.EventHandlerType).IsEqualTo(typeof(DependencyPropertyChangedEventHandler));
        var add = eventInfo.GetAddMethod();
        var remove = eventInfo.GetRemoveMethod();
        await Assert.That(add).IsNotNull();
        await Assert.That(remove).IsNotNull();
        foreach (var accessor in new[] { add!, remove! })
        {
            var parameters = accessor.GetParameters();
            await Assert.That(accessor.IsPublic).IsTrue();
            await Assert.That(accessor.IsStatic).IsFalse();
            await Assert.That(accessor.IsSpecialName).IsTrue();
            await Assert.That(accessor.ReturnType).IsEqualTo(typeof(void));
            await Assert.That(parameters.Length).IsEqualTo(parameterCount);
            await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(DependencyPropertyChangedEventHandler));
        }
    }

    /// <summary>Owner and derived elements publish effective transitions with the expected payload.</summary>
    /// <param name="derived">Whether to use a derived element.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ChangesPublishPayloadAndSuppressEqualValues(bool derived)
    {
        UIElement element = derived ? new DerivedElement() : new UIElement();
        var payloadsMatch = true;
        var transitions = new List<string>();
        element.FocusableChanged += (sender, args) =>
        {
            payloadsMatch &= ReferenceEquals(sender, element) && ReferenceEquals(args.Property, UIElement.FocusableProperty)
                && Equals(args.NewValue, element.Focusable);
            transitions.Add($"{args.OldValue}:{args.NewValue}");
        };
        element.Focusable = false;
        element.Focusable = true;
        element.Focusable = true;
        element.ClearValue(UIElement.FocusableProperty);
        element.ClearValue(UIElement.FocusableProperty);
        var result = string.Join(",", transitions);

        await Assert.That(payloadsMatch).IsTrue();
        await Assert.That(result).IsEqualTo("False:True,True:False");
    }

    /// <summary>Nested dispatch uses updated subscriptions while outer dispatch retains its snapshot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantChangeUsesUpdatedHandlersAndOuterSnapshot()
    {
        var element = new UIElement();
        var calls = new List<string>();
        DependencyPropertyChangedEventHandler second = (_, args) => calls.Add($"second:{args.NewValue}:{element.Focusable}");
        DependencyPropertyChangedEventHandler added = (_, args) => calls.Add($"added:{args.NewValue}:{element.Focusable}");
        DependencyPropertyChangedEventHandler first = null!;
        first = (_, args) =>
        {
            calls.Add($"first:{args.NewValue}:{element.Focusable}");
            element.FocusableChanged -= first;
            element.FocusableChanged -= second;
            element.FocusableChanged += added;
            element.Focusable = false;
        };
        element.FocusableChanged += first + second;
        element.Focusable = true;
        var result = string.Join(",", calls);
        var current = element.Focusable;
        element.FocusableChanged -= added;

        await Assert.That(result).IsEqualTo("first:True:True,added:False:False,second:True:False");
        await Assert.That(current).IsFalse();
    }

    /// <summary>A throwing observer stops later observers after the value is committed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExceptionStopsDispatchAfterValueCommits()
    {
        var element = new UIElement();
        var expected = new InvalidOperationException("Focusable observer failed.");
        var calls = new List<string>();
        DependencyPropertyChangedEventHandler throwing = (_, _) =>
        {
            calls.Add($"throw:{element.Focusable}");
            throw expected;
        };
        DependencyPropertyChangedEventHandler later = (_, args) => calls.Add($"later:{args.NewValue}");
        element.FocusableChanged += throwing + later;
        var failure = CaptureFailure(() => element.Focusable = true);
        var committed = element.Focusable;
        element.FocusableChanged -= throwing;
        element.Focusable = false;
        var result = string.Join(",", calls);

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(committed).IsTrue();
        await Assert.That(result).IsEqualTo("throw:True,later:False");
    }

    /// <summary>Sequential foreign-thread subscription and removal affect owner-thread dispatch.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignThreadCanAddAndRemoveHandlerSequentially()
    {
        const int expectedCalls = 1;
        var element = new UIElement();
        var calls = 0;
        DependencyPropertyChangedEventHandler handler = (_, _) => calls++;
        var added = RunOnWorker(() => element.FocusableChanged += handler);
        (bool Joined, Exception? Failure) removed = default;
        if (added.Joined && added.Failure is null)
        {
            element.Focusable = true;
            removed = RunOnWorker(() => element.FocusableChanged -= handler);
        }

        if (removed.Joined && removed.Failure is null)
        {
            element.Focusable = false;
        }

        await Assert.That(added.Joined).IsTrue();
        await Assert.That(added.Failure).IsNull();
        await Assert.That(removed.Joined).IsTrue();
        await Assert.That(removed.Failure).IsNull();
        await Assert.That(calls).IsEqualTo(expectedCalls);
    }

    /// <summary>Null validation and store reclamation include visibility and routed subscriptions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullHandlersFollowSharedStoreLifetime()
    {
        var element = new UIElement();
        var freshRemove = CaptureFailure(() => element.FocusableChanged -= null!);
        var failedAdd = CaptureFailure(() => element.FocusableChanged += null!);
        var allocatedRemove = CaptureFailure(() => element.FocusableChanged -= null!);
        DependencyPropertyChangedEventHandler absent = static (_, _) => { };
        element.FocusableChanged -= absent;
        var reclaimedRemove = CaptureFailure(() => element.FocusableChanged -= null!);

        DependencyPropertyChangedEventHandler visible = static (_, _) => { };
        DependencyPropertyChangedEventHandler focusable = static (_, _) => { };
        RoutedEventHandler routed = static (_, _) => { };
        element.IsVisibleChanged += visible;
        element.FocusableChanged += focusable;
        element.GotFocus += routed;
        element.FocusableChanged -= focusable;
        var visibleAndRoutedRemove = CaptureFailure(() => element.FocusableChanged -= null!);
        element.IsVisibleChanged -= visible;
        var routedRemove = CaptureFailure(() => element.FocusableChanged -= null!);
        element.GotFocus -= routed;
        var finalRemove = CaptureFailure(() => element.FocusableChanged -= null!);

        element.FocusableChanged += focusable;
        element.IsVisibleChanged += visible;
        element.GotFocus += routed;
        element.IsVisibleChanged -= visible;
        element.GotFocus -= routed;
        var focusableKeepsStore = CaptureFailure(() => element.IsVisibleChanged -= null!);
        element.FocusableChanged -= focusable;
        var otherEventReclaimed = CaptureFailure(() => element.IsVisibleChanged -= null!);

        await Assert.That(freshRemove).IsNull();
        await Assert.That(failedAdd).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)failedAdd!).ParamName).IsEqualTo(HandlerParameterName);
        await Assert.That(allocatedRemove).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)allocatedRemove!).ParamName).IsEqualTo(HandlerParameterName);
        await Assert.That(reclaimedRemove).IsNull();
        await Assert.That(visibleAndRoutedRemove).IsTypeOf<ArgumentNullException>();
        await Assert.That(routedRemove).IsTypeOf<ArgumentNullException>();
        await Assert.That(finalRemove).IsNull();
        await Assert.That(focusableKeepsStore).IsTypeOf<ArgumentNullException>();
        await Assert.That(otherEventReclaimed).IsNull();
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

    /// <summary>Exercises the event through an inherited owner.</summary>
    private sealed class DerivedElement : UIElement;
}
