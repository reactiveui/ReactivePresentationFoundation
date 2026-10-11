// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks independent binding raw-source admission and effective publication ownership.</summary>
[NotInParallel]
public sealed partial class ExpressionPublicationAuthorityTests
{
    /// <summary>The original accepted current value.</summary>
    private const int Current = 2;

    /// <summary>The pending raw source value.</summary>
    private const int Candidate = 3;

    /// <summary>The hidden style revealed after expression removal.</summary>
    private const int LowerStyle = 4;

    /// <summary>A newer current modifier installed during preparation.</summary>
    private const int NewerCurrent = 5;

    /// <summary>An intermediate accepted effective value used to check notification history.</summary>
    private const int Intermediate = 6;

    /// <summary>A newer local owner that replaces the expression.</summary>
    private const int Replacement = 77;

    /// <summary>An unmistakably obsolete effective candidate.</summary>
    private const int Stale = 99;

    /// <summary>A distinct nested effective acceptance may obsolete a phase while a later raw expression remains owned.</summary>
    /// <param name="template">Whether the expression occupies the template layer.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DistinctNestedEffectiveValuePreservesLateRawAdmission(bool template)
    {
        var (owner, source, expression) = Prepare(template);
        owner.Coercing = _ =>
        {
            owner.Coercing = static _ => Intermediate;
            owner.SetLowerStyle(LowerStyle);
            return Stale;
        };
        expression.UpdateTarget();
        await Check(Equals(owner.GetValue(Element.ValueProperty), Intermediate), "The obsolete candidate must not replace the distinct nested effective acceptance.");
        await Check(ReferenceEquals(expression, BindingOperations.GetBindingExpression(owner, Element.ValueProperty)), "A lower source cannot detach the still-owned expression.");
        owner.CoerceValue(Element.ValueProperty);
        await Check(Equals(owner.GetValue(Element.ValueProperty), Candidate), "An explicit fresh refresh must reveal the late accepted raw expression.");
        await Check(template || ReferenceEquals(owner.ReadLocalValue(Element.ValueProperty), expression), "Local inspection must retain the still-owned expression identity.");
        await Check(owner.CaptureRawSourceValues().Exists(static value => Equals(value, Candidate)), "The expression must retain its raw candidate independently of the rejected effective phase.");

        // The explicit RPF helper retires template expressions as well as local bindings.
        owner.ClearBinding(Element.ValueProperty);
        await Check(Equals(owner.GetValue(Element.ValueProperty), LowerStyle), "The hidden lower style must remain available after expression removal.");
        GC.KeepAlive(source);
    }

    /// <summary>A callback-bearing getter precedes expression raw admission, and notification history uses actual cache.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task GetterAdmissionReportsActualPreviousValue()
    {
        var (owner, source, expression) = Prepare(false);
        owner.Getting = () =>
        {
            owner.Coercing = static _ => Intermediate;
            owner.SetLowerStyle(LowerStyle);
        };
        expression.UpdateTarget();
        await Check(
            owner.Transitions.SequenceEqual([(Current, Intermediate), (Intermediate, Candidate)]),
            "The later expression transition must use actual intermediate storage rather than a stale getter return.");
        await Check(
            ReferenceEquals(owner.ReadLocalValue(Element.ValueProperty), expression) && Equals(owner.GetValue(Element.ValueProperty), Candidate),
            "Later owned expression admission must preserve local identity and effective value after the getter.");
        await Check(owner.CaptureRawSourceValues().Exists(static value => Equals(value, Candidate)), "The accepted raw source must remain available independently of expression projection.");
        GC.KeepAlive(source);
    }

    /// <summary>A newer current modifier or local owner retains its own authority during late expression preparation.</summary>
    /// <param name="replaceExpression">Whether a local assignment replaces the expression instead of preserving it.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NewerSourceDuringCoercionWins(bool replaceExpression)
    {
        var (owner, source, expression) = Prepare(false);
        owner.Coercing = _ =>
        {
            if (replaceExpression)
            {
                owner.SetValue(Element.ValueProperty, Replacement);
            }
            else
            {
                owner.SetCurrentValue(Element.ValueProperty, NewerCurrent);
            }

            return Stale;
        };
        expression.UpdateTarget();
        await Check(Equals(owner.GetValue(Element.ValueProperty), replaceExpression ? Replacement : NewerCurrent), "The nested accepted source must survive the obsolete expression candidate.");
        await Check(
            owner.CaptureRawSourceValues().Contains(replaceExpression ? Replacement : Candidate),
            "A still-owned late raw base must coexist with a newer modifier, while a replaced expression cannot commit.");
        await Check(
            ReferenceEquals(expression, BindingOperations.GetBindingExpression(owner, Element.ValueProperty)) != replaceExpression,
            "Expression identity must agree with actual source ownership.");
        GC.KeepAlive(source);
    }

    /// <summary>Fallback raw admission is a normal-exit policy and cannot run after a preparation exception.</summary>
    /// <param name="getter">Whether failure occurs during the owner getter rather than coercion.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ThrowingPreparationPreservesPreviousRawAndCurrent(bool getter)
    {
        var (owner, source, expression) = Prepare(false);
        var expected = new InvalidOperationException("Original expression preparation failure.");
        if (getter)
        {
            owner.Getting = () =>
            {
                owner.SetLowerStyle(LowerStyle);
                throw expected;
            };
        }
        else
        {
            owner.Coercing = _ =>
            {
                owner.SetLowerStyle(LowerStyle);
                throw expected;
            };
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

        await Check(errors.Count == 1 && ReferenceEquals(errors[0], expected), "The original callback error must propagate exactly once.");
        await Check(
            owner.CaptureRawSourceValues().Contains(1) && Equals(owner.GetValue(Element.ValueProperty), Current),
            "A throwing preparation cannot accept the pending raw expression or retire its previous modifier.");
        owner.CoerceValue(Element.ValueProperty);
        await Check(Equals(owner.GetValue(Element.ValueProperty), Current), "An explicit refresh after failure must still observe the prior accepted source and current modifier.");
        GC.KeepAlive(source);
    }

    /// <summary>Creates a real installed expression, accepted modifier and later pending raw source.</summary>
    /// <param name="template">Whether to use the existing template binding extension.</param>
    /// <returns>The target, explicit source and original expression owner.</returns>
    private static (Element Owner, Source Source, BindingExpressionBase Expression) Prepare(bool template)
    {
        var owner = new Element();
        var source = new Source();
        var binding = new Binding(nameof(Source.Value)) { Source = source, Mode = BindingMode.OneWay };
        var expression = template ? owner.SetTemplateBinding(Element.ValueProperty, binding) : BindingOperations.SetBinding(owner, Element.ValueProperty, binding);
        owner.SetCurrentValue(Element.ValueProperty, Current);
        owner.Transitions.Clear();
        source.Value = Candidate;
        return (owner, source, expression);
    }

    /// <summary>Checks observable binding state.</summary>
    /// <param name="condition">Whether the contract holds.</param>
    /// <param name="message">The failure description.</param>
    /// <returns>The asynchronous assertion.</returns>
    private static async Task Check(bool condition, string message) =>
        await Assert.That(condition).IsTrue().Because(message);

    /// <summary>Provides real binding, style, getter and coercion callbacks.</summary>
    private sealed class Element : FrameworkElement
    {
        /// <summary>Identifies the bound raw and effective value.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "ExpressionAuthorityValue",
            typeof(int),
            typeof(Element),
            new(
                0,
                static (owner, change) => ((Element)owner).Transitions.Add(((int)change.OldValue!, (int)change.NewValue!)),
                static (owner, value) => ((Element)owner).Coerce(value)));

        /// <summary>Gets or sets one-shot owner getter reentry.</summary>
        internal Action? Getting { get; set; }

        /// <summary>Gets or sets one-shot coercion reentry.</summary>
        internal Func<object?, object?>? Coercing { get; set; }

        /// <summary>Gets actual accepted old/new notification payloads.</summary>
        internal List<(int Old, int New)> Transitions { get; } = [];

        /// <summary>Writes a real hidden style source.</summary>
        /// <param name="value">The accepted style value.</param>
        internal void SetLowerStyle(int value) => SetStyleValue(ValueProperty, value);

        /// <summary>Removes a real hidden style source.</summary>
        internal void ClearLowerStyle() => ClearStyleValue(ValueProperty);

        /// <inheritdoc/>
        protected override object? GetValueCore(DependencyProperty dp)
        {
            var previous = base.GetValueCore(dp);
            var callback = Getting;
            Getting = null;
            callback?.Invoke();
            return previous;
        }

        /// <summary>Runs at most one callback before returning the requested effective candidate.</summary>
        /// <param name="value">The candidate.</param>
        /// <returns>The callback result, or the unchanged input.</returns>
        private object? Coerce(object? value)
        {
            var callback = Coercing;
            Coercing = null;
            return callback is null ? value : callback(value);
        }
    }

    /// <summary>Supplies explicitly refreshed source values without automatic observer retries.</summary>
    private sealed class Source
    {
        /// <summary>Gets or sets the actual raw source candidate.</summary>
        public int Value { get; set; } = 1;
    }
}
