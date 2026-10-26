// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Data;

namespace RPF.WindowsBase.Tests;

/// <summary>Inspects accepted local provenance without resolving property values.</summary>
public sealed class AcceptedLocalValueSourceTests
{
    /// <summary>The accepted raw local input.</summary>
    private const int LocalInput = 2;

    /// <summary>The distinct current input.</summary>
    private const int CurrentInput = 3;

    /// <summary>The rejected proposed replacement.</summary>
    private const int RejectedInput = 4;

    /// <summary>Absent and independent lower entries remain explicitly unclassified.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingLocalEntryDoesNotEvaluateDefaultOrLowerLayers()
    {
        var owner = new Owner();
        var absent = owner.TryReadAcceptedLocalValueSource(Owner.ValueProperty, out var flags);
        var absentGetters = owner.GetterCalls;
        owner.PublishStyle();
        var calls = owner.CoerceCalls;
        var getters = owner.GetterCalls;
        owner.Reject = true;
        var lower = owner.TryReadAcceptedLocalValueSource(Owner.ValueProperty, out var lowerFlags);

        await Assert.That(absent).IsFalse();
        await Assert.That(flags).IsEqualTo(default((bool, bool, bool, bool)));
        await Assert.That(lower).IsFalse();
        await Assert.That(lowerFlags).IsEqualTo(default((bool, bool, bool, bool)));
        await Assert.That(owner.CoerceCalls).IsEqualTo(calls);
        await Assert.That(absentGetters).IsEqualTo(0);
        await Assert.That(owner.GetterCalls).IsEqualTo(getters);
    }

    /// <summary>Initial binding inspection reads accepted expression ownership without reentering its source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BindingGetterSeesPendingAcceptedExpression()
    {
        var owner = new Owner();
        var source = new BindingSource(owner);
        _ = BindingOperations.SetBinding(owner, Owner.ValueProperty, new Binding(nameof(BindingSource.Value)) { Source = source });
        var calls = source.Calls;
        var accepted = owner.TryReadAcceptedLocalValueSource(Owner.ValueProperty, out var flags);

        await Assert.That(source.SawPendingExpression).IsTrue();
        await Assert.That(source.SawPendingCurrent).IsFalse();
        await Assert.That(accepted).IsTrue();
        await Assert.That(flags.IsExpression).IsTrue();
        await Assert.That(source.Calls).IsEqualTo(calls);
        owner.SetValue(Owner.ValueProperty, LocalInput);
        var replaced = owner.TryReadAcceptedLocalValueSource(Owner.ValueProperty, out var replacement);
        await Assert.That(replaced).IsTrue();
        await Assert.That(replacement.IsExpression).IsFalse();
    }

    /// <summary>Equal transfers certify expression ownership while clearing retires it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualBindingTransferAndClearReplaceCertificate()
    {
        var owner = new Owner();
        var expression = BindingOperations.SetBinding(owner, Owner.ValueProperty, new Binding(nameof(BindingSource.Value)) { Source = new BindingSource(owner) });
        expression.UpdateTarget();
        var accepted = owner.TryReadAcceptedLocalValueSource(Owner.ValueProperty, out var flags);
        BindingOperations.ClearBinding(owner, Owner.ValueProperty);
        var cleared = owner.TryReadAcceptedLocalValueSource(Owner.ValueProperty, out _);

        await Assert.That(accepted).IsTrue();
        await Assert.That(flags.IsExpression).IsTrue();
        await Assert.That(cleared).IsFalse();
    }

    /// <summary>Rejected literal preparation leaves the completed binding's accepted certificate intact.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectedLiteralPreservesCompletedBindingCertificate()
    {
        var owner = new Owner();
        _ = BindingOperations.SetBinding(owner, Owner.ValueProperty, new Binding(nameof(BindingSource.Value)) { Source = new BindingSource(owner) });
        owner.Reject = true;
        await Assert.That(() => owner.SetValue(Owner.ValueProperty, RejectedInput)).Throws<InvalidOperationException>();
        var accepted = owner.TryReadAcceptedLocalValueSource(Owner.ValueProperty, out var flags);

        await Assert.That(owner.ExpressionDuringRejection).IsTrue();
        await Assert.That(accepted).IsTrue();
        await Assert.That(flags.IsExpression).IsTrue();
    }

    /// <summary>Actual nested and throwing observer writes retain the last effective acceptance.</summary>
    /// <param name="throwChanged">Whether the accepted notification throws.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ObserverReplacementRetiresBindingCertificate(bool throwChanged)
    {
        var owner = new Owner();
        _ = BindingOperations.SetBinding(owner, Owner.ValueProperty, new Binding(nameof(BindingSource.Value)) { Source = new BindingSource(owner) });
        owner.ChangedAction = throwChanged
            ? static () => throw new InvalidOperationException("changed")
            : () =>
            {
                owner.ChangedAction = null;
                owner.SetValue(Owner.ValueProperty, RejectedInput);
            };
        if (throwChanged)
        {
            await Assert.That(() => owner.SetValue(Owner.ValueProperty, CurrentInput)).Throws<InvalidOperationException>();
        }
        else
        {
            owner.SetValue(Owner.ValueProperty, CurrentInput);
        }

        var accepted = owner.TryReadAcceptedLocalValueSource(Owner.ValueProperty, out var flags);
        await Assert.That(accepted).IsTrue();
        await Assert.That(flags.IsExpression).IsFalse();
    }

    /// <summary>Accepted current and metadata modifiers remain independent of hidden raw styles.</summary>
    /// <param name="transform">Whether metadata changes the candidate.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LocalSnapshotRetainsActualModifiers(bool transform)
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, LocalInput);
        owner.Transform = transform;
        owner.SetCurrentValue(Owner.ValueProperty, CurrentInput);
        owner.PublishStyle();
        var calls = owner.CoerceCalls;
        var getters = owner.GetterCalls;
        owner.Reject = true;
        var accepted = owner.TryReadAcceptedLocalValueSource(Owner.ValueProperty, out var flags);

        await Assert.That(accepted).IsTrue();
        await Assert.That(flags.IsExpression).IsFalse();
        await Assert.That(flags.IsAnimated).IsFalse();
        await Assert.That(flags.IsCoerced).IsTrue();
        await Assert.That(flags.IsCurrent).IsEqualTo(!transform);
        await Assert.That(owner.CoerceCalls).IsEqualTo(calls);
        await Assert.That(owner.GetterCalls).IsEqualTo(getters);
    }

    /// <summary>A rejected candidate cannot publish its proposed flags during coercion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectedCandidateKeepsPriorAcceptedSnapshot()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, LocalInput);
        owner.SetCurrentValue(Owner.ValueProperty, CurrentInput);
        owner.Reject = true;
        await Assert.That(() => owner.SetValue(Owner.ValueProperty, RejectedInput)).Throws<InvalidOperationException>();
        var accepted = owner.TryReadAcceptedLocalValueSource(Owner.ValueProperty, out var flags);

        await Assert.That(accepted).IsTrue();
        await Assert.That(flags.IsCurrent).IsTrue();
        await Assert.That(flags.IsCoerced).IsTrue();
        await Assert.That(owner.CurrentDuringRejection).IsTrue();
    }

    /// <summary>Actual replacement retires current flags even when its effective value compares equal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualLocalReplacementRetiresCurrentFlags()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, LocalInput);
        owner.SetCurrentValue(Owner.ValueProperty, CurrentInput);
        owner.SetValue(Owner.ValueProperty, CurrentInput);
        var accepted = owner.TryReadAcceptedLocalValueSource(Owner.ValueProperty, out var flags);

        await Assert.That(accepted).IsTrue();
        await Assert.That(flags).IsEqualTo(default((bool, bool, bool, bool)));
    }

    /// <summary>Inspects actual binding admission from inside its application getter.</summary>
    /// <param name="owner">The binding target.</param>
    private sealed class BindingSource(Owner owner)
    {
        /// <summary>Gets the actual transferred value.</summary>
        public int Value
        {
            get
            {
                Calls++;
                var accepted = owner.TryReadAcceptedLocalValueSource(Owner.ValueProperty, out var flags);
                SawPendingExpression = accepted && flags.IsExpression;
                SawPendingCurrent = flags.IsCurrent;
                return LocalInput;
            }
        }

        /// <summary>Gets the actual source getter count.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets whether the admitted expression was already visible.</summary>
        internal bool SawPendingExpression { get; private set; }

        /// <summary>Gets whether admission incorrectly inherited current ownership.</summary>
        internal bool SawPendingCurrent { get; private set; }
    }

    /// <summary>Provides actual raw layers and hostile evaluation callbacks.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>The tested dependency property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "AcceptedLocalSource",
            typeof(int),
            typeof(Owner),
            new(0, static (owner, _) => ((Owner)owner).ChangedAction?.Invoke(), Coerce));

        /// <summary>Gets or sets whether coercion transforms the proposal.</summary>
        internal bool Transform { get; set; }

        /// <summary>Gets or sets whether application evaluation throws.</summary>
        internal bool Reject { get; set; }

        /// <summary>Gets the accepted current flag observed by rejected preparation.</summary>
        internal bool CurrentDuringRejection { get; private set; }

        /// <summary>Gets the expression flag observed during rejected preparation.</summary>
        internal bool ExpressionDuringRejection { get; private set; }

        /// <summary>Gets or sets the application notification.</summary>
        internal Action? ChangedAction { get; set; }

        /// <summary>Gets the actual coercer count.</summary>
        internal int CoerceCalls { get; private set; }

        /// <summary>Gets the actual getter count.</summary>
        internal int GetterCalls { get; private set; }

        /// <summary>Publishes an independent lower style input.</summary>
        internal void PublishStyle() => SetStyleValue(ValueProperty, 1);

        /// <inheritdoc/>
        protected override object GetValueCore(DependencyProperty dp)
        {
            GetterCalls++;
            return base.GetValueCore(dp);
        }

        /// <summary>Transforms or rejects real preparation after inspecting the accepted state.</summary>
        /// <param name="owner">The actual target.</param>
        /// <param name="value">The proposed value.</param>
        /// <returns>The metadata result.</returns>
        private static object Coerce(DependencyObject owner, object value)
        {
            var target = (Owner)owner;
            target.CoerceCalls++;
            if (target.Reject)
            {
                _ = target.TryReadAcceptedLocalValueSource(ValueProperty, out var flags);
                target.CurrentDuringRejection = flags.IsCurrent;
                target.ExpressionDuringRejection = flags.IsExpression;
                throw new InvalidOperationException("coercer");
            }

            return target.Transform ? (int)value + 1 : value;
        }
    }
}
