// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the shared WPF line-height and stacking dependency-property contracts.</summary>
public sealed class TextBlockLineHeightPropertyTests
{
    /// <summary>The inclusive WPF line-height minimum, one ideal unit.</summary>
    private const double MinimumHeight = 1.0 / 300;

    /// <summary>The inclusive WPF line-height maximum.</summary>
    private const double MaximumHeight = 160_000;

    /// <summary>A normal local height used when checking failed writes.</summary>
    private const double LocalHeight = 24;

    /// <summary>Verifies shared identity, original owner, defaults and inherited layout metadata.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OwnersShareCanonicalPropertiesAndMetadata()
    {
        await Assert.That(TextBlock.LineHeightProperty).IsSameReferenceAs(Block.LineHeightProperty);
        await Assert.That(FlowDocument.LineHeightProperty).IsSameReferenceAs(Block.LineHeightProperty);
        await Assert.That(TextBlock.LineStackingStrategyProperty).IsSameReferenceAs(Block.LineStackingStrategyProperty);
        await Assert.That(FlowDocument.LineStackingStrategyProperty).IsSameReferenceAs(Block.LineStackingStrategyProperty);
        await Assert.That(Block.LineHeightProperty.OwnerType).IsEqualTo(typeof(Block));
        await Assert.That(Block.LineHeightProperty.Name).IsEqualTo(nameof(Block.LineHeight));
        await Assert.That(Block.LineHeightProperty.PropertyType).IsEqualTo(typeof(double));
        await Assert.That(Block.LineStackingStrategyProperty.OwnerType).IsEqualTo(typeof(Block));
        await Assert.That(Block.LineStackingStrategyProperty.Name).IsEqualTo(nameof(Block.LineStackingStrategy));
        await Assert.That(Block.LineStackingStrategyProperty.PropertyType).IsEqualTo(typeof(LineStackingStrategy));
        foreach (var owner in (Type[])[typeof(Block), typeof(TextBlock), typeof(FlowDocument)])
        {
            var height = (FrameworkPropertyMetadata)Block.LineHeightProperty.GetMetadata(owner);
            var stacking = (FrameworkPropertyMetadata)Block.LineStackingStrategyProperty.GetMetadata(owner);
            await Assert.That(double.IsNaN((double)height.DefaultValue!)).IsTrue();
            await Assert.That(stacking.DefaultValue).IsEqualTo(LineStackingStrategy.MaxHeight);
            foreach (var value in (FrameworkPropertyMetadata[])[height, stacking])
            {
                await Assert.That(value.AffectsMeasure).IsTrue();
                await Assert.That(value.AffectsRender).IsTrue();
                await Assert.That(value.Inherits).IsTrue();
                await Assert.That(value.AffectsArrange).IsFalse();
                await Assert.That(value.AffectsParentMeasure).IsFalse();
                await Assert.That(value.AffectsParentArrange).IsFalse();
            }
        }

        await Assert.That(double.IsNaN(new Paragraph().LineHeight)).IsTrue();
        await Assert.That(double.IsNaN(new TextBlock().LineHeight)).IsTrue();
        await Assert.That(double.IsNaN(new FlowDocument().LineHeight)).IsTrue();
        await Assert.That(new Paragraph().LineStackingStrategy).IsEqualTo(LineStackingStrategy.MaxHeight);
        await Assert.That(new TextBlock().LineStackingStrategy).IsEqualTo(LineStackingStrategy.MaxHeight);
        await Assert.That(new FlowDocument().LineStackingStrategy).IsEqualTo(LineStackingStrategy.MaxHeight);
    }

    /// <summary>Accepts automatic height and the exact documented inclusive boundaries on every owner.</summary>
    /// <param name="height">A valid height.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(double.NaN)]
    [Arguments(MinimumHeight)]
    [Arguments(LocalHeight)]
    [Arguments(MaximumHeight)]
    public async Task ValidHeightRoundTripsAcrossEveryOwnerAndAttachedAccessor(double height)
    {
        var paragraph = new Paragraph { LineHeight = height };
        var text = new TextBlock { LineHeight = height };
        var document = new FlowDocument { LineHeight = height };
        var attached = new DependencyObject();
        Block.SetLineHeight(attached, height);
        await Assert.That(paragraph.LineHeight).IsEqualTo(height);
        await Assert.That(text.LineHeight).IsEqualTo(height);
        await Assert.That(document.LineHeight).IsEqualTo(height);
        await Assert.That(TextBlock.GetLineHeight(attached)).IsEqualTo(height);
        TextBlock.SetLineHeight(attached, height);
        await Assert.That(Block.GetLineHeight(attached)).IsEqualTo(height);
    }

    /// <summary>Rejects finite out-of-range values and both infinities without changing local values.</summary>
    /// <param name="height">An invalid height.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(0.0)]
    [Arguments(-1.0)]
    [Arguments(MinimumHeight / 2)]
    [Arguments(MaximumHeight + 1)]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.NegativeInfinity)]
    public async Task InvalidHeightPreservesPreviousValue(double height)
    {
        var paragraph = new Paragraph { LineHeight = LocalHeight };
        var text = new TextBlock { LineHeight = LocalHeight };
        var document = new FlowDocument { LineHeight = LocalHeight };
        await Assert.That(() => paragraph.LineHeight = height).Throws<ArgumentException>();
        await Assert.That(() => text.LineHeight = height).Throws<ArgumentException>();
        await Assert.That(() => document.LineHeight = height).Throws<ArgumentException>();
        await Assert.That(() => Block.SetLineHeight(text, height)).Throws<ArgumentException>();
        await Assert.That(() => TextBlock.SetLineHeight(text, height)).Throws<ArgumentException>();
        await Assert.That(() => text.SetValue(TextBlock.LineHeightProperty, height)).Throws<ArgumentException>();
        await Assert.That(paragraph.LineHeight).IsEqualTo(LocalHeight);
        await Assert.That(text.LineHeight).IsEqualTo(LocalHeight);
        await Assert.That(document.LineHeight).IsEqualTo(LocalHeight);
    }

    /// <summary>Accepts precisely the two canonical stacking strategies.</summary>
    /// <param name="strategy">A defined strategy.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(LineStackingStrategy.BlockLineHeight)]
    [Arguments(LineStackingStrategy.MaxHeight)]
    public async Task ValidStackingRoundTripsAcrossOwners(LineStackingStrategy strategy)
    {
        var paragraph = new Paragraph { LineStackingStrategy = strategy };
        var text = new TextBlock { LineStackingStrategy = strategy };
        var document = new FlowDocument { LineStackingStrategy = strategy };
        var attached = new DependencyObject();
        Block.SetLineStackingStrategy(attached, strategy);
        await Assert.That(TextBlock.GetLineStackingStrategy(attached)).IsEqualTo(strategy);
        TextBlock.SetLineStackingStrategy(attached, strategy);
        await Assert.That(Block.GetLineStackingStrategy(attached)).IsEqualTo(strategy);
        await Assert.That(paragraph.LineStackingStrategy).IsEqualTo(strategy);
        await Assert.That(text.LineStackingStrategy).IsEqualTo(strategy);
        await Assert.That(document.LineStackingStrategy).IsEqualTo(strategy);
    }

    /// <summary>Rejects undefined strategies through wrappers and direct dependency-property writes.</summary>
    /// <param name="value">An undefined enum value.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(-1)]
    [Arguments(2)]
    [Arguments(int.MinValue)]
    [Arguments(int.MaxValue)]
    public async Task InvalidStackingPreservesPreviousValue(int value)
    {
        var strategy = (LineStackingStrategy)value;
        var paragraph = new Paragraph { LineStackingStrategy = LineStackingStrategy.BlockLineHeight };
        var text = new TextBlock { LineStackingStrategy = LineStackingStrategy.BlockLineHeight };
        var document = new FlowDocument { LineStackingStrategy = LineStackingStrategy.BlockLineHeight };
        await Assert.That(() => paragraph.LineStackingStrategy = strategy).Throws<ArgumentException>();
        await Assert.That(() => text.LineStackingStrategy = strategy).Throws<ArgumentException>();
        await Assert.That(() => document.LineStackingStrategy = strategy).Throws<ArgumentException>();
        await Assert.That(() => Block.SetLineStackingStrategy(text, strategy)).Throws<ArgumentException>();
        await Assert.That(() => TextBlock.SetLineStackingStrategy(text, strategy)).Throws<ArgumentException>();
        await Assert.That(() => text.SetValue(TextBlock.LineStackingStrategyProperty, strategy)).Throws<ArgumentException>();
        await Assert.That(paragraph.LineStackingStrategy).IsEqualTo(LineStackingStrategy.BlockLineHeight);
        await Assert.That(text.LineStackingStrategy).IsEqualTo(LineStackingStrategy.BlockLineHeight);
        await Assert.That(document.LineStackingStrategy).IsEqualTo(LineStackingStrategy.BlockLineHeight);
    }

    /// <summary>Checks exact public accessor shape and WPF's legacy reference annotations.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AccessorsFieldsAndLengthConvertersMatchWpfShape()
    {
        string[] properties = [nameof(Block.LineHeight), nameof(Block.LineStackingStrategy)];
        NullabilityInfoContext context = new();
        foreach (var owner in (Type[])[typeof(Block), typeof(TextBlock), typeof(FlowDocument)])
        {
            foreach (var name in properties)
            {
                var property = owner.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
                await Assert.That(property.CanRead).IsTrue();
                await Assert.That(property.CanWrite).IsTrue();
                if (name == nameof(Block.LineHeight))
                {
                    await Assert.That(property.GetCustomAttribute<TypeConverterAttribute>()!.ConverterTypeName).IsEqualTo(typeof(LengthConverter).AssemblyQualifiedName);
                }

                var field = owner.GetField($"{name}Property", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)!;
                await Assert.That(field.IsInitOnly).IsTrue();
                await Assert.That(field.FieldType).IsEqualTo(typeof(DependencyProperty));
                await Assert.That(context.Create(field).ReadState).IsEqualTo(NullabilityState.Unknown);
            }
        }
    }

    /// <summary>Checks attached methods, converters, legacy parameter metadata and absent FlowDocument wrappers.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AttachedAccessorsMatchWpfShape()
    {
        string[] properties = [nameof(Block.LineHeight), nameof(Block.LineStackingStrategy)];
        NullabilityInfoContext context = new();
        foreach (var owner in (Type[])[typeof(Block), typeof(TextBlock)])
        {
            foreach (var name in properties)
            {
                var getter = owner.GetMethod($"Get{name}", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)!;
                var setter = owner.GetMethod($"Set{name}", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)!;
                await Assert.That(getter.GetParameters().Length).IsEqualTo(1);
                const int SetterParameters = 2;
                await Assert.That(setter.GetParameters().Length).IsEqualTo(SetterParameters);
                await Assert.That(getter.GetParameters()[0].ParameterType).IsEqualTo(typeof(DependencyObject));
                await Assert.That(getter.GetParameters()[0].Name).IsEqualTo("element");
                await Assert.That(setter.GetParameters()[0].ParameterType).IsEqualTo(typeof(DependencyObject));
                await Assert.That(setter.ReturnType).IsEqualTo(typeof(void));
                await Assert.That(setter.GetParameters()[1].ParameterType).IsEqualTo(getter.ReturnType);
                await Assert.That(getter.ReturnType).IsEqualTo(name == nameof(Block.LineHeight) ? typeof(double) : typeof(LineStackingStrategy));
                await Assert.That(context.Create(getter.GetParameters()[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
                await Assert.That(context.Create(setter.GetParameters()[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
                foreach (var attribute in getter.GetCustomAttributes())
                {
                    await Assert.That(attribute.GetType().Name.StartsWith("AttachedPropertyBrowsable", StringComparison.Ordinal)).IsFalse();
                }

                if (name == nameof(Block.LineHeight))
                {
                    await Assert.That(getter.GetCustomAttribute<TypeConverterAttribute>()!.ConverterTypeName).IsEqualTo(typeof(LengthConverter).AssemblyQualifiedName);
                }
            }
        }

        foreach (var name in properties)
        {
            await Assert.That(typeof(FlowDocument).GetMethod($"Get{name}", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)).IsNull();
            await Assert.That(typeof(FlowDocument).GetMethod($"Set{name}", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)).IsNull();
        }
    }

    /// <summary>Checks each attached accessor rejects null with the canonical parameter name.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AttachedAccessorsRejectNullElement()
    {
        Action[] calls =
        [
            static () => Block.GetLineHeight(null!),
            static () => Block.SetLineHeight(null!, LocalHeight),
            static () => TextBlock.GetLineHeight(null!),
            static () => TextBlock.SetLineHeight(null!, LocalHeight),
            static () => Block.GetLineStackingStrategy(null!),
            static () => Block.SetLineStackingStrategy(null!, LineStackingStrategy.MaxHeight),
            static () => TextBlock.GetLineStackingStrategy(null!),
            static () => TextBlock.SetLineStackingStrategy(null!, LineStackingStrategy.MaxHeight),
        ];
        foreach (var call in calls)
        {
            Exception? failure = null;
            try
            {
                call();
            }
            catch (ArgumentNullException error)
            {
                failure = error;
            }

            await Assert.That(failure is ArgumentNullException { ParamName: "element" }).IsTrue();
        }
    }

    /// <summary>Inherited values cross an ordinary logical parent, with local NaN and enum resets.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AttachedValuesInheritAndClearRestoresTheNearestSource()
    {
        var run = new Run("child");
        var text = new TextBlock(run);
        var parent = new Border { Child = text };
        Block.SetLineHeight(parent, LocalHeight);
        TextBlock.SetLineStackingStrategy(parent, LineStackingStrategy.BlockLineHeight);
        await Assert.That(text.LineHeight).IsEqualTo(LocalHeight);
        await Assert.That(Block.GetLineHeight(run)).IsEqualTo(LocalHeight);
        await Assert.That(text.LineStackingStrategy).IsEqualTo(LineStackingStrategy.BlockLineHeight);
        text.LineHeight = double.NaN;
        text.LineStackingStrategy = LineStackingStrategy.MaxHeight;
        await Assert.That(double.IsNaN(Block.GetLineHeight(run))).IsTrue();
        await Assert.That(Block.GetLineStackingStrategy(run)).IsEqualTo(LineStackingStrategy.MaxHeight);
        text.ClearValue(TextBlock.LineHeightProperty);
        text.ClearValue(TextBlock.LineStackingStrategyProperty);
        await Assert.That(text.LineHeight).IsEqualTo(LocalHeight);
        await Assert.That(Block.GetLineStackingStrategy(run)).IsEqualTo(LineStackingStrategy.BlockLineHeight);
        parent.ClearValue(Block.LineHeightProperty);
        parent.ClearValue(Block.LineStackingStrategyProperty);
        await Assert.That(double.IsNaN(text.LineHeight)).IsTrue();
        await Assert.That(text.LineStackingStrategy).IsEqualTo(LineStackingStrategy.MaxHeight);
    }
}
