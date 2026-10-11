// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises the optional RPF extension hooks behind canonical nonvirtual property calls.</summary>
[NotInParallel]
public sealed class DependencyObjectCoreHookTests
{
    /// <summary>The initial actual local value.</summary>
    private const int Local = 31;

    /// <summary>The expression-preserving current value.</summary>
    private const int Current = 47;

    /// <summary>The bounded foreign-thread join.</summary>
    private const int JoinSeconds = 5;

    /// <summary>Confirms public calls still perform real reads and mutations through all four hooks.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task PublicCallsReachOptionalCoresAndPreserveRawLocal()
    {
        var owner = new Owner();
        DependencyObject target = owner;
        target.SetValue(Owner.ValueProperty, Local);
        var assigned = target.GetValue(Owner.ValueProperty);
        target.SetCurrentValue(Owner.ValueProperty, Current);
        var effective = target.GetValue(Owner.ValueProperty);
        var raw = target.ReadLocalValue(Owner.ValueProperty);
        target.ClearValue(Owner.ValueProperty);
        var cleared = target.GetValue(Owner.ValueProperty);
        await Assert.That(assigned).IsEqualTo(Local);
        await Assert.That(effective).IsEqualTo(Current);
        await Assert.That(raw).IsEqualTo(Current);
        await Assert.That(cleared).IsEqualTo(0);
        await Assert.That(owner.Writes).IsEqualTo(1);
        await Assert.That(owner.CurrentWrites).IsEqualTo(1);
        await Assert.That(owner.Clears).IsEqualTo(1);
        await Assert.That(owner.Reads > 0).IsTrue();
    }

    /// <summary>Confirms explicit base-core and authorized-key paths do not redispatch ordinary writes.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task BaseAndKeyWritesBypassOrdinaryWriteCore()
    {
        var owner = new Owner();
        owner.AssignThroughBaseCore(Local);
        var ordinary = owner.GetValue(Owner.ValueProperty);
        owner.SetValue(Owner.ReadOnlyKey, Current);
        var authorized = owner.GetValue(Owner.ReadOnlyKey.DependencyProperty);
        owner.ClearValue(Owner.ReadOnlyKey);
        var cleared = owner.GetValue(Owner.ReadOnlyKey.DependencyProperty);
        await Assert.That(ordinary).IsEqualTo(Local);
        await Assert.That(authorized).IsEqualTo(Current);
        await Assert.That(cleared).IsEqualTo(0);
        await Assert.That(owner.Writes).IsEqualTo(0);
        await Assert.That(owner.Clears).IsEqualTo(0);
    }

    /// <summary>Preserves the original null-before-access order without adding a public-wrapper guard.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task ForeignNullReadStillReachesCoreBeforeBaseValidation()
    {
        var owner = new Owner();
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                _ = owner.GetValue(null);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        var joined = thread.Join(TimeSpan.FromSeconds(JoinSeconds));
        await Assert.That(joined).IsTrue();
        await Assert.That(failure is ArgumentNullException { ParamName: "dp" }).IsTrue();
        await Assert.That(owner.Reads).IsEqualTo(1);
    }

    /// <summary>Confirms inherited Freezable specialization remains behind the nonvirtual entry point.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task FrozenAndClonedReadsRetainTheirExistingRules()
    {
        Freezable target = new SampleFreezable();
        target.SetValue(Owner.ValueProperty, Local);
        target.SetCurrentValue(Owner.ValueProperty, Current);
        var clone = target.CloneCurrentValue();
        target.Freeze();
        object? read = null;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                read = target.GetValue(Owner.ValueProperty);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        var joined = thread.Join(TimeSpan.FromSeconds(JoinSeconds));
        await Assert.That(joined).IsTrue();
        await Assert.That(failure is null).IsTrue();
        await Assert.That(read).IsEqualTo(Current);
        await Assert.That(clone.GetValue(Owner.ValueProperty)).IsEqualTo(Current);
        await Assert.That(target.IsFrozen).IsTrue();
    }

    /// <summary>Records actual optional-core entry while delegating all property semantics to the base implementation.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>Identifies an ordinary mutable property.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("CoreHookValue", typeof(int), typeof(DependencyObject), new(0));

        /// <summary>Authorizes the independent read-only property.</summary>
        public static readonly DependencyPropertyKey ReadOnlyKey = DependencyProperty.RegisterReadOnly("CoreHookReadOnly", typeof(int), typeof(Owner), new(0));

        /// <summary>Gets the actual read entries.</summary>
        public int Reads { get; private set; }

        /// <summary>Gets the ordinary write entries.</summary>
        public int Writes { get; private set; }

        /// <summary>Gets the ordinary clear entries.</summary>
        public int Clears { get; private set; }

        /// <summary>Gets the current-value entries.</summary>
        public int CurrentWrites { get; private set; }

        /// <summary>Exercises the same direct-base bypass used by framework resource and style paths.</summary>
        /// <param name="value">The actual local value.</param>
        public void AssignThroughBaseCore(int value) => base.SetValueCore(ValueProperty, value);

        /// <inheritdoc/>
        protected override object? GetValueCore(DependencyProperty dp)
        {
            Reads++;
            return base.GetValueCore(dp);
        }

        /// <inheritdoc/>
        protected override void SetValueCore(DependencyProperty dp, object? value)
        {
            Writes++;
            base.SetValueCore(dp, value);
        }

        /// <inheritdoc/>
        protected override void ClearValueCore(DependencyProperty dp)
        {
            Clears++;
            base.ClearValueCore(dp);
        }

        /// <inheritdoc/>
        protected override void SetCurrentValueCore(DependencyProperty dp, object? value)
        {
            CurrentWrites++;
            base.SetCurrentValueCore(dp, value);
        }
    }

    /// <summary>Provides genuine inherited clone and freeze behavior without replacing the property getter.</summary>
    private sealed class SampleFreezable : Freezable
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new SampleFreezable();
    }
}
