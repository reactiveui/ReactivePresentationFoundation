// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF IsEnabledChanged API and shared event-store behavior.</summary>
public sealed class UIElementIsVisibleParityIsEnabledChangedTests
{
    /// <summary>The maximum time allowed for a sequential worker operation.</summary>
    private const int WorkerJoinSeconds = 5;

    /// <summary>The event-store argument name for a null handler.</summary>
    private const string HandlerParameterName = "handler";

    /// <summary>The declared event and accessors expose WPF's delegate signatures.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicEventAndAccessorsHaveWpfSignatures()
    {
        const int parameterCount = 1;
        var eventInfo = typeof(UIElement).GetEvent(nameof(UIElement.IsEnabledChanged), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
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

    /// <summary>The owner metadata exposes WPF's metadata type and static change-callback shape.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerMetadataHasWpfChangeCallbackShape()
    {
        const int parameterCount = 2;
        var metadata = UIElement.IsEnabledProperty.GetMetadata(typeof(UIElement));
        await Assert.That(metadata.GetType()).IsEqualTo(typeof(UIPropertyMetadata));
        await Assert.That((bool)metadata.DefaultValue!).IsTrue();
        var callback = metadata.PropertyChangedCallback;
        await Assert.That(callback).IsNotNull();
        var method = callback!.Method;
        var parameters = method.GetParameters();
        await Assert.That(callback.Target).IsNull();
        await Assert.That(method.Name).IsEqualTo("OnIsEnabledChanged");
        await Assert.That(method.DeclaringType).IsEqualTo(typeof(UIElement));
        await Assert.That(method.IsStatic).IsTrue();
        await Assert.That(method.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(parameters.Length).IsEqualTo(parameterCount);
        await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(DependencyObject));
        await Assert.That(parameters[1].ParameterType).IsEqualTo(typeof(DependencyPropertyChangedEventArgs));
    }

    /// <summary>Effective changes publish the owner and property payload once per transition.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerChangesPublishPayloadAndSuppressEqualValues()
    {
        var element = new UIElement();
        var payloadsMatch = true;
        var transitions = new List<string>();
        element.IsEnabledChanged += (sender, args) =>
        {
            payloadsMatch &= ReferenceEquals(sender, element) && ReferenceEquals(args.Property, UIElement.IsEnabledProperty)
                && Equals(args.NewValue, element.IsEnabled);
            transitions.Add($"{args.OldValue}:{args.NewValue}");
        };
        element.IsEnabled = true;
        element.IsEnabled = false;
        element.IsEnabled = false;
        element.IsEnabled = true;
        element.IsEnabled = true;
        var result = string.Join(",", transitions);

        await Assert.That(payloadsMatch).IsTrue();
        await Assert.That(result).IsEqualTo("True:False,False:True");
    }

    /// <summary>Nested dispatch uses changed subscriptions while the outer invocation keeps its snapshot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantChangeUsesUpdatedHandlersAndOuterSnapshot()
    {
        var element = new UIElement();
        var calls = new List<string>();
        DependencyPropertyChangedEventHandler second = (_, args) => calls.Add($"second:{args.NewValue}:{element.IsEnabled}");
        DependencyPropertyChangedEventHandler added = (_, args) => calls.Add($"added:{args.NewValue}:{element.IsEnabled}");
        DependencyPropertyChangedEventHandler first = null!;
        first = (_, args) =>
        {
            calls.Add($"first:{args.NewValue}:{element.IsEnabled}");
            element.IsEnabledChanged -= first;
            element.IsEnabledChanged -= second;
            element.IsEnabledChanged += added;
            element.IsEnabled = true;
        };
        element.IsEnabledChanged += first + second;
        element.IsEnabled = false;
        var result = string.Join(",", calls);
        var current = element.IsEnabled;
        element.IsEnabledChanged -= added;

        await Assert.That(result).IsEqualTo("first:False:False,added:True:True,second:False:True");
        await Assert.That(current).IsTrue();
    }

    /// <summary>Throwing observers stop later observers after the effective value commits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExceptionStopsDispatchAfterValueCommits()
    {
        var element = new UIElement();
        var expected = new InvalidOperationException("Enabled observer failed.");
        var calls = new List<string>();
        DependencyPropertyChangedEventHandler throwing = (_, _) =>
        {
            calls.Add($"throw:{element.IsEnabled}");
            throw expected;
        };
        DependencyPropertyChangedEventHandler later = (_, args) => calls.Add($"later:{args.NewValue}");
        element.IsEnabledChanged += throwing + later;
        var failure = CaptureFailure(() => element.IsEnabled = false);
        var committed = element.IsEnabled;
        element.IsEnabledChanged -= throwing;
        element.IsEnabled = true;
        var result = string.Join(",", calls);

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(committed).IsFalse();
        await Assert.That(result).IsEqualTo("throw:False,later:True");
    }

    /// <summary>Sequential worker subscriptions and removals affect owner-thread dispatch.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WorkerCanAddAndRemoveHandlerSequentially()
    {
        const int expectedCalls = 1;
        var element = new UIElement();
        var calls = 0;
        DependencyPropertyChangedEventHandler handler = (_, _) => calls++;
        var added = RunOnWorker(() => element.IsEnabledChanged += handler);
        (bool Joined, Exception? Failure) removed = default;
        if (added.Joined && added.Failure is null)
        {
            element.IsEnabled = false;
            removed = RunOnWorker(() => element.IsEnabledChanged -= handler);
        }

        if (removed.Joined && removed.Failure is null)
        {
            element.IsEnabled = true;
        }

        await Assert.That(added.Joined).IsTrue();
        await Assert.That(added.Failure).IsNull();
        await Assert.That(removed.Joined).IsTrue();
        await Assert.That(removed.Failure).IsNull();
        await Assert.That(calls).IsEqualTo(expectedCalls);
    }

    /// <summary>Null validation and reclamation share storage with UIElement and framework events.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullHandlersFollowSharedStoreLifetime()
    {
        var element = new FrameworkElement();
        var freshRemove = CaptureFailure(() => element.IsEnabledChanged -= null!);
        var failedAdd = CaptureFailure(() => element.IsEnabledChanged += null!);
        var allocatedRemove = CaptureFailure(() => element.IsEnabledChanged -= null!);
        DependencyPropertyChangedEventHandler enabled = static (_, _) => { };
        DependencyPropertyChangedEventHandler focusable = static (_, _) => { };
        DependencyPropertyChangedEventHandler visible = static (_, _) => { };
        EventHandler initialized = static (_, _) => { };
        RoutedEventHandler routed = static (_, _) => { };
        element.IsEnabledChanged -= enabled;
        var reclaimedRemove = CaptureFailure(() => element.IsEnabledChanged -= null!);

        element.IsEnabledChanged += enabled;
        element.FocusableChanged += focusable;
        element.IsVisibleChanged += visible;
        element.Initialized += initialized;
        element.GotFocus += routed;
        element.IsEnabledChanged -= enabled;
        var remainingKeepStore = CaptureFailure(() => element.IsEnabledChanged -= null!);
        element.FocusableChanged -= focusable;
        element.IsVisibleChanged -= visible;
        element.GotFocus -= routed;
        var initializedKeepsStore = CaptureFailure(() => element.IsEnabledChanged -= null!);
        element.Initialized -= initialized;
        var frameworkRemovalKeepsStore = CaptureFailure(() => element.IsEnabledChanged -= null!);
        element.IsEnabledChanged -= enabled;
        var finalRemove = CaptureFailure(() => element.IsEnabledChanged -= null!);

        element.IsEnabledChanged += enabled;
        var enabledKeepsStore = CaptureFailure(() => element.Initialized -= null!);
        element.IsEnabledChanged -= enabled;
        var frameworkAfterReclaim = CaptureFailure(() => element.Initialized -= null!);

        await Assert.That(freshRemove).IsNull();
        await Assert.That(failedAdd).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)failedAdd!).ParamName).IsEqualTo(HandlerParameterName);
        await Assert.That(allocatedRemove).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)allocatedRemove!).ParamName).IsEqualTo(HandlerParameterName);
        await Assert.That(reclaimedRemove).IsNull();
        await Assert.That(remainingKeepStore).IsTypeOf<ArgumentNullException>();
        await Assert.That(initializedKeepsStore).IsTypeOf<ArgumentNullException>();
        await Assert.That(frameworkRemovalKeepsStore).IsTypeOf<ArgumentNullException>();
        await Assert.That(finalRemove).IsNull();
        await Assert.That(enabledKeepsStore).IsTypeOf<ArgumentNullException>();
        await Assert.That(frameworkAfterReclaim).IsNull();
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
}
