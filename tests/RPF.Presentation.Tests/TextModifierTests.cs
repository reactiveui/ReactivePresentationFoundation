// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks the canonical text modifier extension contract.</summary>
public sealed class TextModifierTests
{
    /// <summary>The length assigned to an application modifier.</summary>
    private const int ModifierLength = 2;

    /// <summary>Derived modifiers retain run data while dispatching inherited members.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedModifierDispatchesAndKeepsRunSlots()
    {
        TestProperties properties = new();
        TestModifier modifier = new(ModifierLength, properties, properties, true, FlowDirection.RightToLeft);
        TextRun run = modifier;
        await Assert.That(run.Length).IsEqualTo(ModifierLength);
        await Assert.That(run.Properties).IsSameReferenceAs(properties);
        await Assert.That(run.CharacterBufferReference).IsEqualTo(default(CharacterBufferReference));
        await Assert.That(modifier.HasDirectionalEmbedding).IsTrue();
        await Assert.That(modifier.FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
        await Assert.That(modifier.ModifyProperties(properties)).IsSameReferenceAs(properties);
    }

    /// <summary>Nested modifiers compose by forwarding returned properties outward.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedModifiersComposeInScopeOrder()
    {
        TestProperties original = new();
        TestProperties innerResult = new();
        TestProperties outerResult = new();
        TestModifier inner = new(ModifierLength, innerResult, innerResult, false, FlowDirection.LeftToRight);
        TestModifier outer = new(ModifierLength, outerResult, outerResult, false, FlowDirection.LeftToRight);
        TextRunProperties modified = outer.ModifyProperties(inner.ModifyProperties(original));
        await Assert.That(inner.LastInput).IsSameReferenceAs(original);
        await Assert.That(outer.LastInput).IsSameReferenceAs(innerResult);
        await Assert.That(modified).IsSameReferenceAs(outerResult);
    }

    /// <summary>A null properties argument reaches the application override unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ModifyPropertiesForwardsNullDirectly()
    {
        TestProperties result = new();
        TestModifier modifier = new(ModifierLength, result, result, false, FlowDirection.LeftToRight);
        TextRunProperties modified = modifier.ModifyProperties(null);
        await Assert.That(modifier.LastInput is null).IsTrue();
        await Assert.That(modified).IsSameReferenceAs(result);
    }

    /// <summary>Reflection preserves the abstract run slots and sealed empty buffer getter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetadataPreservesAbstractSlotsAndIdentity()
    {
        PropertyInfo buffer = typeof(TextModifier).GetProperty(nameof(TextModifier.CharacterBufferReference))!;
        PropertyInfo length = typeof(TextModifier).GetProperty(nameof(TextModifier.Length))!;
        PropertyInfo properties = typeof(TextModifier).GetProperty(nameof(TextModifier.Properties))!;
        MethodInfo getter = buffer.GetMethod!;
        await Assert.That(getter.IsFinal).IsTrue();
        await Assert.That(length.GetMethod!.IsAbstract).IsTrue();
        await Assert.That(properties.GetMethod!.IsAbstract).IsTrue();
        await Assert.That(typeof(TextModifier).BaseType).IsEqualTo(typeof(TextRun));
        await Assert.That(typeof(TextModifier).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null) is not null).IsTrue();
        var modification = typeof(TextModifier).GetMethod(nameof(TextModifier.ModifyProperties))!;
        await Assert.That(modification.IsAbstract).IsTrue();
    }

    /// <summary>Supplies an application-defined modifier with retained run and mapping data.</summary>
    /// <param name="length">The supplied run length.</param>
    /// <param name="properties">The run properties exposed by the modifier.</param>
    /// <param name="result">The properties returned from modification.</param>
    /// <param name="hasDirectionalEmbedding">Whether the modifier embeds directional text.</param>
    /// <param name="flowDirection">The configured flow direction.</param>
    private sealed class TestModifier(int length, TextRunProperties properties, TextRunProperties result, bool hasDirectionalEmbedding, FlowDirection flowDirection) : TextModifier
    {
        /// <summary>Gets the properties passed to the most recent modification call.</summary>
        public TextRunProperties? LastInput { get; private set; }

        /// <inheritdoc/>
        public override int Length => length;

        /// <inheritdoc/>
        public override TextRunProperties Properties => properties;

        /// <inheritdoc/>
        public override bool HasDirectionalEmbedding => hasDirectionalEmbedding;

        /// <inheritdoc/>
        public override FlowDirection FlowDirection => flowDirection;

        /// <inheritdoc/>
        public override TextRunProperties ModifyProperties(TextRunProperties? properties)
        {
            LastInput = properties;
            return result;
        }
    }

    /// <summary>Supplies concrete properties required by the abstract application contract.</summary>
    private sealed class TestProperties : TextRunProperties
    {
        /// <summary>The em size used by test properties.</summary>
        private const double EmSize = 11;

        /// <inheritdoc/>
        public override Typeface Typeface { get; } = new("Example");

        /// <inheritdoc/>
        public override double FontRenderingEmSize => EmSize;

        /// <inheritdoc/>
        public override double FontHintingEmSize => EmSize;

        /// <inheritdoc/>
        public override TextDecorationCollection TextDecorations { get; } = new();

        /// <inheritdoc/>
        public override Brush ForegroundBrush => Brushes.Black;

        /// <inheritdoc/>
        public override Brush BackgroundBrush => Brushes.Transparent;

        /// <inheritdoc/>
        public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;

        /// <inheritdoc/>
        public override TextEffectCollection TextEffects { get; } = new();
    }
}
