// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Xaml;
using WpfXamlReader = System.Windows.Markup.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Preserves collection serialization metadata through public CLR and XAML descriptors.</summary>
[NotInParallel]
public sealed class TextBlockContentSerializationTests
{
    /// <summary>Exposes content serialization on each public collection getter, including inherited span getters.</summary>
    /// <param name="ownerType">The framework content owner.</param>
    /// <param name="declaringType">The CLR owner of the property declaration.</param>
    /// <param name="memberName">The collection property name.</param>
    /// <param name="collectionType">The collection getter's return type.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(TextBlock), typeof(TextBlock), nameof(TextBlock.Inlines), typeof(InlineCollection))]
    [Arguments(typeof(Paragraph), typeof(Paragraph), nameof(Paragraph.Inlines), typeof(InlineCollection))]
    [Arguments(typeof(FlowDocument), typeof(FlowDocument), nameof(FlowDocument.Blocks), typeof(BlockCollection))]
    [Arguments(typeof(Span), typeof(Span), nameof(Span.Inlines), typeof(InlineCollection))]
    [Arguments(typeof(Bold), typeof(Span), nameof(Span.Inlines), typeof(InlineCollection))]
    [Arguments(typeof(Italic), typeof(Span), nameof(Span.Inlines), typeof(InlineCollection))]
    [Arguments(typeof(Underline), typeof(Span), nameof(Span.Inlines), typeof(InlineCollection))]
    [Arguments(typeof(Section), typeof(Section), nameof(Section.Blocks), typeof(BlockCollection))]
    public async Task PublicCollectionPropertiesDeclareContentSerialization(Type ownerType, Type declaringType, string memberName, Type collectionType)
    {
        PropertyInfo property = ownerType.GetProperty(memberName)!;
        DesignerSerializationVisibilityAttribute? attribute = property.GetCustomAttribute<DesignerSerializationVisibilityAttribute>();

        await Assert.That(attribute).IsNotNull();
        await Assert.That(attribute!.Visibility).IsEqualTo(DesignerSerializationVisibility.Content);
        await Assert.That(property.DeclaringType).IsEqualTo(declaringType);
        await Assert.That(property.PropertyType).IsEqualTo(collectionType);
        await Assert.That(property.GetMethod).IsNotNull();
        await Assert.That(property.GetMethod!.ReturnType).IsEqualTo(collectionType);
        await Assert.That(property.GetMethod.IsPublic).IsTrue();
        await Assert.That(property.SetMethod).IsNull();
    }

    /// <summary>Reads content visibility together with the reflected declaration and its live collection.</summary>
    /// <param name="ownerType">The framework content owner.</param>
    /// <param name="declaringType">The CLR owner retained by the reflected XAML member.</param>
    /// <param name="memberName">The collection property name.</param>
    /// <param name="collectionType">The collection's public type.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(TextBlock), typeof(TextBlock), nameof(TextBlock.Inlines), typeof(InlineCollection))]
    [Arguments(typeof(Paragraph), typeof(Paragraph), nameof(Paragraph.Inlines), typeof(InlineCollection))]
    [Arguments(typeof(FlowDocument), typeof(FlowDocument), nameof(FlowDocument.Blocks), typeof(BlockCollection))]
    [Arguments(typeof(Span), typeof(Span), nameof(Span.Inlines), typeof(InlineCollection))]
    [Arguments(typeof(Bold), typeof(Span), nameof(Span.Inlines), typeof(InlineCollection))]
    [Arguments(typeof(Italic), typeof(Span), nameof(Span.Inlines), typeof(InlineCollection))]
    [Arguments(typeof(Underline), typeof(Span), nameof(Span.Inlines), typeof(InlineCollection))]
    [Arguments(typeof(Section), typeof(Section), nameof(Section.Blocks), typeof(BlockCollection))]
    public async Task ReflectedContentMembersKeepSerializationVisibilityAndCollectionIdentity(Type ownerType, Type declaringType, string memberName, Type collectionType)
    {
        XamlType type = WpfXamlReader.GetWpfSchemaContext().GetXamlType(ownerType);
        XamlMember content = type.ContentProperty;
        XamlMember regular = type.GetMember(memberName);
        object target = type.Invoker.CreateInstance([]);
        object collection = GetCollection(target);

        await Assert.That(content.SerializationVisibility).IsEqualTo(DesignerSerializationVisibility.Content);
        await Assert.That(regular.SerializationVisibility).IsEqualTo(DesignerSerializationVisibility.Content);
        await Assert.That(content.DeclaringType.UnderlyingType).IsEqualTo(declaringType);
        await Assert.That(content.UnderlyingMember.DeclaringType).IsEqualTo(declaringType);
        await Assert.That(content.Name).IsEqualTo(memberName);
        await Assert.That(content.Type.UnderlyingType).IsEqualTo(collectionType);
        await Assert.That(content.Type.IsCollection).IsTrue();
        await Assert.That(content.IsUnknown).IsFalse();
        await Assert.That(content.IsReadOnly).IsTrue();
        await Assert.That(content.IsReadPublic).IsTrue();
        await Assert.That(content.IsWritePublic).IsFalse();
        if (ownerType == typeof(TextBlock) || ownerType == typeof(Paragraph) || typeof(Span).IsAssignableFrom(ownerType))
        {
            await Assert.That(content.Invoker.GetValue(target)).IsNotSameReferenceAs(collection);
            await Assert.That(regular.Invoker.GetValue(target)).IsNotSameReferenceAs(collection);
        }
        else
        {
            await Assert.That(content.Invoker.GetValue(target)).IsSameReferenceAs(collection);
            await Assert.That(regular.Invoker.GetValue(target)).IsSameReferenceAs(collection);
        }

        await Assert.That(type.ContentProperty.SerializationVisibility).IsEqualTo(DesignerSerializationVisibility.Content);
    }

    /// <summary>Leaves hidden scalar content visible instead of assigning collection serialization metadata.</summary>
    /// <param name="ownerType">The custom owner that hides the collection member.</param>
    /// <param name="memberName">The custom scalar property name.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(TextBlockNativeContentHiddenTarget), nameof(TextBlock.Inlines))]
    [Arguments(typeof(TextBlockSpanSectionContentHiddenSpan), nameof(Span.Inlines))]
    [Arguments(typeof(TextBlockSpanSectionContentHiddenSection), nameof(Section.Blocks))]
    public async Task HiddenScalarMembersRetainTheirOwnSerializationMetadata(Type ownerType, string memberName)
    {
        XamlType type = WpfXamlReader.GetWpfSchemaContext().GetXamlType(ownerType);
        XamlMember content = type.ContentProperty;
        object target = type.Invoker.CreateInstance([]);

        await Assert.That(content.Name).IsEqualTo(memberName);
        await Assert.That(content.DeclaringType.UnderlyingType).IsEqualTo(ownerType);
        await Assert.That(content.UnderlyingMember.DeclaringType).IsEqualTo(ownerType);
        await Assert.That(content.SerializationVisibility).IsEqualTo(DesignerSerializationVisibility.Visible);
        await Assert.That(content.Type.UnderlyingType).IsEqualTo(typeof(string));
        await Assert.That(content.TypeConverter.ConverterType).IsEqualTo(typeof(TextBlockNativeContentConverter));
        await Assert.That(content.IsReadOnly).IsFalse();
        content.Invoker.SetValue(target, TextBlockNativeContentConverter.ConvertedText);
        await Assert.That(content.Invoker.GetValue(target)).IsEqualTo(TextBlockNativeContentConverter.ConvertedText);
        await Assert.That(((System.Collections.ICollection)GetCollection(target)).Count).IsEqualTo(0);
    }

    /// <summary>Reads the canonical collection independently of schema member discovery and custom hiding.</summary>
    /// <param name="target">The content owner.</param>
    /// <returns>The collection owned by the framework base class.</returns>
    private static object GetCollection(object target) => target switch
    {
        TextBlock textBlock => textBlock.Inlines,
        Paragraph paragraph => paragraph.Inlines,
        FlowDocument document => document.Blocks,
        Span span => span.Inlines,
        Section section => section.Blocks,
        _ => throw new ArgumentException("The target must own a document content collection.", nameof(target)),
    };
}
