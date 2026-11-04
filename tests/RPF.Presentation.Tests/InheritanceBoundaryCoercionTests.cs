// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Runtime.CompilerServices;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks retained inherited values against the WPF coercion oracle.</summary>
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class InheritanceBoundaryCoercionTests
{
    /// <summary>The inherited value set on the boundary.</summary>
    private const double InheritedValue = 10D;

    /// <summary>The value produced by coercion.</summary>
    private const double CoercionLimit = 5D;

    /// <summary>The requested current value before coercion.</summary>
    private const double RequestedCurrentValue = 20D;

    /// <summary>The expected final coercion callback count.</summary>
    private const int FinalCoercionChanges = 3;

    /// <summary>The expected callback count after two value changes.</summary>
    private const int TwoCoercionChanges = 2;

    /// <summary>Tracks per-owner limits and change callbacks without retaining owners.</summary>
    private static readonly ConditionalWeakTable<DependencyObject, State> States = new();

    /// <summary>Identifies the inherited scalar observed by the oracle.</summary>
    private static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
        "CoercedBoundaryValue",
        typeof(double),
        typeof(InheritanceBoundaryCoercionTests),
        new FrameworkPropertyMetadata(
            0D,
            FrameworkPropertyMetadataOptions.Inherits,
            static (owner, args) => States.GetValue(owner, static _ => new State()).Changes.Add((args.OldValue, args.NewValue)),
            static (owner, value) =>
            {
                var state = States.GetValue(owner, static _ => new State());
                state.CoercionInputs.Add((double)value!);
                return Math.Min((double)value!, state.Limit);
            }));

    /// <summary>SetCurrentValue coerces an ordinary inherited value with WPF's element-specific results.</summary>
    /// <param name="contentChild">Whether the child is a framework content element.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task SetCurrentValueOnOrdinaryInheritedValueWithCoercion(bool contentChild) =>
        CheckOrdinaryInheritedCoercion(contentChild, setCurrent: true);

    /// <summary>Explicit coercion of an ordinary inherited value matches WPF's element-specific results.</summary>
    /// <param name="contentChild">Whether the child is a framework content element.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task ExplicitlyCoerceOrdinaryInheritedValue(bool contentChild) =>
        CheckOrdinaryInheritedCoercion(contentChild, setCurrent: false);

    /// <summary>Coercion preserves an attached child's inherited base until it is cleared.</summary>
    /// <param name="contentChild">Whether the child is a framework content element.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CoercingRetainedInheritedValue(bool contentChild)
    {
        var (owner, boundary, child, state) = CreateTree(contentChild);
        await CheckValue(child, InheritedValue, BaseValueSource.Inherited);
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        await CheckValue(child, InheritedValue, BaseValueSource.Inherited);
        await Assert.That(state.Changes.Count).IsEqualTo(0);
        state.Limit = CoercionLimit;
        child.CoerceValue(ValueProperty);
        await CheckValue(child, CoercionLimit, BaseValueSource.Inherited, coerced: true);
        await Assert.That(state.Changes.Count).IsEqualTo(1);
        await Assert.That(state.Changes[0]).IsEqualTo(((object?)InheritedValue, (object?)CoercionLimit));
        state.Limit = double.PositiveInfinity;
        child.CoerceValue(ValueProperty);
        await CheckValue(child, InheritedValue, BaseValueSource.Inherited);
        await Assert.That(state.Changes.Count).IsEqualTo(TwoCoercionChanges);
        await Assert.That(state.Changes[1]).IsEqualTo(((object?)CoercionLimit, (object?)InheritedValue));
        child.ClearValue(ValueProperty);
        await CheckValue(child, 0D, BaseValueSource.Default);
        await Assert.That(state.Changes.Count).IsEqualTo(FinalCoercionChanges);
        await Assert.That(state.Changes[2]).IsEqualTo(((object?)InheritedValue, (object?)0D));
        boundary.EndInit();
        owner.Children.Remove(boundary);
        var second = new StackPanel();
        _ = second.Children.Add(boundary);
        await CheckValue(child, 0D, BaseValueSource.Default);
        await Assert.That(state.Changes.Count).IsEqualTo(FinalCoercionChanges);
    }

    /// <summary>Coercion before closing a standalone boundary matches WPF's element-specific results.</summary>
    /// <param name="contentChild">Whether the child is a framework content element.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task StandaloneBoundaryCoercedBeforeClosing(bool contentChild)
    {
        var (boundary, child) = CreateStandaloneTree(contentChild);
        await CheckValue(child, InheritedValue, BaseValueSource.Inherited);
        var state = States.GetValue(child, static _ => new State());
        state.Changes.Clear();

        state.Limit = CoercionLimit;
        child.CoerceValue(ValueProperty);

        // A standalone FrameworkElement reports the inherited value again when read,
        // although its coercion raised the change callback.
        await CheckValue(child, contentChild ? CoercionLimit : InheritedValue, BaseValueSource.Inherited, coerced: contentChild);
        await Assert.That(state.Changes.Count).IsEqualTo(1);
        await Assert.That(state.Changes[0]).IsEqualTo(((object?)InheritedValue, (object?)CoercionLimit));

        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        await CheckValue(child, contentChild ? CoercionLimit : InheritedValue, BaseValueSource.Inherited, coerced: contentChild);
        await Assert.That(state.Changes.Count).IsEqualTo(1);

        state.Limit = double.PositiveInfinity;
        child.CoerceValue(ValueProperty);
        await CheckValue(child, InheritedValue, BaseValueSource.Inherited);
        await Assert.That(state.Changes.Count).IsEqualTo(contentChild ? TwoCoercionChanges : 1);
        if (contentChild)
        {
            await Assert.That(state.Changes[1]).IsEqualTo(((object?)CoercionLimit, (object?)InheritedValue));
        }

        boundary.EndInit();
    }

    /// <summary>Coercion and clear of a standalone pending child match WPF's element-specific results.</summary>
    /// <param name="contentChild">Whether the child is a framework content element.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task StandaloneUninitializedBoundaryCoercionAndClear(bool contentChild)
    {
        var (boundary, child) = CreateStandaloneTree(contentChild);
        await CheckValue(child, InheritedValue, BaseValueSource.Inherited);
        var state = States.GetValue(child, static _ => new State());
        state.Changes.Clear();
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        state.Limit = CoercionLimit;
        child.CoerceValue(ValueProperty);
        await CheckValue(child, contentChild ? CoercionLimit : InheritedValue, BaseValueSource.Inherited, coerced: contentChild);
        await Assert.That(state.Changes.Count).IsEqualTo(1);
        await Assert.That(state.Changes[0]).IsEqualTo(((object?)InheritedValue, (object?)CoercionLimit));
        state.Limit = double.PositiveInfinity;
        child.CoerceValue(ValueProperty);
        await CheckValue(child, InheritedValue, BaseValueSource.Inherited);
        await Assert.That(state.Changes.Count).IsEqualTo(contentChild ? TwoCoercionChanges : 1);
        if (contentChild)
        {
            await Assert.That(state.Changes[1]).IsEqualTo(((object?)CoercionLimit, (object?)InheritedValue));
        }

        child.ClearValue(ValueProperty);
        await CheckValue(child, contentChild ? 0D : InheritedValue, contentChild ? BaseValueSource.Default : BaseValueSource.Inherited);
        await Assert.That(state.Changes.Count).IsEqualTo(contentChild ? FinalCoercionChanges : TwoCoercionChanges);
        await Assert.That(state.Changes[^1]).IsEqualTo(((object?)InheritedValue, (object?)0D));
        boundary.EndInit();
    }

    /// <summary>Checks ordinary inherited coercion against the WPF oracle.</summary>
    /// <param name="contentChild">Whether the child is a framework content element.</param>
    /// <param name="setCurrent">Whether to request a current value instead of explicitly coercing.</param>
    /// <returns>The assertion task.</returns>
    private static async Task CheckOrdinaryInheritedCoercion(bool contentChild, bool setCurrent)
    {
        var (_, boundary, child, state) = CreateTree(contentChild);
        await CheckValue(child, InheritedValue, BaseValueSource.Inherited);
        await Assert.That(DependencyPropertyHelper.GetValueSource(child, ValueProperty).IsCurrent).IsFalse();
        state.CoercionInputs.Clear();
        state.Limit = CoercionLimit;
        if (setCurrent)
        {
            child.SetCurrentValue(ValueProperty, RequestedCurrentValue);
        }
        else
        {
            child.CoerceValue(ValueProperty);
        }

        await Assert.That(state.CoercionInputs.Count).IsEqualTo(1);
        await Assert.That(state.CoercionInputs[0]).IsEqualTo(setCurrent ? RequestedCurrentValue : InheritedValue);
        await CheckValue(child, contentChild ? CoercionLimit : InheritedValue, BaseValueSource.Inherited, coerced: contentChild);
        await Assert.That(DependencyPropertyHelper.GetValueSource(child, ValueProperty).IsCurrent).IsFalse();
        await Assert.That(state.Changes.Count).IsEqualTo(1);
        await Assert.That(state.Changes[0]).IsEqualTo(((object?)InheritedValue, (object?)CoercionLimit));

        state.CoercionInputs.Clear();
        child.ClearValue(ValueProperty);
        await Assert.That(state.CoercionInputs.Count).IsEqualTo(1);
        await Assert.That(state.CoercionInputs[0]).IsEqualTo(InheritedValue);
        await CheckValue(child, contentChild ? CoercionLimit : InheritedValue, BaseValueSource.Inherited, coerced: contentChild);
        await Assert.That(DependencyPropertyHelper.GetValueSource(child, ValueProperty).IsCurrent).IsFalse();
        await Assert.That(state.Changes.Count).IsEqualTo(contentChild ? 1 : TwoCoercionChanges);
        if (!contentChild)
        {
            await Assert.That(state.Changes[1]).IsEqualTo(((object?)InheritedValue, (object?)CoercionLimit));
        }

        state.Limit = double.PositiveInfinity;
        child.CoerceValue(ValueProperty);
        await CheckValue(child, InheritedValue, BaseValueSource.Inherited);
        await Assert.That(DependencyPropertyHelper.GetValueSource(child, ValueProperty).IsCurrent).IsFalse();
        await Assert.That(state.Changes.Count).IsEqualTo(TwoCoercionChanges);
        if (contentChild)
        {
            await Assert.That(state.Changes[1]).IsEqualTo(((object?)CoercionLimit, (object?)InheritedValue));
        }

        boundary.EndInit();
    }

    // The oracle's animation cases require the missing UIElement and ContentElement BeginAnimation APIs.
    /// <summary>Creates an attached tree with an observed initial inherited value.</summary>
    /// <param name="contentChild">Whether the child is a framework content element.</param>
    /// <returns>The owner, boundary, child and callback state.</returns>
    private static (StackPanel Owner, CallbackBoundary Boundary, DependencyObject Child, State State) CreateTree(bool contentChild)
    {
        var (boundary, child) = CreateStandaloneTree(contentChild);
        var owner = new StackPanel();
        _ = owner.Children.Add(boundary);
        _ = child.GetValue(ValueProperty);
        var state = States.GetValue(child, static _ => new State());
        state.Changes.Clear();
        return (owner, boundary, child, state);
    }

    /// <summary>Creates a pending boundary and its logical child.</summary>
    /// <param name="contentChild">Whether the child is a framework content element.</param>
    /// <returns>The boundary and child.</returns>
    private static (CallbackBoundary Boundary, DependencyObject Child) CreateStandaloneTree(bool contentChild)
    {
        var boundary = new CallbackBoundary();
        boundary.SetValue(ValueProperty, InheritedValue);
        boundary.BeginInit();
        DependencyObject child = contentChild ? new FlowDocument() : new Border();
        boundary.Add(child);
        return (boundary, child);
    }

    /// <summary>Checks the value, source, modifiers, and absence of a local value.</summary>
    /// <param name="child">The observed child.</param>
    /// <param name="expected">The expected effective value.</param>
    /// <param name="expectedSource">The expected base value source.</param>
    /// <param name="coerced">Whether coercion modifies the value.</param>
    /// <returns>The assertion task.</returns>
    private static async Task CheckValue(DependencyObject child, double expected, BaseValueSource expectedSource, bool coerced = false)
    {
        await Assert.That(child.GetValue(ValueProperty)).IsEqualTo(expected);
        var source = DependencyPropertyHelper.GetValueSource(child, ValueProperty);
        await Assert.That(source.BaseValueSource).IsEqualTo(expectedSource);
        await Assert.That(source.IsCoerced).IsEqualTo(coerced);
        await Assert.That(source.IsAnimated).IsFalse();
        await Assert.That(source.IsExpression).IsFalse();
        await Assert.That(child.ReadLocalValue(ValueProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Records coercion limits and property change notifications.</summary>
    private sealed class State
    {
        /// <summary>Gets or sets the current coercion limit.</summary>
        public double Limit { get; set; } = double.PositiveInfinity;

        /// <summary>Gets the changes in callback order.</summary>
        public List<(object? OldValue, object? NewValue)> Changes { get; } = [];

        /// <summary>Gets the inputs passed to the coercion callback.</summary>
        public List<double> CoercionInputs { get; } = [];
    }

    /// <summary>Exposes a logical child and the protected inheritance boundary setter.</summary>
    private sealed class CallbackBoundary : FrameworkElement
    {
        /// <summary>The published logical child.</summary>
        private DependencyObject? _child;

        /// <summary>Gets or sets the inheritance boundary behavior.</summary>
        public InheritanceBehavior Behavior { get => InheritanceBehavior; set => InheritanceBehavior = value; }

        /// <inheritdoc/>
        protected override IEnumerator LogicalChildren => (_child is null ? Array.Empty<DependencyObject>() : new[] { _child }).GetEnumerator();

        /// <summary>Attaches the logical child.</summary>
        /// <param name="child">The child to attach.</param>
        public void Add(DependencyObject child)
        {
            _child = child;
            AddLogicalChild(child);
        }
    }
}
