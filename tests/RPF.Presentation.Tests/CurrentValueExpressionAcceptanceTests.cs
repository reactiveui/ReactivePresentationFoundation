// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks actual expression publication stages replacements without consuming accepted current values.</summary>
[NotInParallel]
public sealed class CurrentValueExpressionAcceptanceTests
{
    /// <summary>The original expression base.</summary>
    private const int Original = 10;

    /// <summary>The accepted current modifier.</summary>
    private const int Current = 20;

    /// <summary>The later source candidate.</summary>
    private const int Candidate = 30;

    /// <summary>A current modifier created during preparation.</summary>
    private const int Newer = 40;

    /// <summary>A pending current reservation superseded by a real expression commit.</summary>
    private const int Pending = 50;

    /// <summary>Validation and coercion failure preserve the original modifier and exact first exception.</summary>
    /// <param name="template">Whether the real expression occupies the template layer.</param>
    /// <param name="phase">The application callback that fails before raw acceptance.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, "validation")]
    [Arguments(false, "coercion")]
    [Arguments(false, "begin")]
    [Arguments(true, "validation")]
    [Arguments(true, "coercion")]
    [Arguments(true, "begin")]
    public async Task FailedExpressionPreparationPreservesCurrent(bool template, string phase)
    {
        var source = new Source();
        var target = new Element();
        var expression = Attach(target, source, template);
        target.SetCurrentValue(Element.ValueProperty, Current);
        source.Value = Candidate;
        var failure = new InvalidOperationException("Original expression preparation failure.");
        if (phase == "validation")
        {
            Element.Validating = () => throw failure;
        }
        else if (phase == "coercion")
        {
            target.Coercing = _ => throw failure;
        }
        else
        {
            target.Beginning = () => throw failure;
        }

        var errors = new List<Exception>();
        try
        {
            expression.UpdateTarget();
        }
        catch (Exception exception)
        {
            errors.Add(exception);
        }
        finally
        {
            Element.Validating = null;
            target.Coercing = null;
            target.Beginning = null;
        }

        var effective = target.GetValue(Element.ValueProperty);
        target.CoerceValue(Element.ValueProperty);
        await Assert.That(errors.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(errors[0], failure)).IsTrue();
        await Assert.That(effective).IsEqualTo(Current);
        await Assert.That(target.GetValue(Element.ValueProperty)).IsEqualTo(Current);
        await Assert.That(ReferenceEquals(expression, BindingOperations.GetBindingExpression(target, Element.ValueProperty))).IsTrue();
        await AssertRaw(target, template, Original);
    }

    /// <summary>A coercer sees the actual old current while receiving the staged replacement candidate.</summary>
    /// <param name="template">Whether the real expression occupies the template layer.</param>
    /// <param name="newer">Whether coercion installs a newer current modifier.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task PurePreparationPreservesLiveCurrentAndNewerRequests(bool template, bool newer)
    {
        var source = new Source();
        var target = new Element();
        var expression = Attach(target, source, template);
        target.SetCurrentValue(Element.ValueProperty, Current);
        source.Value = Candidate;
        var inputs = new List<object?>();
        var publicReads = new List<object?>();
        target.Coercing = value =>
        {
            inputs.Add(value);
            publicReads.Add(target.GetValue(Element.ValueProperty));
            if (newer)
            {
                target.SetCurrentValue(Element.ValueProperty, Newer);
            }

            return value;
        };
        expression.UpdateTarget();
        target.CoerceValue(Element.ValueProperty);
        await Assert.That(inputs.Count).IsEqualTo(1);
        await Assert.That(inputs[0]).IsEqualTo(Candidate);
        await Assert.That(publicReads[0]).IsEqualTo(Current);
        await Assert.That(target.GetValue(Element.ValueProperty)).IsEqualTo(newer ? Newer : Candidate);
        await AssertRaw(target, template, Candidate);
    }

    /// <summary>An accepted expression retires captured pending wrappers without restoring the superseded current.</summary>
    /// <param name="template">Whether the real expression occupies the template layer.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AcceptedExpressionRetiresCapturedPendingReservation(bool template)
    {
        var source = new Source();
        var target = new Element();
        var expression = Attach(target, source, template);
        target.SetCurrentValue(Element.ValueProperty, Current);
        source.Value = Candidate;
        Element.Validating = expression.UpdateTarget;
        try
        {
            target.SetCurrentValue(Element.ValueProperty, Pending);
        }
        finally
        {
            Element.Validating = null;
        }

        target.CoerceValue(Element.ValueProperty);
        await Assert.That(target.GetValue(Element.ValueProperty)).IsEqualTo(Candidate);
        await AssertRaw(target, template, Candidate);
    }

    /// <summary>A masked template transfer preserves the current source and remains visible after local clear.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HiddenTemplateTransferDoesNotRetireLocalCurrent()
    {
        var source = new Source();
        var target = new Element();
        var expression = Attach(target, source, true);
        target.SetValue(Element.ValueProperty, Original);
        target.SetCurrentValue(Element.ValueProperty, Current);
        source.Value = Candidate;
        expression.UpdateTarget();
        target.CoerceValue(Element.ValueProperty);
        var masked = target.GetValue(Element.ValueProperty);
        target.ClearValue(Element.ValueProperty);
        await Assert.That(masked).IsEqualTo(Current);
        await Assert.That(target.GetValue(Element.ValueProperty)).IsEqualTo(Candidate);
    }

    /// <summary>Retains the existing raw-base acceptance policy when coercion declines an effective candidate.</summary>
    /// <param name="template">Whether the real expression occupies the template layer.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnsetCoercionKeepsExistingRawAcceptancePolicy(bool template)
    {
        var source = new Source();
        var target = new Element();
        var expression = Attach(target, source, template);
        target.SetCurrentValue(Element.ValueProperty, Current);
        source.Value = Candidate;
        target.Coercing = static _ => DependencyProperty.UnsetValue;
        expression.UpdateTarget();
        var effective = target.GetValue(Element.ValueProperty);
        target.CoerceValue(Element.ValueProperty);
        await Assert.That(effective).IsEqualTo(Current);
        await Assert.That(target.GetValue(Element.ValueProperty)).IsEqualTo(Candidate);
        await AssertRaw(target, template, Candidate);
    }

    /// <summary>Post-storage payload equality failure retains the accepted expression value and retires the current modifier.</summary>
    /// <param name="template">Whether the actual expression occupies the template layer.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PayloadEqualityFailureRetainsAcceptedExpressionValue(bool template)
    {
        object original = new PayloadValue(new());
        var currentState = new Payload();
        object current = new PayloadValue(currentState);
        var source = new PayloadSource { Value = original };
        var target = new PayloadElement();
        var binding = new Binding(nameof(PayloadSource.Value)) { Source = source, Mode = BindingMode.OneWay };
        var expression = template ? target.SetTemplateBinding(PayloadElement.ValueProperty, binding) : BindingOperations.SetBinding(target, PayloadElement.ValueProperty, binding);
        target.SetCurrentValue(PayloadElement.ValueProperty, current);
        object incoming = new PayloadValue(new());
        source.Value = incoming;
        var failure = new InvalidOperationException("Original payload equality failure.");
        currentState.Comparing = () => throw failure;
        var errors = new List<Exception>();
        try
        {
            expression.UpdateTarget();
        }
        catch (Exception exception)
        {
            errors.Add(exception);
        }

        var accepted = target.GetValue(PayloadElement.ValueProperty);
        target.CoerceValue(PayloadElement.ValueProperty);
        await Assert.That(errors.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(errors[0], failure)).IsTrue();
        await Assert.That(ReferenceEquals(accepted, incoming)).IsTrue();
        await Assert.That(ReferenceEquals(target.GetValue(PayloadElement.ValueProperty), incoming)).IsTrue();
        await Assert.That(target.HasLocalValue(PayloadElement.ValueProperty)).IsEqualTo(!template);
        await Assert.That(target.CaptureRawSourceValues().Exists(value => ReferenceEquals(value, incoming))).IsTrue();
        await Assert.That(target.ReadLocalValue(PayloadElement.ValueProperty)).IsSameReferenceAs(template ? DependencyProperty.UnsetValue : expression);
        await Assert.That(BindingOperations.GetBindingExpression(target, PayloadElement.ValueProperty)).IsSameReferenceAs(expression);
    }

    /// <summary>Attaches an actual local or template-layer binding.</summary>
    /// <param name="target">The target.</param>
    /// <param name="source">The live source.</param>
    /// <param name="template">Whether to use the template layer.</param>
    /// <returns>The real installed expression.</returns>
    private static BindingExpressionBase Attach(Element target, Source source, bool template)
    {
        var binding = new Binding(nameof(Source.Value)) { Source = source, Mode = BindingMode.OneWay };
        return template ? target.SetTemplateBinding(Element.ValueProperty, binding) : BindingOperations.SetBinding(target, Element.ValueProperty, binding);
    }

    /// <summary>Checks actual raw storage without forcing a source transfer.</summary>
    /// <param name="target">The real target.</param>
    /// <param name="template">Whether the local slot must remain unset.</param>
    /// <param name="expected">The accepted local base.</param>
    /// <returns>The asynchronous assertion.</returns>
    private static async Task AssertRaw(Element target, bool template, int expected)
    {
        await Assert.That(target.HasLocalValue(Element.ValueProperty)).IsEqualTo(!template);
        await Assert.That(target.CaptureRawSourceValues().Contains(expected)).IsTrue();
    }

    /// <summary>Declares native value equality while retaining the mutable callback state.</summary>
    /// <param name="state">The application payload state.</param>
    private readonly struct PayloadValue(Payload? state) : IEquatable<PayloadValue>
    {
        /// <summary>Gets the retained application state.</summary>
        private Payload? State { get; } = state;

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is PayloadValue other && Equals(other);

        /// <inheritdoc/>
        public bool Equals(PayloadValue other) => State is null ? other.State is null : State.Equals(other.State);

        /// <inheritdoc/>
        public override int GetHashCode() => State?.GetHashCode() ?? 0;
    }

    /// <summary>Provides a real target with one-shot validation and coercion application callbacks.</summary>
    private sealed class Element : FrameworkElement
    {
        /// <summary>Identifies the transferred property.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value",
            typeof(int),
            typeof(Element),
            new(Original, null, static (owner, value) => ((Element)owner).Coerce(value)),
            static _ => Validate());

        /// <summary>Gets or sets one-shot validation reentry.</summary>
        public static Action? Validating { get; set; }

        /// <summary>Gets or sets one-shot coercion reentry.</summary>
        public Func<object?, object?>? Coercing { get; set; }

        /// <summary>Gets or sets one-shot publication entry failure.</summary>
        public Action? Beginning { get; set; }

        /// <inheritdoc/>
        protected override object? BeginPropertyChange(DependencyPropertyChangedEventArgs args)
        {
            var callback = Beginning;
            Beginning = null;
            callback?.Invoke();
            return base.BeginPropertyChange(args);
        }

        /// <summary>Invokes validation once, including under nested expression requests.</summary>
        /// <returns>Whether validation accepts the value.</returns>
        private static bool Validate()
        {
            var callback = Validating;
            Validating = null;
            callback?.Invoke();
            return true;
        }

        /// <summary>Invokes coercion once.</summary>
        /// <param name="value">The staged effective base.</param>
        /// <returns>The prepared effective value.</returns>
        private object? Coerce(object? value)
        {
            var callback = Coercing;
            Coercing = null;
            return callback is null ? value : callback(value);
        }
    }

    /// <summary>Provides an explicitly refreshed real binding source.</summary>
    private sealed class Source
    {
        /// <summary>Gets or sets the current producer value.</summary>
        public int Value { get; set; } = Original;
    }

    /// <summary>Provides a declared value-type target for actual payload equality callbacks.</summary>
    private sealed class PayloadElement : FrameworkElement
    {
        /// <summary>Identifies the transferred boxed value.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(PayloadValue), typeof(PayloadElement));
    }

    /// <summary>Provides the real producer while retaining each boxed value.</summary>
    private sealed class PayloadSource
    {
        /// <summary>Gets or sets the producer reference.</summary>
        public object? Value { get; set; }
    }

    /// <summary>Runs application equality on an ordinary payload rather than overriding dependency-object identity.</summary>
    private sealed class Payload
    {
        /// <summary>Gets or sets one-shot application equality failure.</summary>
        public Action? Comparing { get; set; }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            var callback = Comparing;
            Comparing = null;
            callback?.Invoke();
            return ReferenceEquals(this, obj);
        }

        /// <inheritdoc/>
        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
    }
}
