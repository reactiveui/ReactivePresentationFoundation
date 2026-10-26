// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Distinguishes native recoercion of an accepted base from invalidation of a changed style definition.</summary>
public sealed class RejectedStyleBaseTests
{
    /// <summary>The original style input.</summary>
    private const int Original = 7;

    /// <summary>The subsequently rejected style input.</summary>
    private const int Replacement = 9;

    /// <summary>The explicitly requested current value.</summary>
    private const int Current = 11;

    /// <summary>Recoercion retains the actual old base, including its premetadata input.</summary>
    /// <param name="styled">Whether a style supplied the old base.</param>
    /// <param name="transform">Whether metadata changes the old base.</param>
    /// <returns>The asynchronous native retention assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task CoerceRetainsAcceptedBaseAfterStylePreparationFails(bool styled, bool transform)
    {
        var owner = Create(styled, transform);
        await RejectReplacement(owner);
        owner.CoerceValue(Owner.ValueProperty);

        await Assert.That(owner.Value).IsEqualTo((styled ? Original : 0) + (transform ? 1 : 0));
        await Assert.That(owner.LastInput).IsEqualTo(styled ? Original : 0);
        await Assert.That(owner.ReadValueSource(Owner.ValueProperty, out _)).IsEqualTo(styled ? BaseValueSourceInternal.Style : BaseValueSourceInternal.Default);
    }

    /// <summary>Explicit invalidation evaluates the new style definition after its failed earlier preparation.</summary>
    /// <param name="styled">Whether a previous style existed.</param>
    /// <returns>The asynchronous invalidation assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InvalidateSelectsChangedStyleDefinition(bool styled)
    {
        var owner = Create(styled, false);
        await RejectReplacement(owner);
        owner.InvalidateProperty(Owner.ValueProperty);

        await Assert.That(owner.Value).IsEqualTo(Replacement);
        await Assert.That(owner.LastInput).IsEqualTo(Replacement);
        await Assert.That(owner.ReadValueSource(Owner.ValueProperty, out _)).IsEqualTo(BaseValueSourceInternal.Style);
    }

    /// <summary>SetCurrentValue preserves the previously accepted default source after rejected style preparation.</summary>
    /// <returns>The asynchronous current-value assertions.</returns>
    [Test]
    public async Task CurrentPreservesAcceptedDefaultSource()
    {
        var owner = Create(false, false);
        await RejectReplacement(owner);
        owner.SetCurrentValue(Owner.ValueProperty, Current);

        await Assert.That(owner.Value).IsEqualTo(Current);
        await Assert.That(owner.ReadValueSource(Owner.ValueProperty, out _)).IsEqualTo(BaseValueSourceInternal.Default);
        await Assert.That(owner.HasCurrentValueModifier(Owner.ValueProperty)).IsTrue();
        await Assert.That(owner.HasCoercedValueModifier(Owner.ValueProperty)).IsTrue();
    }

    /// <summary>Unrelated resource mutation cannot retry a rejected unchanged literal style setter.</summary>
    /// <param name="styled">Whether a previous style supplied the base.</param>
    /// <param name="transform">Whether metadata constrained that base.</param>
    /// <returns>The asynchronous retained-value assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task UnrelatedResourceMutationDoesNotRetryRejectedSetter(bool styled, bool transform)
    {
        var owner = Create(styled, transform);
        await RejectReplacement(owner);
        owner.CoerceValue(Owner.ValueProperty);
        var unrelated = new ResourceDictionary { ["unrelated"] = new() };

        await Assert.That(owner.Value).IsEqualTo((styled ? Original : 0) + (transform ? 1 : 0));
        await Assert.That(owner.LastInput).IsEqualTo(styled ? Original : 0);
        await Assert.That(unrelated.Count).IsEqualTo(1);
    }

    /// <summary>A later style clears earlier properties whose replacement was never reached after another setter threw.</summary>
    /// <returns>The asynchronous partial-application cleanup assertions.</returns>
    [Test]
    public async Task PartialFailureKeepsUnprocessedPropertyTracked()
    {
        var owner = new Owner();
        var first = MakeStyle(Original);
        first.Setters.Add(new Setter(Owner.OtherProperty, Original));
        owner.Style = first;
        var replacement = MakeStyle(Replacement);
        replacement.Setters.Add(new Setter(Owner.OtherProperty, Replacement));
        owner.Fail = true;
        await Assert.That(() => owner.Style = replacement).Throws<InvalidOperationException>();
        owner.Fail = false;
        owner.Style = new(typeof(Owner));

        await Assert.That(owner.GetValue(Owner.OtherProperty)).IsEqualTo(0);
        await Assert.That(owner.ReadValueSource(Owner.OtherProperty, out _)).IsEqualTo(BaseValueSourceInternal.Default);
    }

    /// <summary>An already coerced metadata default keeps its actual uncoerced base after rejected style preparation.</summary>
    /// <returns>The asynchronous constrained-default assertions.</returns>
    [Test]
    public async Task CoercedDefaultRetainsItsAcceptedRawBase()
    {
        var owner = new Owner { Transform = true };
        owner.CoerceValue(Owner.ValueProperty);
        await RejectReplacement(owner);
        owner.CoerceValue(Owner.ValueProperty);

        await Assert.That(owner.Value).IsEqualTo(1);
        await Assert.That(owner.LastInput).IsEqualTo(0);
        await Assert.That(owner.ReadValueSource(Owner.ValueProperty, out _)).IsEqualTo(BaseValueSourceInternal.Default);
        await Assert.That(owner.HasCoercedValueModifier(Owner.ValueProperty)).IsTrue();
    }

    /// <summary>A genuinely different definition retries the same rejected literal value.</summary>
    /// <returns>The asynchronous definition-change assertions.</returns>
    [Test]
    public async Task ChangedDefinitionRetriesRejectedLiteral()
    {
        var owner = Create(true, false);
        await RejectReplacement(owner);
        owner.Style = MakeStyle(Replacement);

        await Assert.That(owner.Value).IsEqualTo(Replacement);
        await Assert.That(owner.LastInput).IsEqualTo(Replacement);
    }

    /// <summary>Removing a rejected definition releases its retry history before the same definition is reapplied.</summary>
    /// <returns>The asynchronous removal and reapplication assertions.</returns>
    [Test]
    public async Task ClearAndReapplyRetriesRejectedDefinition()
    {
        var owner = Create(true, false);
        var replacement = MakeStyle(Replacement);
        owner.Fail = true;
        await Assert.That(() => owner.Style = replacement).Throws<InvalidOperationException>();
        owner.Fail = false;
        owner.Style = null;
        owner.Style = replacement;

        await Assert.That(owner.Value).IsEqualTo(Replacement);
        await Assert.That(owner.LastInput).IsEqualTo(Replacement);
    }

    /// <summary>An unrelated resource mutation does not resume setters skipped after an earlier rejection.</summary>
    /// <returns>The asynchronous partial application assertions.</returns>
    [Test]
    public async Task UnrelatedResourceMutationDoesNotResumeSkippedSetters()
    {
        var owner = new Owner();
        var style = MakeStyle(Replacement);
        style.Setters.Add(new Setter(Owner.OtherProperty, Current));
        owner.Fail = true;
        await Assert.That(() => owner.Style = style).Throws<InvalidOperationException>();
        owner.Fail = false;
        var unrelated = new ResourceDictionary { ["independent"] = new() };

        await Assert.That(owner.Value).IsEqualTo(0);
        await Assert.That(owner.GetValue(Owner.OtherProperty)).IsEqualTo(0);
        await Assert.That(unrelated.Count).IsEqualTo(1);
    }

    /// <summary>A later accepted template expression supersedes an earlier retained literal style base.</summary>
    /// <returns>The asynchronous expression precedence assertions.</returns>
    [Test]
    public async Task TemplateExpressionSupersedesRetainedStyleBase()
    {
        var owner = Create(true, false);
        var expression = new Expression(owner);
        owner.SetExpressionValue(Owner.ValueProperty, Replacement, expression, expression.BeginValueRequest(), true);
        owner.CoerceValue(Owner.ValueProperty);

        await Assert.That(owner.Value).IsEqualTo(Replacement);
        await Assert.That(owner.LastInput).IsEqualTo(Replacement);
        await Assert.That(owner.ReadValueSource(Owner.ValueProperty, out var flags)).IsEqualTo(BaseValueSourceInternal.ParentTemplate);
        await Assert.That(flags.IsExpression).IsTrue();
    }

    /// <summary>A raw-style opt-out retires a native pending marker even when its initial fallback was uncertified.</summary>
    /// <returns>The asynchronous raw extension reevaluation assertions.</returns>
    [Test]
    public async Task RawStyleOptOutRetiresUncertifiedPendingBase()
    {
        var owner = new RawOwner { Fail = true };
        var style = new Style(typeof(RawOwner));
        style.Setters.Add(new Setter(RawOwner.ValueProperty, Replacement));
        await Assert.That(() => owner.Style = style).Throws<InvalidOperationException>();
        owner.Fail = false;
        owner.WriteRawStyle(Original);
        owner.Fail = true;
        await Assert.That(() => owner.WriteRawTemplate(Replacement)).Throws<InvalidOperationException>();
        owner.Fail = false;
        owner.CoerceValue(RawOwner.ValueProperty);

        await Assert.That(owner.GetValue(RawOwner.ValueProperty)).IsEqualTo(Replacement);
        await Assert.That(owner.ReadValueSource(RawOwner.ValueProperty, out _)).IsEqualTo(BaseValueSourceInternal.ParentTemplate);
    }

    /// <summary>Creates an actual public style consumer.</summary>
    /// <param name="styled">Whether to apply the original style.</param>
    /// <param name="transform">Whether metadata constrains the input.</param>
    /// <returns>The initialized consumer.</returns>
    private static Owner Create(bool styled, bool transform)
    {
        var owner = new Owner { Transform = transform };
        if (styled)
        {
            owner.Style = MakeStyle(Original);
        }

        return owner;
    }

    /// <summary>Creates a style with a genuine dependency-property setter.</summary>
    /// <param name="value">The setter input.</param>
    /// <returns>The style definition.</returns>
    private static Style MakeStyle(int value)
    {
        var style = new Style(typeof(Owner));
        style.Setters.Add(new Setter(Owner.ValueProperty, value));
        return style;
    }

    /// <summary>Rejects dependent-value preparation while retaining the public Style assignment as native WPF does.</summary>
    /// <param name="owner">The actual consumer.</param>
    /// <returns>The asynchronous exception and identity assertions.</returns>
    private static async Task RejectReplacement(Owner owner)
    {
        var replacement = MakeStyle(Replacement);
        owner.Fail = true;
        await Assert.That(() => owner.Style = replacement).Throws<InvalidOperationException>();
        owner.Fail = false;
        await Assert.That(owner.Style).IsSameReferenceAs(replacement);
        await Assert.That(owner.LastInput).IsEqualTo(Replacement);
    }

    /// <summary>Exercises explicit raw-layer extensions after an uncertified fallback was rejected by a native style.</summary>
    private sealed class RawOwner : FrameworkElement
    {
        /// <summary>Identifies the extension-controlled value.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(RawOwner), new FrameworkPropertyMetadata(0, null, Coerce));

        /// <summary>Gets or sets whether preparation rejects a new raw layer.</summary>
        internal bool Fail { get; set; }

        /// <summary>Admits the existing explicit raw style extension.</summary>
        /// <param name="value">The new raw input.</param>
        internal void WriteRawStyle(int value) => SetStyleValue(ValueProperty, value);

        /// <summary>Admits the existing explicit raw template extension.</summary>
        /// <param name="value">The new raw input.</param>
        internal void WriteRawTemplate(int value) => SetTemplateValue(ValueProperty, value);

        /// <inheritdoc/>
        protected override object? ResolveFallbackValue(DependencyProperty dependencyProperty) =>
            ReferenceEquals(dependencyProperty, ValueProperty) ? 0 : base.ResolveFallbackValue(dependencyProperty);

        /// <summary>Rejects preparation while leaving the raw extension admission available.</summary>
        /// <param name="owner">The receiving owner.</param>
        /// <param name="value">The selected raw value.</param>
        /// <returns>The unchanged input.</returns>
        private static object Coerce(DependencyObject owner, object value) =>
            ((RawOwner)owner).Fail ? throw new InvalidOperationException("coerce") : value;
    }

    /// <summary>Provides a controllably rejecting metadata coercer.</summary>
    private sealed class Owner : FrameworkElement
    {
        /// <summary>Identifies the style-driven integer.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(Owner), new FrameworkPropertyMetadata(0, null, Coerce));

        /// <summary>Identifies a later setter unaffected by the rejecting property's metadata.</summary>
        internal static readonly DependencyProperty OtherProperty = DependencyProperty.Register("Other", typeof(int), typeof(Owner), new FrameworkPropertyMetadata(0));

        /// <summary>Gets the selected effective value.</summary>
        internal int Value => (int)GetValue(ValueProperty);

        /// <summary>Gets or sets whether metadata rejects its input.</summary>
        internal bool Fail { get; set; }

        /// <summary>Gets or sets whether metadata increments its input.</summary>
        internal bool Transform { get; set; }

        /// <summary>Gets the last actual premetadata input.</summary>
        internal int LastInput { get; private set; }

        /// <summary>Records and optionally rejects or transforms the actual base.</summary>
        /// <param name="owner">The receiving consumer.</param>
        /// <param name="value">The actual input.</param>
        /// <returns>The accepted constrained result.</returns>
        private static object Coerce(DependencyObject owner, object value)
        {
            var target = (Owner)owner;
            target.LastInput = (int)value;
            if (target.Fail)
            {
                throw new InvalidOperationException("coerce");
            }

            return target.Transform ? (int)value + 1 : value;
        }
    }
}
