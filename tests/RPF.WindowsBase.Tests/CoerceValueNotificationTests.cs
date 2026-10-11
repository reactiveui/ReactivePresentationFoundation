// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Tests that <see cref="DependencyObject.CoerceValue"/> raises the property changed callback with the coerced effective value.</summary>
public sealed class CoerceValueNotificationTests
{
    /// <summary>The raw value stored by the tests.</summary>
    private const int Raw = 5;

    /// <summary>The value the coerce callback returns once enabled.</summary>
    private const int Coerced = 9;

    /// <summary>A coerce callback that changes the effective value raises one notification with the old and the new effective value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoerceChangingTheValueRaisesOneNotification()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Raw);
        owner.Changes.Clear();

        owner.CoerceTo = Coerced;
        owner.CoerceValue(Owner.ValueProperty);

        await Assert.That(owner.Changes.Count).IsEqualTo(1);
        await Assert.That(owner.Changes[0].OldValue).IsEqualTo(Raw);
        await Assert.That(owner.Changes[0].NewValue).IsEqualTo(Coerced);
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(Coerced);
    }

    /// <summary>A coerce callback that returns the same effective value raises no notification.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoerceReturningTheSameValueRaisesNothing()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Raw);
        owner.Changes.Clear();

        owner.CoerceValue(Owner.ValueProperty);

        await Assert.That(owner.Changes.Count).IsEqualTo(0);
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(Raw);
    }

    /// <summary>A coerce callback that returns <see cref="DependencyProperty.UnsetValue"/> keeps the old value and raises nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoerceReturningUnsetKeepsTheOldValue()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Raw);
        owner.Changes.Clear();

        owner.ReturnUnset = true;
        owner.CoerceValue(Owner.ValueProperty);

        await Assert.That(owner.Changes.Count).IsEqualTo(0);
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(Raw);
    }

    /// <summary>A coerce that changes the value back to the raw value notifies again with the coerced value as the old value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoerceChangingBackNotifiesFromTheCoercedValue()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Raw);
        owner.CoerceTo = Coerced;
        owner.CoerceValue(Owner.ValueProperty);
        owner.Changes.Clear();

        owner.CoerceTo = null;
        owner.CoerceValue(Owner.ValueProperty);

        await Assert.That(owner.Changes.Count).IsEqualTo(1);
        await Assert.That(owner.Changes[0].OldValue).IsEqualTo(Coerced);
        await Assert.That(owner.Changes[0].NewValue).IsEqualTo(Raw);
    }

    /// <summary>A coerce inside the changed callback that keeps the value does not take away the notification of the change that is being delivered.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoerceInsideTheChangedCallbackKeepsTheNotification()
    {
        var owner = new Owner { CoerceInCallback = true };

        owner.SetValue(Owner.ValueProperty, Raw);

        await Assert.That(owner.Changes.Count).IsEqualTo(1);
        await Assert.That(owner.Changes[0].OldValue).IsEqualTo(0);
        await Assert.That(owner.Changes[0].NewValue).IsEqualTo(Raw);
        await Assert.That(owner.Notifications).IsEqualTo(1);
    }

    /// <summary>A coerce that changes the value inside the changed callback notifies the object with the final effective value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoerceChangingTheValueInsideTheChangedCallbackNotifiesTheFinalValue()
    {
        var owner = new Owner { CoerceInCallback = true };
        owner.SetValue(Owner.ValueProperty, Raw);
        owner.CoerceTo = Coerced;
        owner.Changes.Clear();
        owner.Notifications = 0;

        owner.CoerceValue(Owner.ValueProperty);

        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(Coerced);
        await Assert.That(owner.Changes.Count).IsEqualTo(1);
        await Assert.That(owner.Changes[0].NewValue).IsEqualTo(Coerced);
        await Assert.That(owner.Notifications).IsEqualTo(1);
    }

    /// <summary>An object with a coercing property that records its change notifications.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>The coercing property.</summary>
        public static readonly DependencyProperty ValueProperty =
            DependencyProperty.Register(nameof(Value), typeof(int), typeof(Owner), new(0, OnValueChanged, CoerceValueCore));

        /// <summary>Gets the recorded notifications.</summary>
        public List<DependencyPropertyChangedEventArgs> Changes { get; } = [];

        /// <summary>Gets or sets the value the coerce callback answers, or null to keep the input.</summary>
        public int? CoerceTo { get; set; }

        /// <summary>Gets or sets a value indicating whether the changed callback coerces the property again.</summary>
        public bool CoerceInCallback { get; set; }

        /// <summary>Gets or sets how often <see cref="OnPropertyChanged"/> saw the property change.</summary>
        public int Notifications { get; set; }

        /// <summary>Gets or sets a value indicating whether the coerce callback answers the unset value.</summary>
        public bool ReturnUnset { get; set; }

        /// <summary>Gets or sets the value.</summary>
        public int Value
        {
            get => (int)GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            Notifications += e.Property == ValueProperty ? 1 : 0;
        }

        /// <summary>Coerces the value.</summary>
        /// <param name="d">The owner.</param>
        /// <param name="baseValue">The base value.</param>
        /// <returns>The coerced value.</returns>
        private static object CoerceValueCore(DependencyObject d, object baseValue)
        {
            var owner = (Owner)d;
            return owner.ReturnUnset ? DependencyProperty.UnsetValue : owner.CoerceTo ?? baseValue;
        }

        /// <summary>Coerces the property again.</summary>
        /// <param name="d">The owner.</param>
        /// <returns>Zero.</returns>
        private static int Recoerce(DependencyObject d)
        {
            d.CoerceValue(ValueProperty);
            return 0;
        }

        /// <summary>Records a change.</summary>
        /// <param name="d">The owner.</param>
        /// <param name="e">The change.</param>
        private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var owner = (Owner)d;
            owner.Changes.Add(e);
            _ = owner.CoerceInCallback ? Recoerce(d) : 0;
        }
    }
}
