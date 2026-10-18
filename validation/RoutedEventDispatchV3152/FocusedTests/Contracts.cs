// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Windows;

namespace RoutedEventDispatchV3152.Focused;

/// <summary>Checks canonical handler information and the routed dispatch adapter boundary.</summary>
[NotInParallel]
public sealed partial class Contracts
{
    /// <summary>Public shape and oblivious nullability match the pinned genuine reference.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GenuinePublicSurfaceAndUnknownNullability()
    {
        var type = typeof(RoutedEventHandlerInfo);
        VerifyInfoType(type);
        VerifyInfoProperties(type);
        VerifyInfoMethods(type);
        VerifyInternalBridge(type);
        await Assert.That(type.Assembly.GetName().Name == "PresentationCore").IsTrue();
    }

    /// <summary>Defaults, delegate value equality and inherited value hashes retain collection behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultsDelegateValueEqualityAndHashCollections()
    {
        RoutedEventHandlerInfo empty = default;
        Require(empty.Handler is null && !empty.InvokeHandledEventsToo);
        var first = new Receiver();
        var second = new Receiver();
        var a = new RoutedEventHandler(first.One);
        var equalButDistinct = new RoutedEventHandler(first.One);
        Require(!ReferenceEquals(a, equalButDistinct) && a == equalButDistinct);
        var differentMethod = new RoutedEventHandler(first.Two);
        var differentTarget = new RoutedEventHandler(second.One);
        Delegate?[] delegates = [null, a, equalButDistinct, differentMethod, differentTarget, a + differentMethod, differentMethod + a, a + a];
        foreach (var left in delegates)
        {
            foreach (var right in delegates)
            {
                VerifyFlagPairs(left, right);
            }
        }

        Require(empty == Info(null, false) && empty.Equals((object)Info(null, false)));
        await Assert.That(!empty.Equals(null) && !empty.Equals(new object()) && !empty.Equals(a)).IsTrue();
    }

    /// <summary>Eligibility gates dispatch, and a canonical routed delegate bypasses the virtual hook.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HandledEligibilityAndDirectRoutedBypassesVirtualHook()
    {
        var target = new object();
        foreach (var handled in new[] { false, true })
        {
            foreach (var handledToo in new[] { false, true })
            {
                VerifyEligibility(target, handled, handledToo);
            }
        }

        // The direct delegate path does not validate sender/event or set the hook's flag.
        var empty = new DispatchArgs(null) { SkipBase = true };
        RoutedEventHandler permissive = (sender, e) => Require(sender is null && ReferenceEquals(e, empty) && !Flag(empty));
        Invoke(Info(permissive, false), null, empty);
        Require(empty.Seen.Count == 0);
        _ = Throws<NullReferenceException>(() => Invoke(Info(permissive, false), target, null!));
        Invoke(default, target, new(Event()) { Handled = true });
        var nullHandler = Throws<ArgumentNullException>(() => Invoke(default, target, new(Event())));
        await Assert.That(nullHandler.ParamName == "genericHandler").IsTrue();
    }

    /// <summary>Canonical validation occurs in order, while overrides receive original unvalidated values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanonicalBaseValidationOrderingAndDelegateShapes()
    {
        var sender = new object();
        var empty = new DispatchArgs(null);
        RoutedEventHandler routed = static (_, _) => throw new InvalidOperationException("Validation must run before this callback.");
        Require(Throws<ArgumentNullException>(() => empty.CallBase(null!, null)).ParamName == "genericHandler");
        Require(Throws<ArgumentNullException>(() => empty.CallBase(routed, null)).ParamName == "genericTarget");
        var missing = Throws<InvalidOperationException>(() => empty.CallBase(routed, sender));
        Require(missing.Message == "Every RoutedEventArgs must have a non-null RoutedEvent associated with it.");
        Require(!Flag(empty));
        var args = new DispatchArgs(Event());
        Require(Throws<ArgumentNullException>(() => Core(args, routed, null)).ParamName == "genericTarget");
        _ = Throws<InvalidOperationException>(() => Core(empty, routed, sender));
        Require(!Flag(args) && !Flag(empty));
        VerifyDelegateShapes(args, sender);
        var owner = new DispatchArgs(null) { SkipBase = true };
        owner.BeforeBase = (handler, target) => Require(handler is null && target is null && Flag(owner));
        Core(owner, null!, null);
        Require(owner.Seen.Count == 1 && !Flag(owner));
        owner.BeforeBase = (_, _) => throw missing;
        SameFailure(() => Core(owner, null!, null), missing);
        await Assert.That(!Flag(owner)).IsTrue();
    }

    /// <summary>Direct failures retain identity, and reflective dispatch preserves its own exception envelope.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReflectionEnvelopeDirectFailuresAndMulticastStopOrder()
    {
        var args = new DispatchArgs(Event());
        var sender = new object();
        var trace = new List<int>();
        var failure = new InvalidDataException("same callback exception");
        RoutedEventHandler a = (_, _) => trace.Add(1);
        RoutedEventHandler b = (_, _) => throw failure;
        RoutedEventHandler c = (_, _) => trace.Add(LastTraceValue);
        SameFailure(() => Core(args, a + b + c, sender), failure);
        Equal(trace, [1]);
        Require(!Flag(args));
        trace.Clear();
        SameFailure(() => Invoke(Info(a + b + c, false), sender, args), failure);
        Equal(trace, [1]);
        trace.Clear();
        CustomHandler x = (_, _) => trace.Add(1);
        CustomHandler y = (_, _) => throw failure;
        CustomHandler z = (_, _) => trace.Add(LastTraceValue);
        var wrapped = Throws<TargetInvocationException>(() => Core(args, x + y + z, sender));
        Require(ReferenceEquals(wrapped.InnerException, failure) && !Flag(args));
        Equal(trace, [1]);
        trace.Clear();
        wrapped = Throws<TargetInvocationException>(() => Invoke(Info(x + y + z, false), sender, args));
        Require(ReferenceEquals(wrapped.InnerException, failure) && wrapped.InnerException is not TargetInvocationException);
        Equal(trace, [1]);
        trace.Clear();
        EventHandler<RoutedEventArgs> compatible = (_, _) => throw failure;
        wrapped = Throws<TargetInvocationException>(() => args.CallBase(compatible, sender));
        Require(ReferenceEquals(wrapped.InnerException, failure) && !Flag(args));
        Core(args, x + z, sender);
        await Assert.That(trace.SequenceEqual([1, LastTraceValue])).IsTrue();
    }

    /// <summary>A real typed override receives the original delegate and preserves direct exception identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [SuppressMessage("Maintainability", "CA1508", Justification = "Typed callbacks update the captured invocation count; dataflow analysis does not track callback writes.")]
    public async Task RealTypedOverrideReceivesOriginalDelegateArgumentsAndExceptions()
    {
        var target = new object();
        var ev = Event();
        var calls = 0;
        var args = new RoutedPropertyChangedEventArgs<int>(OldPropertyValue, NewPropertyValue, ev);
        RoutedPropertyChangedEventHandler<int> handler = (sender, e) =>
        {
            Require(ReferenceEquals(sender, target) && ReferenceEquals(e, args));
            Require(e.OldValue == OldPropertyValue && e.NewValue == NewPropertyValue && Flag(args));
            calls++;
        };
        Invoke(Info(handler, false), target, args);
        Require(calls == 1 && !Flag(args));
        args.Handled = true;
        Invoke(Info(handler, false), target, args);
        Require(calls == 1);
        Invoke(Info(handler, true), target, args);
        Require(calls == TwoCalls);
        var failure = new InvalidDataException("typed override failure");
        RoutedPropertyChangedEventHandler<int> throwing = (_, _) => throw failure;
        SameFailure(() => Invoke(Info(throwing, true), target, args), failure);
        Require(!Flag(args));
        args.Handled = false;
        Invoke(Info(handler, false), target, args);
        await Assert.That(calls == ThreeCalls).IsTrue();
    }

    /// <summary>Canonical calls ignore an outer adapter, then restore it after nested success and failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanonicalCallsIgnoreMatchingOuterAdapterAndRestoreItAfterNestedFailure()
    {
        var sender = new object();
        var args = new DispatchArgs(Event());
        var trace = new List<string>();
        var nesting = false;
        var failure = new InvalidDataException("inner canonical failure");
        CustomHandler original = (_, _) => trace.Add(DelegateTrace);
        EventHandler<RoutedEventArgs> outerAdapter = (_, _) => trace.Add(OuterAdapterTrace);
        EventHandler<RoutedEventArgs> innerAdapter = (_, _) => trace.Add(InnerAdapterTrace);
        args.BeforeBase = (handler, target) =>
        {
            Require(ReferenceEquals(handler, original));
            if (nesting)
            {
                return;
            }

            nesting = true;
            Core(args, original, target);
            Adapt(args, original, target, innerAdapter);
            args.Replacement = new CustomHandler((_, _) => throw failure);
            var wrapped = Throws<TargetInvocationException>(() => Core(args, original, target));
            Require(ReferenceEquals(wrapped.InnerException, failure));
            args.Replacement = null;
        };
        Adapt(args, original, sender, outerAdapter);
        Equal(trace, [DelegateTrace, InnerAdapterTrace, OuterAdapterTrace]);
        Require(!Flag(args));
        args.BeforeBase = null;
        Core(args, original, sender);
        Equal(trace, [DelegateTrace, InnerAdapterTrace, OuterAdapterTrace, DelegateTrace]);
        trace.Clear();
        args.Replacement = new RoutedEventHandler((_, _) => trace.Add("replacement"));
        Adapt(args, original, sender, outerAdapter);
        Equal(trace, ["replacement"]);
        args.Replacement = null;
        trace.Clear();
        var throwingAdapter = new EventHandler<RoutedEventArgs>((_, _) => throw failure);
        SameFailure(() => Adapt(args, original, sender, throwingAdapter), failure);
        Core(args, original, sender);
        await Assert.That(trace.SequenceEqual([DelegateTrace])).IsTrue();
    }

    /// <summary>Nested canonical calls reproduce the genuine Boolean finally reset before restoring adapters.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedCanonicalFlagMatchesGenuineBooleanFinallyAndOuterAdapterReturns()
    {
        var sender = new object();
        var args = new DispatchArgs(Event());
        var trace = new List<string>();
        var nesting = false;
        CustomHandler handler = (_, _) => trace.Add(DelegateTrace);
        EventHandler<RoutedEventArgs> adapter = (_, _) => trace.Add("adapter");
        args.BeforeBase = (_, target) =>
        {
            if (nesting)
            {
                return;
            }

            nesting = true;
            Require(Flag(args));
            Core(args, handler, target);

            // Genuine WPF resets this Boolean; it does not restore a nesting depth.
            Require(!Flag(args));
            Adapt(args, handler, target, adapter);
        };
        Core(args, handler, sender);
        Equal(trace, [DelegateTrace, "adapter", DelegateTrace]);
        await Assert.That(!Flag(args)).IsTrue();
    }

    /// <summary>Existing adapters retain permissive null handling, bypass choices and exception identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [SuppressMessage("Maintainability", "CA1508", Justification = "Registered adapters mutate the captured invocation count; dataflow analysis does not track callback writes.")]
    public async Task ExistingAdapterExtensionsRemainPermissiveAndKeepTheirExceptionIdentity()
    {
        var args = new DispatchArgs(null);
        var sender = new object();
        var calls = 0;
        CustomHandler original = static (_, _) => throw new InvalidOperationException("Use the adapter.");
        EventHandler<RoutedEventArgs> adapter = (target, e) =>
        {
            Require(target is null && ReferenceEquals(e, args));
            calls++;
        };
        Adapt(args, original, null, adapter);
        Require(calls == 1 && args.Seen.Count == 1);
        var failure = new InvalidDataException("adapter failure");
        SameFailure(() => Adapt(args, original, sender, (_, _) => throw failure), failure);
        Require(!Flag(args));
        var countBefore = args.Seen.Count;
        EventHandler<RoutedEventArgs> compatible = (_, _) => calls++;
        Adapt(args, compatible, sender, (_, _) => calls++);
        Require(args.Seen.Count == countBefore && calls == TwoCalls);
        args.RoutedEvent = EventManager.RegisterRoutedEvent("TypedDispatchV3152", RoutingStrategy.Direct, typeof(CustomHandler), typeof(Contracts));
        RoutedEventHandler mismatch = static (_, _) => throw new InvalidOperationException("The mismatch must select the adapter.");
        Adapt(args, mismatch, sender, (_, _) => calls++);
        Require(args.Seen.Count == countBefore && calls == ThreeCalls);
        Adapt(args, original, null, adapter);
        await Assert.That(args.Seen.Count == countBefore + 1 && calls == FourCalls).IsTrue();
    }

    /// <summary>Live routes preserve snapshots, handled transitions, content dispatch and typed input adapters.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveRoutesClassInstanceSnapshotsHandledEligibilityAndTypedInputAdapters()
    {
        var parent = new Element();
        var child = new Element();
        parent.Add(child);
        var ev = EventManager.RegisterRoutedEvent("RouteDispatchV3152", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(Contracts));
        var trace = new List<string>();
        var first = true;
        RoutedEventHandler late = (_, _) => trace.Add("late");
        RoutedEventHandler ordinary = (_, _) => trace.Add("ordinary");
        RoutedEventHandler suppressed = (_, _) => trace.Add("suppressed");
        RoutedEventHandler head = (sender, e) =>
        {
            Require(ReferenceEquals(sender, child));
            trace.Add("head");
            if (first)
            {
                child.RemoveHandler(ev, ordinary);
                child.AddHandler(ev, late);
                first = false;
            }

            e.Handled = true;
        };
        RoutedEventHandler classHandler = (sender, _) => trace.Add(ReferenceEquals(sender, child) ? ChildClassTrace : ParentClassTrace);
        EventManager.RegisterClassHandler(typeof(Element), ev, classHandler, true);
        child.AddHandler(ev, head);
        child.AddHandler(ev, suppressed);
        RoutedEventHandler reset = (_, e) =>
        {
            trace.Add(ResetTrace);
            e.Handled = false;
        };
        child.AddHandler(
            ev,
            reset,
            true);
        child.AddHandler(ev, ordinary);
        parent.AddHandler(ev, (_, _) => trace.Add(ParentTrace));
        child.RaiseEvent(new(ev));
        Equal(trace, [ChildClassTrace, "head", ResetTrace, "ordinary", ParentClassTrace, ParentTrace]);
        trace.Clear();
        child.RemoveHandler(ev, head);
        child.RemoveHandler(ev, suppressed);
        child.RaiseEvent(new(ev));
        await Assert.That(trace.SequenceEqual([ChildClassTrace, ResetTrace, "late", ParentClassTrace, ParentTrace])).IsTrue();
        VerifyLiveInputsAndContent(child, ev);
    }
}
