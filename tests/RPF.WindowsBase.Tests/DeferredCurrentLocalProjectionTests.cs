// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks native current projection independently of preserved raw precedence sources.</summary>
public sealed class DeferredCurrentLocalProjectionTests
{
    /// <summary>The requested current input.</summary>
    private const string Current = "XYZ";

    /// <summary>The distinct coercion result.</summary>
    private const string Coerced = "CXYZ";

    /// <summary>Current projection covers default, style and expression sources without replacing any raw owner.</summary>
    /// <param name="source">The actual base source.</param>
    /// <param name="transform">Whether metadata returns a distinct coercion result.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("default", false)]
    [Arguments("default", true)]
    [Arguments("style", false)]
    [Arguments("style", true)]
    [Arguments("expression", false)]
    [Arguments("expression", true)]
    public async Task CurrentProjectionPreservesActualBaseSource(string source, bool transform)
    {
        var owner = new Owner { Transform = transform };
        LocalExpression? expression = null;
        if (source == "style")
        {
            owner.AssignStyle();
        }
        else if (source == "expression")
        {
            expression = new(owner);
            owner.AttachLocalExpression(Owner.TextProperty, expression);
        }

        owner.SetCurrentValue(Owner.TextProperty, Current);
        var hasLocalSource = owner.TryReadAcceptedLocalValueSource(Owner.TextProperty, out var sourceFlags);
        await Assert.That(hasLocalSource).IsEqualTo(expression is not null);
        if (hasLocalSource)
        {
            await Assert.That(sourceFlags.IsExpression).IsTrue();
            await Assert.That(sourceFlags.IsAnimated).IsFalse();
            await Assert.That(sourceFlags.IsCoerced).IsTrue();
            await Assert.That(sourceFlags.IsCurrent).IsEqualTo(!transform);
        }

        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(transform ? Coerced : Current);
        await Assert.That(owner.HasCurrentValueModifier(Owner.TextProperty)).IsEqualTo(!transform);
        await Assert.That(owner.HasCoercedValueModifier(Owner.TextProperty)).IsTrue();
        await Assert.That(owner.HasLocalValue(Owner.TextProperty)).IsEqualTo(expression is not null);
        await Assert.That(ReferenceEquals(owner.GetLocalExpression(Owner.TextProperty), expression)).IsTrue();
        await Assert.That(owner.Serialize()).IsEqualTo(!transform || expression is not null);
        var local = owner.ReadLocalValue(Owner.TextProperty);
        var entries = owner.GetLocalValueEnumerator();
        if (!transform)
        {
            await Assert.That(local).IsEqualTo(Current);
            await Assert.That(entries.Count).IsEqualTo(1);
            _ = entries.MoveNext();
            await Assert.That(entries.Current.Value).IsEqualTo(Current);
            return;
        }

        await Assert.That(ReferenceEquals(local, expression ?? DependencyProperty.UnsetValue)).IsTrue();
        await Assert.That(entries.Count).IsEqualTo(expression is null ? 0 : 1);
    }

    /// <summary>Provides real style and expression inputs with actual metadata coercion.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>The actual property.</summary>
        internal static readonly DependencyProperty TextProperty = DependencyProperty.Register(
            "ProjectedCurrentText",
            typeof(string),
            typeof(Owner),
            new(string.Empty, null, static (owner, value) => ((Owner)owner).Transform ? $"C{value}" : value));

        /// <summary>Gets or sets whether actual metadata transforms its input.</summary>
        internal bool Transform { get; set; }

        /// <summary>Reads native serialization eligibility.</summary>
        /// <returns>Whether this real source or current projection is serializable.</returns>
        internal bool Serialize() => ShouldSerializeProperty(TextProperty);

        /// <summary>Assigns an actual style source.</summary>
        internal void AssignStyle() => SetStyleValue(TextProperty, "style base");
    }

    /// <summary>Owns the actual raw local expression slot.</summary>
    /// <param name="owner">The expression target.</param>
    private sealed class LocalExpression(Owner owner) : Expression(owner)
    {
        /// <summary>Stores the genuine expression base.</summary>
        private object? _value = "expression base";

        /// <inheritdoc/>
        internal override bool UsesRawLocalStorage => true;

        /// <inheritdoc/>
        internal override bool HasAcceptedLocalBase => true;

        /// <inheritdoc/>
        internal override object? LocalBaseValue => _value;

        /// <inheritdoc/>
        internal override bool OwnsLocalProperty(DependencyProperty property) => ReferenceEquals(property, Owner.TextProperty);

        /// <inheritdoc/>
        internal override void InitializeLocalSource() => owner.SetExpressionValue(Owner.TextProperty, _value, this, BeginValueRequest(), false);

        /// <inheritdoc/>
        internal override void AcceptLocalBase(object? value) => _value = value;
    }
}
