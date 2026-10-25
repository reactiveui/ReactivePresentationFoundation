// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks preserved base origins and current-value request authority across real callbacks.</summary>
[NotInParallel]
public sealed class DependencyCurrentValueTests
{
    /// <summary>The original raw local assignment.</summary>
    private const int Original = 1;

    /// <summary>The pending current value.</summary>
    private const int Current = 2;

    /// <summary>The nested request rejected by validation.</summary>
    private const int Rejected = 3;

    /// <summary>The later accepted raw assignment.</summary>
    private const int Winner = 4;

    /// <summary>The hidden inherited value.</summary>
    private const int Inherited = 7;

    /// <summary>Stores this isolated fixture's optional validation callback.</summary>
    private static Func<object?, bool>? _validation;

    /// <summary>Current values do not replace original raw locals or turn default modifiers into locals.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrentValuePreservesRawLocalAndDefaultOrigins()
    {
        var local = new Owner();
        local.SetValue(Owner.ValueProperty, Original);
        local.SetCurrentValue(Owner.ValueProperty, Current);
        var fallback = new Owner();
        fallback.SetCurrentValue(Owner.ValueProperty, Current);
        var localState = (local.GetValue(Owner.ValueProperty), local.ReadLocalValue(Owner.ValueProperty));
        var fallbackState = (fallback.GetValue(Owner.ValueProperty), fallback.HasLocalValue(Owner.ValueProperty), fallback.GetLocalValueEnumerator().Count, fallback.Serialize());
        await Assert.That(localState).IsEqualTo(((object)Current, (object)Current));
        await Assert.That(local.CaptureRawSourceValues().Contains(Original)).IsTrue();
        await Assert.That(fallbackState).IsEqualTo(((object)Current, false, 1, true));
    }

    /// <summary>A caught nested validation rejection does not cancel the successfully validated outer setter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectedNestedValidationDoesNotCancelAdmittedOuterSetter()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Original);
        Exception? rejected = null;
        SetValidation(value =>
        {
            if (Equals(value, Current))
            {
                rejected = Capture(() => owner.SetCurrentValue(Owner.ValueProperty, Rejected));
            }
            else if (Equals(value, Rejected))
            {
                owner.SetValue(Owner.ValueProperty, Winner);
                return false;
            }

            return true;
        });
        try
        {
            owner.SetCurrentValue(Owner.ValueProperty, Current);
        }
        finally
        {
            SetValidation(null);
        }

        var values = (owner.GetValue(Owner.ValueProperty), owner.ReadLocalValue(Owner.ValueProperty));
        await Assert.That(rejected).IsTypeOf<ArgumentException>();
        await Assert.That(values).IsEqualTo(((object)Current, (object)Current));
        await Assert.That(owner.CaptureRawSourceValues().Contains(Winner)).IsTrue();
    }

    /// <summary>A rejected nested request with no accepted replacement leaves the valid outer request active.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectedNestedValidationWithoutMutationPreservesOuterRequest()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Original);
        Exception? rejected = null;
        SetValidation(value =>
        {
            if (Equals(value, Current))
            {
                rejected = Capture(() => owner.SetCurrentValue(Owner.ValueProperty, Rejected));
            }

            return !Equals(value, Rejected);
        });
        try
        {
            owner.SetCurrentValue(Owner.ValueProperty, Current);
        }
        finally
        {
            SetValidation(null);
        }

        await Assert.That(rejected).IsTypeOf<ArgumentException>();
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(Current);
        await Assert.That(owner.ReadLocalValue(Owner.ValueProperty)).IsEqualTo(Current);
    }

    /// <summary>Getter reentry supersedes a pending modifier before the older caller can activate it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetterReentryRejectsOlderCurrentValue()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Original);
        owner.Getting = () => owner.SetValue(Owner.ValueProperty, Winner);
        owner.SetCurrentValue(Owner.ValueProperty, Current);
        var values = (owner.GetValue(Owner.ValueProperty), owner.ReadLocalValue(Owner.ValueProperty));
        await Assert.That(values).IsEqualTo(((object)Winner, (object)Winner));
    }

    /// <summary>A setter admitted before coercion completes after its coercer accepts a nested assignment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoercionReentryCompletesAdmittedOuterCurrentValue()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Original);
        owner.Coercing = value =>
        {
            if (Equals(value, Current))
            {
                owner.SetValue(Owner.ValueProperty, Winner);
            }

            return value;
        };
        owner.SetCurrentValue(Owner.ValueProperty, Current);
        var values = (owner.GetValue(Owner.ValueProperty), owner.ReadLocalValue(Owner.ValueProperty));
        await Assert.That(values).IsEqualTo(((object)Current, (object)Current));
        await Assert.That(owner.CaptureRawSourceValues().Contains(Original)).IsTrue();
    }

    /// <summary>Hidden lower-layer writes during unresolved default-style lookup preserve the pending current modifier.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HiddenInheritedWriteDuringDefaultStyleLookupDoesNotRetireCurrentValue()
    {
        var owner = new Owner { DefaultStyle = Original };
        owner.FindingStyle = () => owner.AssignInherited(Inherited);
        owner.SetCurrentValue(Owner.ValueProperty, Current);
        var current = owner.GetValue(Owner.ValueProperty);
        var local = owner.HasLocalValue(Owner.ValueProperty);
        owner.AssignInherited(Inherited + 1);
        var hidden = owner.GetValue(Owner.ValueProperty);
        owner.AssignStyle(Winner);
        var replaced = owner.GetValue(Owner.ValueProperty);
        await Assert.That(current).IsEqualTo(Current);
        await Assert.That(local).IsFalse();
        await Assert.That(hidden).IsEqualTo(Current);
        await Assert.That(replaced).IsEqualTo(Winner);
    }

    /// <summary>A higher raw source admitted by a default-style callback rejects the older current request.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HigherWriteDuringDefaultStyleLookupWins()
    {
        var owner = new Owner { DefaultStyle = Original };
        owner.FindingStyle = () => owner.SetValue(Owner.ValueProperty, Winner);
        owner.SetCurrentValue(Owner.ValueProperty, Current);
        var values = (owner.GetValue(Owner.ValueProperty), owner.ReadLocalValue(Owner.ValueProperty));
        await Assert.That(values).IsEqualTo(((object)Winner, (object)Winner));
    }

    /// <summary>A later queued public request remains authoritative after validation rejects an earlier request.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LaterQueuedRequestWinsAfterRejectedReservation()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Original);
        Action? queued = null;
        SetValidation(value =>
        {
            if (!Equals(value, Rejected))
            {
                return true;
            }

            owner.SetValue(Owner.ValueProperty, Winner);
            queued = () => owner.SetCurrentValue(Owner.ValueProperty, Current);
            return false;
        });
        Exception? failure;
        try
        {
            failure = Capture(() => owner.SetCurrentValue(Owner.ValueProperty, Rejected));
        }
        finally
        {
            SetValidation(null);
        }

        queued!();
        await Assert.That(failure).IsTypeOf<ArgumentException>();
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(Current);
        await Assert.That(owner.ReadLocalValue(Owner.ValueProperty)).IsEqualTo(Current);
    }

    /// <summary>Captures the first synchronous operation failure.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The original error or null.</returns>
    private static Exception? Capture(Action action)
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

    /// <summary>Installs only this isolated fixture's owner-thread validation hook.</summary>
    /// <param name="callback">The callback, or null to release it.</param>
    private static void SetValidation(Func<object?, bool>? callback) => _validation = callback;

    /// <summary>Provides callback-bearing property sources and inherited/style layers.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>Identifies the fixture's integer value and its real validation/coercion hooks.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value",
            typeof(int),
            typeof(Owner),
            new(0, null, static (owner, value) => ((Owner)owner).Coercing?.Invoke(value) ?? value),
            static value => _validation?.Invoke(value) != false);

        /// <summary>Gets or sets one-shot getter reentry.</summary>
        public Action? Getting { get; set; }

        /// <summary>Gets or sets value coercion.</summary>
        public Func<object?, object?>? Coercing { get; set; }

        /// <summary>Gets or sets the default style candidate.</summary>
        public object? DefaultStyle { get; set; }

        /// <summary>Gets or sets one-shot style-source reentry.</summary>
        public Action? FindingStyle { get; set; }

        /// <summary>Assigns the hidden inherited layer.</summary>
        /// <param name="value">The inherited value.</param>
        public void AssignInherited(int value) => SetInheritedValue(ValueProperty, value);

        /// <summary>Assigns an explicit style layer above default styles.</summary>
        /// <param name="value">The style value.</param>
        public void AssignStyle(int value) => SetStyleValue(ValueProperty, value);

        /// <summary>Queries the canonical serialization hook.</summary>
        /// <returns>Whether an actual local origin exists.</returns>
        public bool Serialize() => ShouldSerializeProperty(ValueProperty);

        /// <inheritdoc/>
        protected override object? GetValueCore(DependencyProperty dp)
        {
            var action = Getting;
            Getting = null;
            action?.Invoke();
            return base.GetValueCore(dp);
        }

        /// <inheritdoc/>
        protected override bool TryGetDefaultStyleValue(DependencyProperty dependencyProperty, out object? value)
        {
            var action = FindingStyle;
            FindingStyle = null;
            action?.Invoke();
            value = DefaultStyle;
            return value is not null;
        }
    }
}
