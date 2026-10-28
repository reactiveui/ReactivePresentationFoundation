// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Markup;
using System.Xaml;
using WpfXamlReader = System.Windows.Markup.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Checks collection content metadata, inheritance and independent owners.</summary>
[NotInParallel]
public sealed class TextBlockSpanSectionContentSchemaTests
{
    /// <summary>The standard presentation namespace declaration.</summary>
    private const string NamespaceDeclaration = "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'";

    /// <summary>The number of independent parses against cached schema metadata.</summary>
    private const int ParseCount = 3;

    /// <summary>Matches the pinned WPF declarations while derived spans inherit their content attribute.</summary>
    /// <param name="ownerType">The content owner.</param>
    /// <param name="declaringType">The type that declares the content contract.</param>
    /// <param name="memberName">The collection property name.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(Span), typeof(Span), nameof(Span.Inlines))]
    [Arguments(typeof(Bold), typeof(Span), nameof(Span.Inlines))]
    [Arguments(typeof(Italic), typeof(Span), nameof(Span.Inlines))]
    [Arguments(typeof(Underline), typeof(Span), nameof(Span.Inlines))]
    [Arguments(typeof(Section), typeof(Section), nameof(Section.Blocks))]
    public async Task ContentAttributesAndSerializationMetadataFollowTheirDeclaringOwners(Type ownerType, Type declaringType, string memberName)
    {
        ContentPropertyAttribute? inherited = ownerType.GetCustomAttribute<ContentPropertyAttribute>(true);
        ContentPropertyAttribute? declared = ownerType.GetCustomAttribute<ContentPropertyAttribute>(false);
        PropertyInfo property = ownerType.GetProperty(memberName)!;
        DesignerSerializationVisibilityAttribute? serialization = property.GetCustomAttribute<DesignerSerializationVisibilityAttribute>();

        await Assert.That(inherited).IsNotNull();
        await Assert.That(inherited!.Name).IsEqualTo(memberName);
        await Assert.That(declared is not null).IsEqualTo(ownerType == declaringType);
        await Assert.That(property.DeclaringType).IsEqualTo(declaringType);
        await Assert.That(property.GetMethod!.IsPublic).IsTrue();
        await Assert.That(property.SetMethod).IsNull();
        await Assert.That(serialization).IsNotNull();
        await Assert.That(serialization!.Visibility).IsEqualTo(DesignerSerializationVisibility.Content);
    }

    /// <summary>Exposes an exact owner factory and a known public read-only collection getter.</summary>
    /// <param name="ownerType">The exact framework owner.</param>
    /// <param name="memberName">The content collection property.</param>
    /// <param name="collectionType">The public collection type.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(Span), nameof(Span.Inlines), typeof(InlineCollection))]
    [Arguments(typeof(Bold), nameof(Span.Inlines), typeof(InlineCollection))]
    [Arguments(typeof(Italic), nameof(Span.Inlines), typeof(InlineCollection))]
    [Arguments(typeof(Underline), nameof(Span.Inlines), typeof(InlineCollection))]
    [Arguments(typeof(Section), nameof(Section.Blocks), typeof(BlockCollection))]
    public async Task SchemaFactoriesAndContentGettersRetainExactTypesAndOwnedCollections(Type ownerType, string memberName, Type collectionType)
    {
        XamlSchemaContext schema = WpfXamlReader.GetWpfSchemaContext();
        XamlType type = schema.GetXamlType(ownerType);
        XamlMember content = type.ContentProperty;
        object first = type.Invoker.CreateInstance([]);
        object second = type.Invoker.CreateInstance([]);
        object collection = content.Invoker.GetValue(first);
        object secondCollection = content.Invoker.GetValue(second);

        await Assert.That(type.IsUnknown).IsFalse();
        await Assert.That(type.UnderlyingType).IsEqualTo(ownerType);
        await Assert.That(first.GetType()).IsEqualTo(ownerType);
        await Assert.That(second.GetType()).IsEqualTo(ownerType);
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(content.Name).IsEqualTo(memberName);
        await Assert.That(content.Type.UnderlyingType).IsEqualTo(collectionType);
        await Assert.That(content.Type.IsCollection).IsTrue();
        await Assert.That(content.IsUnknown).IsFalse();
        await Assert.That(content.IsReadOnly).IsTrue();
        await Assert.That(content.IsReadPublic).IsTrue();
        await Assert.That(content.IsWritePublic).IsFalse();
        await Assert.That(content.IsWriteOnly).IsFalse();
        await Assert.That(content.IsAttachable).IsFalse();
        await Assert.That(collection.GetType()).IsEqualTo(collectionType);
        await Assert.That(secondCollection.GetType()).IsEqualTo(collectionType);
        await Assert.That(ReferenceEquals(collection, secondCollection)).IsFalse();
        if (first is Span)
        {
            await Assert.That(content.Invoker.GetValue(first)).IsNotSameReferenceAs(collection);
            await Assert.That(type.GetMember(memberName).Invoker.GetValue(first)).IsNotSameReferenceAs(collection);
        }
        else
        {
            await Assert.That(content.Invoker.GetValue(first)).IsSameReferenceAs(collection);
            await Assert.That(type.GetMember(memberName).Invoker.GetValue(first)).IsSameReferenceAs(collection);
        }

        await Assert.That(schema.GetXamlType(ownerType)).IsSameReferenceAs(type);
        await Assert.That(type.ContentProperty).IsSameReferenceAs(content);
        object actualCollection = first is Span span ? span.Inlines : ((Section)first).Blocks;
        if (first is Span)
        {
            await Assert.That(collection).IsNotSameReferenceAs(actualCollection);
        }
        else
        {
            await Assert.That(collection).IsSameReferenceAs(actualCollection);
        }
    }

    /// <summary>Keeps cached schema shared while each parse creates a separate mutable graph.</summary>
    /// <param name="ownerType">The exact content root.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(Span))]
    [Arguments(typeof(Bold))]
    [Arguments(typeof(Italic))]
    [Arguments(typeof(Underline))]
    [Arguments(typeof(Section))]
    public async Task RepeatedParsesKeepCollectionsChildrenAndMutationsIndependent(Type ownerType)
    {
        XamlSchemaContext schema = WpfXamlReader.GetWpfSchemaContext();
        XamlType type = schema.GetXamlType(ownerType);
        XamlMember content = type.ContentProperty;
        string body = ownerType == typeof(Section) ? "<Paragraph><Run>original</Run></Paragraph>" : "<Run>original</Run>";
        object? previousRoot = null;
        object? previousCollection = null;
        Run? previousRun = null;
        for (var index = 0; index < ParseCount; index++)
        {
            object root = WpfXamlReader.Parse($"<{ownerType.Name} {NamespaceDeclaration}>{body}</{ownerType.Name}>");
            object collection = content.Invoker.GetValue(root);
            InlineCollection inlines;
            TextElement parent;
            if (root is Section section)
            {
                await Assert.That(section.Blocks.Count).IsEqualTo(1);
                await Assert.That(section.Blocks[0]).IsTypeOf<Paragraph>();
                var paragraph = (Paragraph)section.Blocks[0];
                await Assert.That(paragraph.Parent).IsSameReferenceAs(section);
                parent = paragraph;
                inlines = paragraph.Inlines;
            }
            else
            {
                var span = (Span)root;
                parent = span;
                inlines = span.Inlines;
            }

            await Assert.That(root.GetType()).IsEqualTo(ownerType);
            await Assert.That(inlines.Count).IsEqualTo(1);
            await Assert.That(inlines[0]).IsTypeOf<Run>();
            var run = (Run)inlines[0];
            await Assert.That(run.Text).IsEqualTo("original");
            await Assert.That(run.Parent).IsSameReferenceAs(parent);
            await Assert.That(ReferenceEquals(root, previousRoot)).IsFalse();
            await Assert.That(ReferenceEquals(collection, previousCollection)).IsFalse();
            await Assert.That(ReferenceEquals(run, previousRun)).IsFalse();
            await Assert.That(schema.GetXamlType(ownerType)).IsSameReferenceAs(type);
            await Assert.That(type.ContentProperty).IsSameReferenceAs(content);
            if (previousRun is not null)
            {
                await Assert.That(previousRun.Text).IsEqualTo("changed");
            }

            run.Text = "changed";
            previousRoot = root;
            previousCollection = collection;
            previousRun = run;
        }
    }
}
