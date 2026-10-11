// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Retains accepted independent coercion without evaluating property callbacks during inspection.</summary>
public sealed class AcceptedCoercionSourceTests
{
    /// <summary>The ordinary raw source input.</summary>
    private const int Input = 7;

    /// <summary>The distinct coerced result.</summary>
    private const int Coerced = 8;

    /// <summary>Identifies the protected style producer.</summary>
    private const string StyleLayer = "style";

    /// <summary>Independent layer publications retain coercion even without a current envelope.</summary>
    /// <param name="layer">The actual raw producer.</param>
    /// <returns>The asynchronous source and value assertions.</returns>
    [Test]
    [Arguments(StyleLayer)]
    [Arguments("trigger")]
    [Arguments("inherited")]
    public async Task IndependentCoercionIsRetainedUntilIdentityRecoercion(string layer)
    {
        var owner = new Owner { Transform = true };
        owner.Publish(layer, Input);
        var constrained = owner.HasCoercedValueModifier(Owner.ValueProperty);
        var current = owner.HasCurrentValueModifier(Owner.ValueProperty);
        var value = owner.Value;
        owner.Transform = false;
        owner.CoerceValue(Owner.ValueProperty);
        var unconstrained = owner.HasCoercedValueModifier(Owner.ValueProperty);
        var restored = owner.Value;

        await Assert.That(constrained).IsTrue();
        await Assert.That(current).IsFalse();
        await Assert.That(value).IsEqualTo(Coerced);
        await Assert.That(unconstrained).IsFalse();
        await Assert.That(restored).IsEqualTo(Input);
    }

    /// <summary>Actual initialization records coercion without manufacturing a local or current assignment.</summary>
    /// <returns>The asynchronous accepted-state assertions.</returns>
    [Test]
    public async Task InitializationRetainsCoercionWithoutCreatingLocalValue()
    {
        var owner = new Owner { Transform = true };
        _ = owner.ObserveChanges(Owner.ValueProperty);
        var constrained = owner.HasCoercedValueModifier(Owner.ValueProperty);
        var current = owner.HasCurrentValueModifier(Owner.ValueProperty);
        var local = owner.ReadLocalValue(Owner.ValueProperty);
        var entries = owner.GetLocalValueEnumerator().Count;
        var value = owner.Value;

        await Assert.That(constrained).IsTrue();
        await Assert.That(current).IsFalse();
        await Assert.That(local).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(entries).IsEqualTo(0);
        await Assert.That(value).IsEqualTo(1);
    }

    /// <summary>Inspection reads accepted metadata rather than calling the getter or coercer again.</summary>
    /// <returns>The asynchronous callback counter assertions.</returns>
    [Test]
    public async Task CoercionInspectionDoesNotEvaluateCallbacks()
    {
        var owner = new Owner { Transform = true };
        owner.Publish(StyleLayer, Input);
        var getters = owner.GetterCalls;
        var coercers = owner.CoerceCalls;
        owner.RejectRead = true;
        var constrained = owner.HasCoercedValueModifier(Owner.ValueProperty);
        var finalGetters = owner.GetterCalls;
        var finalCoercers = owner.CoerceCalls;

        await Assert.That(constrained).IsTrue();
        await Assert.That(finalGetters).IsEqualTo(getters);
        await Assert.That(finalCoercers).IsEqualTo(coercers);
    }

    /// <summary>A rejected preparation retains the previously accepted metadata state.</summary>
    /// <returns>The asynchronous exception and accepted-value assertions.</returns>
    [Test]
    public async Task RejectedPreparationPreservesAcceptedCoercion()
    {
        var owner = new Owner { Transform = true };
        owner.Publish(StyleLayer, Input);
        owner.RejectRead = true;
        await Assert.That(() => owner.CoerceValue(Owner.ValueProperty)).Throws<InvalidOperationException>();
        var constrained = owner.HasCoercedValueModifier(Owner.ValueProperty);
        owner.RejectRead = false;

        await Assert.That(constrained).IsTrue();
        await Assert.That(owner.Value).IsEqualTo(Coerced);
    }

    /// <summary>Postacceptance notification failure retains the new metadata state in either direction.</summary>
    /// <param name="transform">Whether the replacement is constrained.</param>
    /// <returns>The asynchronous exception and accepted-state assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ThrowingNotificationRetainsAcceptedCoercion(bool transform)
    {
        var owner = new Owner { Transform = !transform };
        owner.Publish(StyleLayer, Input);
        owner.Transform = transform;
        owner.ThrowChanged = true;
        await Assert.That(() => owner.CoerceValue(Owner.ValueProperty)).Throws<InvalidOperationException>();

        await Assert.That(owner.HasCoercedValueModifier(Owner.ValueProperty)).IsEqualTo(transform);
        await Assert.That(owner.CoercedInNotification).IsEqualTo(transform);
        await Assert.That(owner.Value).IsEqualTo(transform ? Coerced : Input);
    }

    /// <summary>A nested accepted write owns the final metadata state after outer notification returns.</summary>
    /// <returns>The asynchronous callback and final-state assertions.</returns>
    [Test]
    public async Task NestedNotificationKeepsNewerAcceptedCoercion()
    {
        var owner = new Owner { Transform = true, NestChanged = true };
        owner.Publish(StyleLayer, Input);

        await Assert.That(owner.HasCoercedValueModifier(Owner.ValueProperty)).IsFalse();
        await Assert.That(owner.CoercedInNotification).IsFalse();
        await Assert.That(owner.Value).IsEqualTo(Input);
    }

    /// <summary>UnsetValue retains the old effective value while recording the actual constraint.</summary>
    /// <param name="layer">The actual independent producer.</param>
    /// <returns>The asynchronous retained-value and coercion assertions.</returns>
    [Test]
    [Arguments(StyleLayer)]
    [Arguments("trigger")]
    [Arguments("inherited")]
    public async Task UnsetCoercionRetainsPreviousEffectiveValue(string layer)
    {
        var owner = new Owner();
        owner.Publish(layer, Input);
        owner.ReturnUnset = true;
        owner.CoerceValue(Owner.ValueProperty);
        var constrained = owner.HasCoercedValueModifier(Owner.ValueProperty);
        var retained = owner.Value;
        owner.ReturnUnset = false;
        owner.CoerceValue(Owner.ValueProperty);

        await Assert.That(constrained).IsTrue();
        await Assert.That(retained).IsEqualTo(Input);
        await Assert.That(owner.HasCoercedValueModifier(Owner.ValueProperty)).IsFalse();
        await Assert.That(owner.Value).IsEqualTo(Input);
    }

    /// <summary>An independently accepted raw change survives while UnsetValue retains the previous effective value.</summary>
    /// <param name="layer">The actual independent producer.</param>
    /// <returns>The asynchronous effective and subsequent raw-value assertions.</returns>
    [Test]
    [Arguments(StyleLayer)]
    [Arguments("trigger")]
    [Arguments("inherited")]
    public async Task UnsetLayerChangeRetainsEffectiveValueAndNewRawInput(string layer)
    {
        var owner = new Owner();
        owner.Publish(layer, Input);
        owner.ReturnUnset = true;
        owner.Publish(layer, Coerced);
        var constrained = owner.HasCoercedValueModifier(Owner.ValueProperty);
        var retained = owner.Value;
        owner.ReturnUnset = false;
        owner.CoerceValue(Owner.ValueProperty);

        await Assert.That(constrained).IsTrue();
        await Assert.That(retained).IsEqualTo(Input);
        await Assert.That(owner.HasCoercedValueModifier(Owner.ValueProperty)).IsFalse();
        await Assert.That(owner.Value).IsEqualTo(Coerced);
    }

    /// <summary>Exposes actual independent layers and metadata callbacks.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>Identifies the instrumented integer.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value),
            typeof(int),
            typeof(Owner),
            new(0, Changed, Coerce));

        /// <summary>Gets the accepted value.</summary>
        internal int Value => (int)GetValue(ValueProperty);

        /// <summary>Gets or sets whether metadata changes the candidate.</summary>
        internal bool Transform { get; set; }

        /// <summary>Gets or sets whether any value callback must fail.</summary>
        internal bool RejectRead { get; set; }

        /// <summary>Gets or sets whether metadata rejects its input with UnsetValue.</summary>
        internal bool ReturnUnset { get; set; }

        /// <summary>Gets or sets whether an accepted change throws during notification.</summary>
        internal bool ThrowChanged { get; set; }

        /// <summary>Gets or sets whether notification performs one newer identity recoercion.</summary>
        internal bool NestChanged { get; set; }

        /// <summary>Gets the constraint visible inside the latest actual notification.</summary>
        internal bool CoercedInNotification { get; private set; }

        /// <summary>Gets the getter count.</summary>
        internal int GetterCalls { get; private set; }

        /// <summary>Gets the metadata count.</summary>
        internal int CoerceCalls { get; private set; }

        /// <summary>Publishes one actual protected raw layer.</summary>
        /// <param name="layer">The producer.</param>
        /// <param name="value">The raw input.</param>
        internal void Publish(string layer, int value)
        {
            if (layer == StyleLayer)
            {
                SetStyleValue(ValueProperty, value);
            }
            else if (layer == "trigger")
            {
                SetStyleTriggerValue(ValueProperty, value);
            }
            else if (layer == "inherited")
            {
                SetInheritedValue(ValueProperty, value);
            }
            else
            {
                throw new ArgumentException("Unknown layer.", nameof(layer));
            }
        }

        /// <inheritdoc/>
        protected override object GetValueCore(DependencyProperty dp)
        {
            GetterCalls++;
            return RejectRead ? throw new InvalidOperationException("getter") : base.GetValueCore(dp);
        }

        /// <summary>Counts and optionally transforms metadata input.</summary>
        /// <param name="owner">The actual target.</param>
        /// <param name="value">The raw input.</param>
        /// <returns>The prepared value.</returns>
        private static object Coerce(DependencyObject owner, object value)
        {
            var target = (Owner)owner;
            target.CoerceCalls++;
            if (target.RejectRead)
            {
                throw new InvalidOperationException("coercer");
            }

            if (target.ReturnUnset)
            {
                return DependencyProperty.UnsetValue;
            }

            return target.Transform ? (int)value + 1 : value;
        }

        /// <summary>Inspects accepted state before optionally nesting or throwing.</summary>
        /// <param name="owner">The actual accepted target.</param>
        /// <param name="change">The accepted change.</param>
        private static void Changed(DependencyObject owner, DependencyPropertyChangedEventArgs change)
        {
            var target = (Owner)owner;
            target.CoercedInNotification = target.HasCoercedValueModifier(change.Property);
            if (target.NestChanged)
            {
                target.NestChanged = false;
                target.Transform = false;
                target.CoerceValue(change.Property);
            }

            if (!target.ThrowChanged)
            {
                return;
            }

            throw new InvalidOperationException("changed");
        }
    }
}
