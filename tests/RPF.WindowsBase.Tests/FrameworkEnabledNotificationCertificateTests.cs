// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using RPF.Core;

namespace RPF.WindowsBase.Tests;

/// <summary>Discriminates actual accepted metadata delivery independently of live source authority.</summary>
[NotInParallel]
public sealed class FrameworkEnabledNotificationCertificateTests
{
    /// <summary>Retains historical metadata identity after equal reactive acceptance retires its continuation.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task ReactiveEqualAcceptanceKeepsExactHistoricalCertificateButExpiresContinuation()
    {
        var owner = new CertificateOwner();
        owner.SetValue(CertificateOwner.ValueProperty, true);
        owner.ForceFalse = true;
        List<string> trace = [];
        using var observer = owner.ObserveChanges(CertificateOwner.ValueProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(change =>
        {
            trace.Add($"observer:{owner.IsDelivery!()}");
            owner.SetValue(CertificateOwner.ValueProperty, false);
        }));
        owner.Callback = () => trace.Add($"metadata:{owner.IsDelivery!()}:{owner.CanContinue!()}");
        var before = true;
        var accepted = owner.TryCoerceFrameworkValue(CertificateOwner.ValueProperty, static () => true, (continuation, delivery) =>
        {
            owner.CanContinue = continuation;
            owner.IsDelivery = delivery;
            before = delivery();
        });
        var after = owner.IsDelivery!();
        var atEnd = owner.DeliveryAtEnd;
        var local = (bool)owner.ReadLocalValue(CertificateOwner.ValueProperty)!;
        var actual = string.Join(",", trace);
        await Assert.That(before).IsFalse();
        await Assert.That(actual).IsEqualTo("observer:False,metadata:True:False");
        await Assert.That(atEnd).IsFalse();
        await Assert.That(after).IsFalse();
        await Assert.That(accepted).IsFalse();
        await Assert.That(local).IsFalse();
    }

    /// <summary>Distinguishes a nested public effective notification from historical forced metadata.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task ReactiveNestedEffectiveDeliveryDoesNotMatchOlderAcceptedCertificate()
    {
        var owner = new CertificateOwner();
        owner.SetValue(CertificateOwner.ValueProperty, true);
        owner.ForceFalse = true;
        List<string> trace = [];
        var nested = false;
        using var observer = owner.ObserveChanges(CertificateOwner.ValueProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(change =>
        {
            if (change.NewValue is not false || nested)
            {
                return;
            }

            nested = true;
            owner.ForceFalse = false;
            owner.SetValue(CertificateOwner.ValueProperty, true);
        }));
        owner.Callback = () => trace.Add($"metadata:{owner.IsDelivery!()}:{owner.CanContinue!()}");
        var accepted = owner.TryCoerceFrameworkValue(CertificateOwner.ValueProperty, static () => true, (continuation, delivery) =>
        {
            owner.CanContinue = continuation;
            owner.IsDelivery = delivery;
        });
        var after = owner.IsDelivery!();
        var actual = string.Join(",", trace);
        var stored = (bool)owner.GetValue(CertificateOwner.ValueProperty)!;
        await Assert.That(actual).IsEqualTo("metadata:False:False,metadata:True:False");
        await Assert.That(accepted).IsFalse();
        await Assert.That(after).IsFalse();
        await Assert.That(stored).IsTrue();
    }

    /// <summary>Rejects a public metadata delivery before the forced attempt accepts storage.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task NestedBeforeAcceptancePublicDeliveryDoesNotClaimForcedCertificate()
    {
        var owner = new CertificateOwner();
        owner.SetValue(CertificateOwner.ValueProperty, true);
        owner.ForceFalse = true;
        List<bool> matches = [];
        owner.Callback = () => matches.Add(owner.IsDelivery!());
        var ran = false;
        owner.Evaluating = () =>
        {
            if (ran)
            {
                return;
            }

            ran = true;
            owner.SetValue(CertificateOwner.ValueProperty, false);
        };
        var accepted = owner.TryCoerceFrameworkValue(CertificateOwner.ValueProperty, static () => true, (continuation, delivery) =>
        {
            owner.CanContinue = continuation;
            owner.IsDelivery = delivery;
        });
        var actual = string.Join(",", matches);
        var after = owner.IsDelivery!();
        await Assert.That(actual).IsEqualTo("False");
        await Assert.That(accepted).IsFalse();
        await Assert.That(after).IsFalse();
    }

    /// <summary>Restores the outer delivery after nested metadata throws and expires both queries.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task ThrowingNestedMetadataRestoresOuterExactDeliveryAndUnwindsBothQueries()
    {
        var owner = new CertificateOwner();
        owner.SetValue(CertificateOwner.ValueProperty, true);
        owner.ForceFalse = true;
        var nested = false;
        var expected = new InvalidOperationException("nested metadata");
        Exception? caught = null;
        var restored = false;
        owner.Callback = () =>
        {
            if (nested)
            {
                throw expected;
            }

            nested = true;
            owner.ForceFalse = false;
            caught = Capture(() => owner.SetValue(CertificateOwner.ValueProperty, true));
            restored = owner.IsDelivery!();
        };
        var accepted = owner.TryCoerceFrameworkValue(CertificateOwner.ValueProperty, static () => true, (continuation, delivery) =>
        {
            owner.CanContinue = continuation;
            owner.IsDelivery = delivery;
        });
        var after = owner.IsDelivery!();
        var continuationAfter = owner.CanContinue!();
        await Assert.That(caught).IsSameReferenceAs(expected);
        await Assert.That(restored).IsTrue();
        await Assert.That(accepted).IsFalse();
        await Assert.That(after).IsFalse();
        await Assert.That(continuationAfter).IsFalse();
    }

    /// <summary>Captures the exact exception from the supplied synchronous operation.</summary>
    /// <param name="action">The operation to invoke.</param>
    /// <returns>The original exception, or null.</returns>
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

    /// <summary>Exercises real storage observers, metadata delivery and completion.</summary>
    private sealed class CertificateOwner : DependencyObject
    {
        /// <summary>Identifies the real Boolean target used for delivery classification.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value",
            typeof(bool),
            typeof(CertificateOwner),
            new(
                true,
                static (owner, _) => ((CertificateOwner)owner).Callback?.Invoke(),
                static (owner, value) => value is true && !((CertificateOwner)owner).ForceFalse));

        /// <summary>Gets or sets whether coercion constrains the effective value to false.</summary>
        public bool ForceFalse { get; set; }

        /// <summary>Gets or sets the exact accepted metadata classification query.</summary>
        public Func<bool>? IsDelivery { get; set; }

        /// <summary>Gets or sets the expiring continuation query.</summary>
        public Func<bool>? CanContinue { get; set; }

        /// <summary>Gets or sets the callback invoked during actual metadata delivery.</summary>
        public Action? Callback { get; set; }

        /// <summary>Gets or sets the callback invoked before effective value acceptance.</summary>
        public Action? Evaluating { get; set; }

        /// <summary>Gets whether completion was classified as metadata delivery.</summary>
        public bool DeliveryAtEnd { get; private set; }

        /// <inheritdoc/>
        protected override object? EvaluateEffectiveValue(DependencyProperty dependencyProperty, object? baseValue)
        {
            if (ReferenceEquals(dependencyProperty, ValueProperty))
            {
                Evaluating?.Invoke();
            }

            return base.EvaluateEffectiveValue(dependencyProperty, baseValue);
        }

        /// <inheritdoc/>
        protected override void EndPropertyChange(DependencyPropertyChangedEventArgs args, object? state)
        {
            if (ReferenceEquals(args.Property, ValueProperty))
            {
                DeliveryAtEnd = IsDelivery?.Invoke() == true;
            }

            base.EndPropertyChange(args, state);
        }
    }

    /// <summary>Forwards actual synchronous storage notifications to a test callback.</summary>
    /// <typeparam name="T">The observed value.</typeparam>
    /// <param name="next">The callback invoked for each actual notification.</param>
    private sealed class Observer<T>(Action<T> next) : IObserver<T>
    {
        /// <inheritdoc/>
        public void OnCompleted()
        {
        }

        /// <inheritdoc/>
        public void OnError(Exception error) => throw error;

        /// <inheritdoc/>
        public void OnNext(T value) => next(value);
    }
}
