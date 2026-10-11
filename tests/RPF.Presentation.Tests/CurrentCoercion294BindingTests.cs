// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.Presentation.Tests;

/// <summary>Checks native restoration of a captured expression without reviving its detached binding subscriptions.</summary>
[NotInParallel]
public sealed class CurrentCoercion294BindingTests
{
    /// <summary>The accepted source value before the nested local overwrite.</summary>
    private const int Raw = 3;

    /// <summary>The current modifier present before the outer operation.</summary>
    private const int Prior = 7;

    /// <summary>The outer current proposal.</summary>
    private const int Outer = 8;

    /// <summary>The nested raw assignment.</summary>
    private const int Nested = 9;

    /// <summary>The distinct metadata coercion result.</summary>
    private const int Coerced = 10;

    /// <summary>The later source notification that must no longer transfer.</summary>
    private const int Changed = 11;

    /// <summary>The captured expression returns as a detached raw source while its real base survives repeated recoercion.</summary>
    /// <param name="distinct">Whether coercion consumes the current proposal.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RestoredDetachedBindingRetainsRawBaseWithoutReattaching(bool distinct)
    {
        var owner = new Owner();
        var source = new Source();
        var expression = BindingOperations.SetBinding(owner, Owner.ValueProperty, new Binding(nameof(Source.Value)) { Source = source });
        owner.SetCurrentValue(Owner.ValueProperty, Prior);
        owner.Coercing = value =>
        {
            owner.Coercing = null;
            owner.SetValue(Owner.ValueProperty, Nested);
            return distinct ? Coerced : value;
        };
        owner.SetCurrentValue(Owner.ValueProperty, Outer);
        await Assert.That(BindingOperations.GetBindingExpression(owner, Owner.ValueProperty)).IsSameReferenceAs(expression);
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(distinct ? Coerced : Outer);
        await AssertLocal(owner, expression, distinct);
        source.Value = Changed;
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(distinct ? Coerced : Outer);
        owner.CoerceValue(Owner.ValueProperty);
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(distinct ? Raw : Outer);
        owner.CoerceValue(Owner.ValueProperty);
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(distinct ? Raw : Outer);
        await AssertLocal(owner, expression, distinct);
        await Assert.That(BindingOperations.GetBindingExpression(owner, Owner.ValueProperty)).IsSameReferenceAs(expression);
    }

    /// <summary>Checks native local projection separately from the effective cache and real expression identity.</summary>
    /// <param name="owner">The receiving dependency object.</param>
    /// <param name="expression">The original detached expression.</param>
    /// <param name="distinct">Whether the original proposal was consumed by coercion.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    private static async Task AssertLocal(Owner owner, BindingExpressionBase expression, bool distinct)
    {
        if (distinct)
        {
            await Assert.That(owner.ReadLocalValue(Owner.ValueProperty)).IsSameReferenceAs(expression);
        }
        else
        {
            await Assert.That(owner.ReadLocalValue(Owner.ValueProperty)).IsEqualTo(Outer);
        }
    }

    /// <summary>Provides a real application metadata callback.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>The binding target.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value",
            typeof(int),
            typeof(Owner),
            new(0, null, static (owner, value) => ((Owner)owner).Coercing?.Invoke(value) ?? value));

        /// <summary>Gets or sets the one-shot application callback.</summary>
        internal Func<object, object>? Coercing { get; set; }
    }

    /// <summary>Publishes genuine source notifications after the binding has detached.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the source value.</summary>
        public int Value
        {
            get => field;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        } = Raw;
    }
}
