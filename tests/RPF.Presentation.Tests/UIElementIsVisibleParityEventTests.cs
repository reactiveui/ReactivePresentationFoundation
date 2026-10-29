// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF event-store and delegate dispatch contract of IsVisibleChanged.</summary>
/// <remarks>
/// Expected behavior comes from dotnet/wpf PresentationCore System/Windows/UIElement.cs
/// (IsVisibleChanged and RaiseDependencyPropertyChanged), Generated/UIElement.cs
/// (EventHandlersStoreAdd/Remove and AddHandler/RemoveHandler), and EventHandlersStore.cs
/// (Add/Remove). The store allocates before validating an added CLR handler and validates
/// a removed CLR handler only when the shared store exists. Dispatch invokes one captured delegate.
/// </remarks>
[NotInParallel]
public sealed class UIElementIsVisibleParityEventTests
{
    /// <summary>The parameter name used when validating event handlers.</summary>
    private const string HandlerParameterName = "handler";

    /// <summary>An unrelated routed event that uses the same WPF event-handler store.</summary>
    private static readonly RoutedEvent OtherEvent = EventManager.RegisterRoutedEvent(
        "IsVisibleParityOther",
        RoutingStrategy.Direct,
        typeof(RoutedEventHandler),
        typeof(UIElementIsVisibleParityEventTests));

    /// <summary>A fresh element has no store, so removing null is a no-op.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullRemovalOnFreshElementDoesNotAllocateStore()
    {
        var element = new UIElement();
        element.IsVisibleChanged -= null!;
        element.IsVisibleChanged -= null!;
        await Assert.That(element.IsVisible).IsFalse();
    }

    /// <summary>A failed null add still allocates the WPF store before validation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedNullAddLeavesStoreForSubsequentNullRemoval()
    {
        var element = new UIElement();
        var addFailure = await Assert.That(() => element.IsVisibleChanged += null!).Throws<ArgumentNullException>();
        var removeFailure = await Assert.That(() => element.IsVisibleChanged -= null!).Throws<ArgumentNullException>();
        await Assert.That(addFailure?.ParamName).IsEqualTo(HandlerParameterName);
        await Assert.That(removeFailure?.ParamName).IsEqualTo(HandlerParameterName);

        // A valid removal on the empty store reclaims it, even for an absent handler.
        DependencyPropertyChangedEventHandler absent = static (_, _) => { };
        element.IsVisibleChanged -= absent;
        element.IsVisibleChanged -= null!;
    }

    /// <summary>Null removal validates while subscribed, then becomes a no-op after the last removal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RemovingLastVisibilityHandlerDisposesStore()
    {
        var element = new UIElement();
        DependencyPropertyChangedEventHandler handler = static (_, _) => { };
        element.IsVisibleChanged += handler;
        var failure = await Assert.That(() => element.IsVisibleChanged -= null!).Throws<ArgumentNullException>();
        await Assert.That(failure?.ParamName).IsEqualTo(HandlerParameterName);
        element.IsVisibleChanged -= handler;
        element.IsVisibleChanged -= null!;
    }

    /// <summary>An unrelated routed handler keeps CLR null-removal validation active.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RoutedHandlerAllocatesSharedStoreAndKeepsItAfterVisibilityRemoval()
    {
        var element = new UIElement();
        RoutedEventHandler routed = static (_, _) => { };
        DependencyPropertyChangedEventHandler visible = static (_, _) => { };
        element.AddHandler(OtherEvent, routed);
        await Assert.That(() => element.IsVisibleChanged -= null!).Throws<ArgumentNullException>();
        element.IsVisibleChanged += visible;
        element.IsVisibleChanged -= visible;
        await Assert.That(() => element.IsVisibleChanged -= null!).Throws<ArgumentNullException>();
        element.RemoveHandler(OtherEvent, routed);
        element.IsVisibleChanged -= null!;
    }

    /// <summary>Removing an absent CLR handler cannot discard a store containing a routed handler.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AbsentVisibilityRemovalPreservesUnrelatedRoutedDispatch()
    {
        var element = new UIElement();
        var calls = 0;
        RoutedEventHandler routed = (_, _) => calls++;
        DependencyPropertyChangedEventHandler absent = static (_, _) => { };
        element.AddHandler(OtherEvent, routed);
        element.IsVisibleChanged -= absent;
        element.RaiseEvent(new(OtherEvent));
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(() => element.IsVisibleChanged -= null!).Throws<ArgumentNullException>();
        element.RemoveHandler(OtherEvent, routed);
        element.IsVisibleChanged -= null!;
    }

    /// <summary>A valid routed removal also reclaims the empty store created by a failed CLR add.</summary>
    /// <param name="compatibilityOverload">Whether to use the RPF compatibility overload.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AbsentRoutedRemovalReclaimsStoreAfterFailedVisibilityAdd(bool compatibilityOverload)
    {
        var element = new UIElement();
        await Assert.That(() => element.IsVisibleChanged += null!).Throws<ArgumentNullException>();
        if (compatibilityOverload)
        {
            EventHandler<RoutedEventArgs> absent = static (_, _) => { };
            element.RemoveHandler(OtherEvent, absent);
        }
        else
        {
            RoutedEventHandler absent = static (_, _) => { };
            element.RemoveHandler(OtherEvent, absent);
        }

        element.IsVisibleChanged -= null!;
    }

    /// <summary>Removing an unrelated routed handler leaves visibility subscription and validation intact.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RoutedRemovalPreservesVisibilityHandler()
    {
        var element = new FrameworkElement();
        SetConnected(element, true);
        var calls = 0;
        DependencyPropertyChangedEventHandler visible = (_, _) => calls++;
        RoutedEventHandler routed = static (_, _) => { };
        element.IsVisibleChanged += visible;
        element.AddHandler(OtherEvent, routed);
        element.RemoveHandler(OtherEvent, routed);
        await Assert.That(() => element.IsVisibleChanged -= null!).Throws<ArgumentNullException>();
        element.Visibility = Visibility.Hidden;
        await Assert.That(calls).IsEqualTo(1);
        element.IsVisibleChanged -= visible;
        element.IsVisibleChanged -= null!;
        SetConnected(element, false);
    }

    /// <summary>Delegate removal removes the last matching duplicate and preserves subscription order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateRemovalRemovesLastOccurrence()
    {
        var element = new FrameworkElement();
        SetConnected(element, true);
        var calls = new List<string>();
        DependencyPropertyChangedEventHandler first = (_, _) => calls.Add("first");
        DependencyPropertyChangedEventHandler second = (_, _) => calls.Add("second");
        element.IsVisibleChanged += first;
        element.IsVisibleChanged += second;
        element.IsVisibleChanged += first;
        element.IsVisibleChanged -= first;
        element.Visibility = Visibility.Hidden;
        await Assert.That(string.Join(",", calls)).IsEqualTo("first,second");
        SetConnected(element, false);
    }

    /// <summary>A multicast removal removes the last matching contiguous invocation subsequence.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MulticastRemovalRemovesLastMatchingSubsequence()
    {
        var element = new FrameworkElement();
        SetConnected(element, true);
        var calls = new List<string>();
        DependencyPropertyChangedEventHandler first = (_, _) => calls.Add("first");
        DependencyPropertyChangedEventHandler second = (_, _) => calls.Add("second");
        var pair = first + second;
        element.IsVisibleChanged += pair;
        element.IsVisibleChanged += first;
        element.IsVisibleChanged += pair;
        var removeMethod = typeof(UIElement).GetEvent(nameof(UIElement.IsVisibleChanged))?.GetRemoveMethod()
            ?? throw new InvalidOperationException("The visibility event remove accessor is missing.");
        var removeHandler = removeMethod.CreateDelegate<Action<DependencyPropertyChangedEventHandler>>(element);
        removeHandler(pair);
        element.Visibility = Visibility.Hidden;
        await Assert.That(string.Join(",", calls)).IsEqualTo("first,second,first");
        SetConnected(element, false);
    }

    /// <summary>Subscription edits during dispatch affect only subsequent invocations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DispatchCapturesDelegateBeforeHandlerEditsSubscriptions()
    {
        var element = new FrameworkElement();
        SetConnected(element, true);
        var calls = new List<string>();
        DependencyPropertyChangedEventHandler second = (_, args) => calls.Add($"second:{args.NewValue}");
        DependencyPropertyChangedEventHandler added = (_, args) => calls.Add($"added:{args.NewValue}");
        DependencyPropertyChangedEventHandler first = null!;
        first = (_, args) =>
        {
            calls.Add($"first:{args.NewValue}");
            element.IsVisibleChanged -= first;
            element.IsVisibleChanged -= second;
            element.IsVisibleChanged += added;
        };
        element.IsVisibleChanged += first;
        element.IsVisibleChanged += second;
        element.Visibility = Visibility.Hidden;
        element.Visibility = Visibility.Visible;
        await Assert.That(string.Join(",", calls)).IsEqualTo("first:False,second:False,added:True");
        element.IsVisibleChanged -= added;
        SetConnected(element, false);
    }

    /// <summary>A nested visibility change obtains the updated delegate while the outer dispatch retains its snapshot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantVisibilityDispatchUsesNewSubscriptionsAndPreservesOuterPayload()
    {
        var element = new FrameworkElement();
        SetConnected(element, true);
        var calls = new List<string>();
        DependencyPropertyChangedEventHandler second = (_, args) => calls.Add($"second:{args.NewValue}:{element.IsVisible}");
        DependencyPropertyChangedEventHandler added = (_, args) => calls.Add($"added:{args.NewValue}:{element.IsVisible}");
        DependencyPropertyChangedEventHandler first = null!;
        first = (_, args) =>
        {
            calls.Add($"first:{args.NewValue}:{element.IsVisible}");
            element.IsVisibleChanged -= first;
            element.IsVisibleChanged -= second;
            element.IsVisibleChanged += added;
            element.Visibility = Visibility.Visible;
        };
        element.IsVisibleChanged += first;
        element.IsVisibleChanged += second;
        element.Visibility = Visibility.Hidden;
        await Assert.That(string.Join(",", calls)).IsEqualTo("first:False:False,added:True:True,second:False:True");
        await Assert.That(element.IsVisible).IsTrue();
        element.IsVisibleChanged -= added;
        SetConnected(element, false);
    }

    /// <summary>A throwing handler escapes unchanged, terminates dispatch, and leaves the committed visibility readable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HandlerExceptionStopsDispatchAfterVisibilityCommits()
    {
        var element = new FrameworkElement();
        SetConnected(element, true);
        var expected = new InvalidOperationException("Visibility observer failed.");
        var calls = new List<string>();
        DependencyPropertyChangedEventHandler throwing = (_, _) =>
        {
            calls.Add($"throw:{element.IsVisible}:{element.GetValue(UIElement.IsVisibleProperty)}");
            throw expected;
        };
        DependencyPropertyChangedEventHandler later = (_, args) => calls.Add($"later:{args.NewValue}");
        element.IsVisibleChanged += throwing;
        element.IsVisibleChanged += later;
        var failure = await Assert.That(() => element.Visibility = Visibility.Hidden).Throws<InvalidOperationException>();
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(element.IsVisible).IsFalse();
        await Assert.That(string.Join(",", calls)).IsEqualTo("throw:False:False");
        element.IsVisibleChanged -= throwing;
        element.Visibility = Visibility.Visible;
        await Assert.That(string.Join(",", calls)).IsEqualTo("throw:False:False,later:True");
        element.IsVisibleChanged -= later;
        SetConnected(element, false);
    }

    /// <summary>Uses the same internal presentation-connection seam as the existing visibility parity suite.</summary>
    /// <param name="element">The presentation root.</param>
    /// <param name="connected">The connection state.</param>
    private static void SetConnected(FrameworkElement element, bool connected)
    {
        var method = typeof(FrameworkElement).GetMethod("SetPresentationConnected", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The presentation connection seam is missing.");
        _ = method.Invoke(element, [connected]);
    }
}
