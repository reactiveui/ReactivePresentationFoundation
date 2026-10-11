// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks RPF extension rollback and lazy-default identity after a throwing style provider; native WPF runtime execution is unverified.</summary>
public sealed class FreezableFrozenCurrentBindingParityLazyStyleRetryTests
{
    /// <summary>The callback order through raw history capture, failed adoption, retry and rejection.</summary>
    private const string ExpectedCallbacks = "style-empty,coerce-first-read,prototype-create,style-throw,coerce-caught-style,coerce-retry-read,style-empty,coerce-saved-child,coerce-reject";

    /// <summary>The mutation that promotes the recovered default into a local value.</summary>
    private const int ActiveMutation = 17;

    /// <summary>The later mutation that must not restore a retired default.</summary>
    private const int RetiredMutation = 29;

    /// <summary>A caught cache-adoption failure must remain retryable even when the surrounding assignment is rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CaughtStyleFailureThenRejectedCoercionPreservesRetriedDefaultIdentity()
    {
        var events = new List<string>();
        var styleFailure = new InvalidOperationException("default style cache adoption failed");
        var rejection = new InvalidOperationException("coercion rejected the replacement after retry");
        var owner = new Owner(events, styleFailure);
        var prototype = CreatePrototype(owner, events);
        var changes = new List<DependencyPropertyChangedEventArgs>();
        var metadata = System.Windows.PropertyMetadata.CreateFreezableDefault(prototype, (_, args) => changes.Add(args));
        DependencyProperty property = null!;
        Probe? savedChild = null;
        Exception? caughtStyleFailure = null;
        var coerce = true;
        metadata.CoerceValueCallback = (dependencyObject, candidate) =>
        {
            if (!coerce)
            {
                return candidate;
            }

            events.Add("coerce-first-read");
            try
            {
                _ = owner.GetValue(property);
            }
            catch (InvalidOperationException exception) when (ReferenceEquals(exception, styleFailure))
            {
                caughtStyleFailure = exception;
                events.Add("coerce-caught-style");
            }

            owner.ThrowOnNextStyleProbe = false;
            events.Add("coerce-retry-read");
            savedChild = (Probe)owner.GetValue(property);
            events.Add("coerce-saved-child");
            events.Add("coerce-reject");
            throw rejection;
        };
        property = DependencyProperty.RegisterAttached($"LazyStyleRetry{Guid.NewGuid():N}", typeof(Probe), typeof(FreezableFrozenCurrentBindingParityLazyStyleRetryTests), metadata);
        owner.TargetProperty = property;
        var replacement = new Probe();

        var failure = CaptureFailure(() => owner.SetValue(property, replacement));

        await Assert.That(failure).IsSameReferenceAs(rejection);
        await Assert.That(caughtStyleFailure).IsSameReferenceAs(styleFailure);
        await Assert.That(string.Join(",", events)).IsEqualTo(ExpectedCallbacks);
        await Assert.That(prototype.Creates).IsEqualTo(1);
        await Assert.That(savedChild).IsNotNull();
        await Assert.That(changes.Count).IsEqualTo(0);
        await AssertDefaultSource(owner, property);

        coerce = false;
        await AssertRecoveredDefaultLifecycle(owner, property, savedChild!, prototype, changes, replacement);
    }

    /// <summary>Creates the frozen prototype that arms the next style-provider failure when cloned.</summary>
    /// <param name="owner">The owner whose next style probe will fail.</param>
    /// <param name="events">The ordered callback log.</param>
    /// <returns>The frozen prototype.</returns>
    private static Probe CreatePrototype(Owner owner, List<string> events)
    {
        var prototype = new Probe
        {
            OnCreate = () =>
            {
                events.Add("prototype-create");
                owner.ThrowOnNextStyleProbe = true;
            },
        };
        prototype.Freeze();
        return prototype;
    }

    /// <summary>Checks the retried default's identity, promotion and eventual detachment.</summary>
    /// <param name="owner">The owner whose assignment was rejected.</param>
    /// <param name="property">The factory property.</param>
    /// <param name="savedChild">The exact child saved during the retry.</param>
    /// <param name="prototype">The prototype whose clone count is observed.</param>
    /// <param name="changes">The retained metadata notifications.</param>
    /// <param name="replacement">The replacement to accept after promotion.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertRecoveredDefaultLifecycle(
        Owner owner,
        DependencyProperty property,
        Probe savedChild,
        Probe prototype,
        List<DependencyPropertyChangedEventArgs> changes,
        Probe replacement)
    {
        var recovered = savedChild;
        await Assert.That(owner.GetValue(property)).IsSameReferenceAs(savedChild);
        await Assert.That(owner.GetValue(property)).IsSameReferenceAs(savedChild);
        await Assert.That(prototype.Creates).IsEqualTo(1);
        await Assert.That(recovered.IsFrozen).IsFalse();
        await AssertDefaultSource(owner, property);

        // A recovered default must acquire its ordinary promotion listener, and
        // replacing it must detach that listener rather than leave a stale winner.
        recovered.Value = ActiveMutation;
        await Assert.That(owner.ReadLocalValue(property)).IsSameReferenceAs(savedChild);
        await Assert.That(owner.ReadValueSource(property, out _)).IsEqualTo(BaseValueSourceInternal.Local);
        await Assert.That(changes.Count).IsEqualTo(1);
        owner.SetValue(property, replacement);
        var changesAfterReplacement = changes.Count;

        recovered.Value = RetiredMutation;

        await Assert.That(owner.GetValue(property)).IsSameReferenceAs(replacement);
        await Assert.That(owner.ReadLocalValue(property)).IsSameReferenceAs(replacement);
        await Assert.That(changes.Count).IsEqualTo(changesAfterReplacement);
        await Assert.That(prototype.Creates).IsEqualTo(1);
        await Assert.That(owner.HasCurrentValueModifier(property)).IsFalse();
        await Assert.That(owner.HasCoercedValueModifier(property)).IsFalse();
    }

    /// <summary>Inspects rollback without demanding a factory default through an effective-value getter.</summary>
    /// <param name="owner">The owner whose assignment failed.</param>
    /// <param name="property">The factory property.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertDefaultSource(Owner owner, DependencyProperty property)
    {
        await Assert.That(owner.ReadLocalValue(property)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(owner.ReadValueSource(property, out var flags)).IsEqualTo(BaseValueSourceInternal.Default);
        await Assert.That(flags).IsEqualTo(default((bool, bool, bool, bool)));
        await Assert.That(owner.HasCurrentValueModifier(property)).IsFalse();
        await Assert.That(owner.HasCoercedValueModifier(property)).IsFalse();
    }

    /// <summary>Captures the outer failure without using assertions inside callbacks.</summary>
    /// <param name="action">The rejected assignment.</param>
    /// <returns>The exact failure, if one was thrown.</returns>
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

    /// <summary>Provides an absent style value and a one-shot failure armed only by prototype creation.</summary>
    /// <param name="events">The ordered callback log.</param>
    /// <param name="failure">The exact style-provider failure.</param>
    private sealed class Owner(List<string> events, Exception failure) : DependencyObject
    {
        /// <summary>Gets or sets the isolated property whose style probes are observed.</summary>
        internal DependencyProperty? TargetProperty { get; set; }

        /// <summary>Gets or sets a value indicating whether the next matching probe throws.</summary>
        internal bool ThrowOnNextStyleProbe { get; set; }

        /// <inheritdoc/>
        protected override bool TryGetDefaultStyleValue(DependencyProperty dependencyProperty, out object? value)
        {
            value = null;
            if (!ReferenceEquals(dependencyProperty, TargetProperty))
            {
                return false;
            }

            if (ThrowOnNextStyleProbe)
            {
                ThrowOnNextStyleProbe = false;
                events.Add("style-throw");
                throw failure;
            }

            events.Add("style-empty");
            return false;
        }
    }

    /// <summary>Counts exact prototype clone attempts and supplies a mutable promotion probe.</summary>
    private sealed class Probe : Freezable
    {
        /// <summary>The scalar whose mutation promotes a cached default.</summary>
        private static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(Probe), new(0));

        /// <summary>Gets or sets the mutable child scalar.</summary>
        internal int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

        /// <summary>Gets the number of clones requested from this exact prototype.</summary>
        internal int Creates { get; private set; }

        /// <summary>Gets or sets the hook invoked during this exact prototype's creation.</summary>
        internal Action? OnCreate { get; set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore()
        {
            Creates++;
            OnCreate?.Invoke();
            return new Probe();
        }
    }
}
