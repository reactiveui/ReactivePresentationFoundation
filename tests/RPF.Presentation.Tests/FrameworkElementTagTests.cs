// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies the source-compatible Tag API and dependency-property behavior on real elements.</summary>
public sealed class FrameworkElementTagTests
{
    /// <summary>Tag has the canonical owner, object type, null default and framework metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IdentityAndMetadataMatchCanonicalContract()
    {
        var property = FrameworkElement.TagProperty;
        var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(Border));
        var element = new Border();
        await Assert.That(property.Name).IsEqualTo(nameof(FrameworkElement.Tag));
        await Assert.That(property.OwnerType).IsEqualTo(typeof(FrameworkElement));
        await Assert.That(property.PropertyType).IsEqualTo(typeof(object));
        await Assert.That(property.ReadOnly).IsFalse();
        await Assert.That(element.Tag).IsNull();
        await Assert.That(metadata.DefaultValue).IsNull();
        await Assert.That(metadata.PropertyChangedCallback).IsNull();
        await Assert.That(metadata.CoerceValueCallback).IsNull();
        await Assert.That(metadata.AffectsMeasure).IsFalse();
        await Assert.That(metadata.AffectsArrange).IsFalse();
        await Assert.That(metadata.AffectsRender).IsFalse();
        await Assert.That(metadata.AffectsParentMeasure).IsFalse();
        await Assert.That(metadata.AffectsParentArrange).IsFalse();
        await Assert.That(metadata.Inherits).IsFalse();
        await Assert.That(metadata.OverridesInheritanceBehavior).IsFalse();
        await Assert.That(metadata.IsNotDataBindable).IsFalse();
        await Assert.That(metadata.BindsTwoWayByDefault).IsFalse();
        await Assert.That(metadata.Journal).IsFalse();
        await Assert.That(metadata.SubPropertiesDoNotAffectRender).IsFalse();
        await Assert.That(metadata.IsAnimationProhibited).IsFalse();
        await Assert.That(metadata.IsDataBindingAllowed).IsTrue();
        await Assert.That(metadata.DefaultUpdateSourceTrigger).IsEqualTo(UpdateSourceTrigger.PropertyChanged);
        await Assert.That(ReferenceEquals(element.ReadLocalValue(property), DependencyProperty.UnsetValue)).IsTrue();
    }

    /// <summary>The CLR member retains its declared owner, localization attribute and oblivious object signature.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicMembersMatchCanonicalShape()
    {
        var property = typeof(Border).GetProperty(nameof(FrameworkElement.Tag))!;
        var field = typeof(FrameworkElement).GetField(nameof(FrameworkElement.TagProperty))!;
        var localization = property.GetCustomAttribute<LocalizabilityAttribute>();
        var nullability = new NullabilityInfoContext().Create(property);
        var fieldNullability = new NullabilityInfoContext().Create(field);
        var getter = property.GetMethod!;
        var setter = property.SetMethod!;
        await Assert.That(property.DeclaringType).IsEqualTo(typeof(FrameworkElement));
        await Assert.That(property.PropertyType).IsEqualTo(typeof(object));
        await Assert.That(getter.IsPublic && setter.IsPublic).IsTrue();
        await Assert.That(getter.IsStatic || getter.IsVirtual || setter.IsStatic || setter.IsVirtual).IsFalse();
        await Assert.That(field.FieldType).IsEqualTo(typeof(DependencyProperty));
        await Assert.That(field.IsPublic && field.IsStatic && field.IsInitOnly).IsTrue();
        await Assert.That(localization!.Category).IsEqualTo(LocalizationCategory.NeverLocalize);
        await Assert.That(nullability.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.WriteState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(fieldNullability.ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>The inherited Border wrapper and DP accessors preserve arbitrary object identity and null local values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrapperAndDependencyPropertyShareLocalValues()
    {
        object first = new();
        object second = new();
        var element = new Border { Tag = first };
        await Assert.That(ReferenceEquals(element.GetValue(FrameworkElement.TagProperty), first)).IsTrue();
        await Assert.That(ReferenceEquals(element.ReadLocalValue(FrameworkElement.TagProperty), first)).IsTrue();
        element.SetValue(FrameworkElement.TagProperty, second);
        await Assert.That(ReferenceEquals(element.Tag, second)).IsTrue();
        element.Tag = null;
        await Assert.That(element.Tag).IsNull();
        await Assert.That(element.ReadLocalValue(FrameworkElement.TagProperty)).IsNull();
        element.ClearValue(FrameworkElement.TagProperty);
        await Assert.That(element.Tag).IsNull();
        await Assert.That(ReferenceEquals(element.ReadLocalValue(FrameworkElement.TagProperty), DependencyProperty.UnsetValue)).IsTrue();
    }

    /// <summary>Tag participates in style precedence and remains local to each element in the logical tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StyledFallbackDoesNotInheritFromParent()
    {
        object styled = new();
        object local = new();
        var child = new Border();
        var parent = new Border { Tag = local, Child = child };
        var style = new Style(typeof(Border));
        style.Setters.Add(new Setter(FrameworkElement.TagProperty, styled));
        await Assert.That(child.Tag).IsNull();
        child.Style = style;
        await Assert.That(ReferenceEquals(child.Tag, styled)).IsTrue();
        child.Tag = local;
        await Assert.That(ReferenceEquals(child.Tag, local)).IsTrue();
        child.ClearValue(FrameworkElement.TagProperty);
        await Assert.That(ReferenceEquals(child.Tag, styled)).IsTrue();
        await Assert.That(ReferenceEquals(parent.Tag, local)).IsTrue();
    }
}
