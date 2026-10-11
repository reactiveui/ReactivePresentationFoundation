// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows.Markup;
using DependsOnAttribute = System.Windows.Markup.DependsOnAttribute;

namespace RPF.Presentation.Tests;

/// <summary>Checks the canonical Condition API, defaults and assignment validation.</summary>
public sealed class ConditionContractTests
{
    /// <summary>A valid dimension used by property comparisons.</summary>
    private const double Dimension = 25D;

    /// <summary>The number of public constructor overloads.</summary>
    private const int ConstructorCount = 4;

    /// <summary>The named property source used by constructor assertions.</summary>
    private const string SourcePart = "part";

    /// <summary>The canonical mutually exclusive source diagnostic.</summary>
    private const string ConflictMessage = "Condition cannot use both Property and Binding.";

    /// <summary>The default instance and reflected public members match the reference assembly.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultsAndDeclaredMetadataMatchReference()
    {
        var condition = new Condition();
        var type = typeof(Condition);
        var property = type.GetProperty(nameof(Condition.Property))!;
        var binding = type.GetProperty(nameof(Condition.Binding))!;
        var source = type.GetProperty(nameof(Condition.SourceName))!;
        var value = type.GetProperty(nameof(Condition.Value))!;
        await Assert.That(type.IsSealed).IsTrue();
        await Assert.That(type.BaseType).IsEqualTo(typeof(object));
        await Assert.That(typeof(ISupportInitialize).IsAssignableFrom(type)).IsTrue();
        await Assert.That(type.GetConstructors().Length).IsEqualTo(ConstructorCount);
        await Assert.That(type.GetCustomAttribute<XamlSetMarkupExtensionAttribute>()?.XamlSetMarkupExtensionHandler)
            .IsEqualTo(nameof(Condition.ReceiveMarkupExtension));
        await Assert.That(type.GetCustomAttribute<XamlSetTypeConverterAttribute>()?.XamlSetTypeConverterHandler)
            .IsEqualTo(nameof(Condition.ReceiveTypeConverter));
        await Assert.That(condition.Property).IsNull();
        await Assert.That(condition.Binding).IsNull();
        await Assert.That(condition.SourceName).IsNull();
        await Assert.That(condition.Value).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(binding.PropertyType).IsEqualTo(typeof(BindingBase));
        await Assert.That(property.GetCustomAttribute<AmbientAttribute>()).IsNotNull();
        await Assert.That(property.GetCustomAttribute<DefaultValueAttribute>()!.Value).IsNull();
        await Assert.That(binding.GetCustomAttribute<DefaultValueAttribute>()!.Value).IsNull();
        await Assert.That(source.GetCustomAttribute<DefaultValueAttribute>()!.Value).IsNull();
        await Assert.That(source.GetCustomAttribute<AmbientAttribute>()).IsNull();
        await Assert.That(value.GetCustomAttribute<TypeConverterAttribute>()?.ConverterTypeName)
            .IsEqualTo(typeof(SetterTriggerConditionValueConverter).AssemblyQualifiedName);
        await Assert.That(value.GetCustomAttribute<DefaultValueAttribute>()).IsNull();
        await Assert.That(value.GetCustomAttribute<LocalizabilityAttribute>()).IsNull();
        await Assert.That(value.GetCustomAttributes(typeof(DependsOnAttribute), true).Length).IsEqualTo(0);
    }

    /// <summary>All public reference members retain canonical oblivious nullability.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReferenceMembersRetainObliviousNullability()
    {
        var context = new NullabilityInfoContext();
        foreach (var property in typeof(Condition).GetProperties())
        {
            await Assert.That(context.Create(property).ReadState).IsEqualTo(NullabilityState.Unknown);
            await Assert.That(context.Create(property).WriteState).IsEqualTo(NullabilityState.Unknown);
        }

        foreach (var constructor in typeof(Condition).GetConstructors())
        {
            foreach (var parameter in constructor.GetParameters())
            {
                await Assert.That(context.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
            }
        }
    }

    /// <summary>Constructors capture actual source identities and perform canonical ordered validation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstructorsValidateAndCaptureSources()
    {
        var property = new Condition(FrameworkElement.WidthProperty, Dimension);
        var named = new Condition(FrameworkElement.WidthProperty, Dimension, SourcePart);
        var binding = new Binding(nameof(FrameworkElement.Width));
        var bound = new Condition(binding, null!);
        var missingProperty = await Assert.That(static () => new Condition((DependencyProperty)null!, null!))
            .Throws<ArgumentNullException>();
        var missingBinding = await Assert.That(static () => new Condition((BindingBase)null!, null!))
            .Throws<ArgumentNullException>();
        var invalid = await Assert.That(static () => new Condition(FrameworkElement.WidthProperty, SourcePart))
            .Throws<ArgumentException>();
        var invalidMarkup = await Assert.That(static () => new Condition(FrameworkElement.WidthProperty, new NullExtension()))
            .Throws<ArgumentException>();
        await Assert.That(property.Property).IsSameReferenceAs(FrameworkElement.WidthProperty);
        await Assert.That(property.SourceName).IsNull();
        await Assert.That(named.SourceName).IsEqualTo(SourcePart);
        await Assert.That(bound.Binding).IsSameReferenceAs(binding);
        await Assert.That(bound.Value).IsNull();
        await Assert.That(missingProperty!.ParamName).IsEqualTo("conditionProperty");
        await Assert.That(missingBinding!.ParamName).IsEqualTo("binding");
        await Assert.That(invalid!.Message).IsEqualTo("'part' is not a valid value for property 'Width'.");
        await Assert.That(invalid.ParamName).IsNull();
        await Assert.That(invalidMarkup!.Message).IsEqualTo("'System.Windows.Markup.NullExtension' is not a valid value for property 'Width'.");
    }

    /// <summary>Opposite source assignments fail even when the proposed source is null.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceExclusivityChecksExistingSourceBeforeProposedValue()
    {
        var property = new Condition { Property = FrameworkElement.WidthProperty };
        var binding = new Condition { Binding = new Binding() };
        var first = await Assert.That(() => property.Binding = null!).Throws<InvalidOperationException>();
        var second = await Assert.That(() => binding.Property = null!).Throws<InvalidOperationException>();
        await Assert.That(first!.Message).IsEqualTo(ConflictMessage);
        await Assert.That(second!.Message).IsEqualTo(ConflictMessage);
        property.Property = null!;
        property.Binding = binding.Binding;
        binding.Binding = null!;
        binding.Property = FrameworkElement.WidthProperty;
        property.SourceName = string.Empty;
        property.SourceName = SourcePart;
        await Assert.That(property.SourceName).IsEqualTo(SourcePart);
        await Assert.That(binding.Property).IsSameReferenceAs(FrameworkElement.WidthProperty);
    }

    /// <summary>Markup extensions are rejected while literal null and UnsetValue remain valid assignments.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValuesRejectMarkupAndExpressionsWithoutNormalizingNullExtension()
    {
        var condition = new Condition();
        var expression = RuntimeHelpers.GetUninitializedObject(typeof(Expression));
        var nullExtension = await Assert.That(() => condition.Value = new NullExtension()).Throws<ArgumentException>();
        var dynamic = await Assert.That(() => condition.Value = new DynamicResourceExtension(SourcePart)).Throws<ArgumentException>();
        var binding = await Assert.That(() => condition.Value = new Binding()).Throws<ArgumentException>();
        var invalidExpression = await Assert.That(() => condition.Value = expression).Throws<ArgumentException>();
        await Assert.That(nullExtension!.Message).IsEqualTo("'NullExtension' is not a valid trigger condition.");
        await Assert.That(dynamic!.Message).IsEqualTo("'DynamicResourceExtension' is not a valid trigger condition.");
        await Assert.That(binding!.Message).IsEqualTo("'Binding' is not a valid trigger condition.");
        await Assert.That(invalidExpression!.Message).IsEqualTo("Expression type is not a valid trigger condition.");
        await Assert.That(nullExtension.ParamName).IsNull();
        await Assert.That(invalidExpression.ParamName).IsNull();
        await Assert.That(condition.Value).IsSameReferenceAs(DependencyProperty.UnsetValue);
        condition.Value = null!;
        await Assert.That(condition.Value).IsNull();
        condition.Value = DependencyProperty.UnsetValue;
        await Assert.That(condition.Value).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }
}
