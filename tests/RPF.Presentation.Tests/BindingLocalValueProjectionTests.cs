// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks local binding identities independently of effective producer values.</summary>
public sealed class BindingLocalValueProjectionTests
{
    /// <summary>Identifies a genuine current modifier.</summary>
    private const string CurrentValue = "current";

    /// <summary>Identifies the distinct metadata result.</summary>
    private const string CoercedValue = "coerced";

    /// <summary>Identifies the next explicit source transfer.</summary>
    private const string UpdatedValue = "updated";

    /// <summary>Local reads retain the expression or current modifier without evaluating the producer.</summary>
    /// <param name="current">Whether a genuine current modifier is installed.</param>
    /// <param name="unresolved">Whether the binding path has no producer value.</param>
    /// <returns>The asynchronous assertions after owner-thread observations.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task LocalReadsExposeOwnedIdentityWithoutSourceCallbacks(bool current, bool unresolved)
    {
        var owner = new Owner();
        var source = new Source();
        var path = unresolved ? "Missing" : nameof(Source.Value);
        var expression = BindingOperations.SetBinding(owner, Owner.ValueProperty, new Binding(path) { Source = source });
        if (current)
        {
            owner.SetCurrentValue(Owner.ValueProperty, CurrentValue);
        }

        source.Reads = 0;
        source.ThrowOnRead = true;
        var local = owner.ReadLocalValue(Owner.ValueProperty);
        var enumerator = owner.GetLocalValueEnumerator();
        object? enumerated = null;
        var matches = 0;
        while (enumerator.MoveNext())
        {
            if (enumerator.Current.Property != Owner.ValueProperty)
            {
                continue;
            }

            enumerated = enumerator.Current.Value;
            matches++;
        }

        object expected = current ? CurrentValue : expression;
        var reads = source.Reads;
        await Assert.That(local).IsSameReferenceAs(expected);
        await Assert.That(enumerated).IsSameReferenceAs(expected);
        await Assert.That(matches).IsEqualTo(1);
        await Assert.That(reads).IsEqualTo(0);
    }

    /// <summary>Consuming current through metadata restores the expression's local identity.</summary>
    /// <returns>The asynchronous assertions after owner-thread observations.</returns>
    [Test]
    public async Task CoercedCurrentExposesBindingExpression()
    {
        var owner = new Owner();
        var source = new Source();
        var expression = BindingOperations.SetBinding(owner, Owner.ValueProperty, new Binding(nameof(Source.Value)) { Source = source });
        owner.Coerce = true;
        owner.SetCurrentValue(Owner.ValueProperty, CurrentValue);
        source.Reads = 0;
        source.ThrowOnRead = true;
        var local = owner.ReadLocalValue(Owner.ValueProperty);
        var enumerated = ReadEntry(owner.GetLocalValueEnumerator(), Owner.ValueProperty);
        var effective = owner.GetValue(Owner.ValueProperty);
        var reads = source.Reads;

        await Assert.That(local).IsSameReferenceAs(expression);
        await Assert.That(enumerated).IsSameReferenceAs(expression);
        await Assert.That(effective).IsEqualTo(CoercedValue);
        await Assert.That(reads).IsEqualTo(0);
    }

    /// <summary>A new source transfer retires current without replacing the binding expression.</summary>
    /// <returns>The asynchronous assertions after owner-thread observations.</returns>
    [Test]
    public async Task SourceTransferRestoresExpressionIdentity()
    {
        var owner = new Owner();
        var source = new Source();
        var expression = BindingOperations.SetBinding(owner, Owner.ValueProperty, new Binding(nameof(Source.Value)) { Source = source });
        owner.SetCurrentValue(Owner.ValueProperty, CurrentValue);
        source.Result = UpdatedValue;
        expression.UpdateTarget();
        source.Reads = 0;
        source.ThrowOnRead = true;
        var local = owner.ReadLocalValue(Owner.ValueProperty);
        var enumerated = ReadEntry(owner.GetLocalValueEnumerator(), Owner.ValueProperty);
        var effective = owner.GetValue(Owner.ValueProperty);
        var reads = source.Reads;

        await Assert.That(local).IsSameReferenceAs(expression);
        await Assert.That(enumerated).IsSameReferenceAs(expression);
        await Assert.That(effective).IsEqualTo(UpdatedValue);
        await Assert.That(reads).IsEqualTo(0);
    }

    /// <summary>An already captured enumerator retains its binding when the owner replaces that local slot.</summary>
    /// <returns>The asynchronous assertions after owner-thread observations.</returns>
    [Test]
    public async Task CapturedEnumeratorRetainsReplacedExpression()
    {
        var owner = new Owner();
        var source = new Source();
        var expression = BindingOperations.SetBinding(owner, Owner.ValueProperty, new Binding(nameof(Source.Value)) { Source = source });
        var snapshot = owner.GetLocalValueEnumerator();
        owner.SetValue(Owner.ValueProperty, UpdatedValue);
        var captured = ReadEntry(snapshot, Owner.ValueProperty);
        var local = owner.ReadLocalValue(Owner.ValueProperty);

        await Assert.That(captured).IsSameReferenceAs(expression);
        await Assert.That(local).IsEqualTo(UpdatedValue);
    }

    /// <summary>An installed disposed expression remains the local identity while its producer is detached.</summary>
    /// <returns>The asynchronous assertions after owner-thread observations.</returns>
    [Test]
    public async Task DisposedInstalledExpressionRetainsLocalIdentity()
    {
        var owner = new Owner();
        var source = new Source();
        var expression = BindingOperations.SetBinding(owner, Owner.ValueProperty, new Binding(nameof(Source.Value)) { Source = source });
        expression.Dispose();
        source.Reads = 0;
        source.ThrowOnRead = true;
        var local = owner.ReadLocalValue(Owner.ValueProperty);
        var enumerated = ReadEntry(owner.GetLocalValueEnumerator(), Owner.ValueProperty);
        var reads = source.Reads;

        await Assert.That(local).IsSameReferenceAs(expression);
        await Assert.That(enumerated).IsSameReferenceAs(expression);
        await Assert.That(reads).IsEqualTo(0);
    }

    /// <summary>A template binding does not create a local expression slot.</summary>
    /// <param name="current">Whether an independent current modifier creates a projected local entry.</param>
    /// <returns>The asynchronous assertions after owner-thread observations.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TemplateBindingIsExcludedFromLocalExpressions(bool current)
    {
        var owner = new Owner();
        var source = new Source();
        _ = owner.SetTemplateBinding(Owner.ValueProperty, new(nameof(Source.Value)) { Source = source });
        if (current)
        {
            owner.SetCurrentValue(Owner.ValueProperty, CurrentValue);
        }

        source.Reads = 0;
        source.ThrowOnRead = true;
        var local = owner.ReadLocalValue(Owner.ValueProperty);
        var enumerated = ReadEntry(owner.GetLocalValueEnumerator(), Owner.ValueProperty);
        object expected = current ? CurrentValue : DependencyProperty.UnsetValue;
        var reads = source.Reads;

        await Assert.That(local).IsSameReferenceAs(expected);
        await Assert.That(enumerated).IsSameReferenceAs(expected);
        await Assert.That(reads).IsEqualTo(0);
    }

    /// <summary>A binding which declines transfer still owns its expression slot.</summary>
    /// <param name="current">Whether a separate current modifier supplies the projected value.</param>
    /// <returns>The asynchronous assertions after owner-thread observations.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnpublishedBindingRetainsLocalEntry(bool current)
    {
        var owner = new Owner();
        var expression = BindingOperations.SetBinding(owner, Owner.ValueProperty, new Binding { Source = Binding.DoNothing });
        if (current)
        {
            owner.SetCurrentValue(Owner.ValueProperty, CurrentValue);
        }

        var local = owner.ReadLocalValue(Owner.ValueProperty);
        var enumerated = ReadEntry(owner.GetLocalValueEnumerator(), Owner.ValueProperty);
        object expected = current ? CurrentValue : expression;

        await Assert.That(local).IsSameReferenceAs(expected);
        await Assert.That(enumerated).IsSameReferenceAs(expected);
    }

    /// <summary>Local binding projection includes a different property's current-only entry.</summary>
    /// <returns>The asynchronous assertions after owner-thread observations.</returns>
    [Test]
    public async Task BindingEnumerationIncludesIndependentCurrentOnlyValue()
    {
        var owner = new Owner();
        var source = new Source();
        var expression = BindingOperations.SetBinding(owner, Owner.ValueProperty, new Binding(nameof(Source.Value)) { Source = source });
        owner.SetCurrentValue(Owner.OtherProperty, CurrentValue);
        source.Reads = 0;
        source.ThrowOnRead = true;
        var snapshot = owner.GetLocalValueEnumerator();
        var bound = ReadEntry(snapshot, Owner.ValueProperty);
        var current = ReadEntry(snapshot, Owner.OtherProperty);
        var reads = source.Reads;

        await Assert.That(bound).IsSameReferenceAs(expression);
        await Assert.That(current).IsEqualTo(CurrentValue);
        await Assert.That(reads).IsEqualTo(0);
    }

    /// <summary>Reads a captured local entry without looking up the owner's live binding map.</summary>
    /// <param name="enumerator">The captured enumeration.</param>
    /// <param name="property">The observed property.</param>
    /// <returns>The captured value, or the unset sentinel when absent.</returns>
    private static object? ReadEntry(LocalValueEnumerator enumerator, DependencyProperty property)
    {
        while (enumerator.MoveNext())
        {
            if (enumerator.Current.Property == property)
            {
                return enumerator.Current.Value;
            }
        }

        return DependencyProperty.UnsetValue;
    }

    /// <summary>Provides a real framework-element binding target.</summary>
    private sealed class Owner : FrameworkElement
    {
        /// <summary>Identifies the observed string.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "LocalProjection",
            typeof(string),
            typeof(Owner),
            new("default", null, static (owner, value) => ((Owner)owner).Coerce ? CoercedValue : value));

        /// <summary>Identifies an independent current-only slot.</summary>
        internal static readonly DependencyProperty OtherProperty = DependencyProperty.Register("OtherLocalProjection", typeof(string), typeof(Owner));

        /// <summary>Gets or sets whether metadata supplies a distinct result.</summary>
        internal bool Coerce { get; set; }
    }

    /// <summary>Exposes accidental producer evaluation during local inspection.</summary>
    private sealed class Source
    {
        /// <summary>Gets the producer result.</summary>
        public string Value
        {
            get
            {
                Reads++;
                return ThrowOnRead ? throw new InvalidOperationException("Local inspection evaluated the source.") : Result;
            }
        }

        /// <summary>Gets or sets actual getter calls.</summary>
        internal int Reads { get; set; }

        /// <summary>Gets or sets whether inspection would fail if it evaluates the source.</summary>
        internal bool ThrowOnRead { get; set; }

        /// <summary>Gets or sets the independently transferred producer result.</summary>
        internal string Result { get; set; } = "bound";
    }
}
