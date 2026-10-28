// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks the native class metadata used by localization and XAML readers.</summary>
public sealed class RichTextBoxClassAttributesParityTests
{
    /// <summary>The native serialized value of LocalizationCategory.Inherit.</summary>
    private const int NativeInheritCategory = 15;

    /// <summary>The class declares the native constructor arguments without named arguments.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeclaredAttributesMatchNativeMetadata()
    {
        var localizability = FindDeclaredAttribute(typeof(RichTextBox), typeof(LocalizabilityAttribute))!;
        var content = FindDeclaredAttribute(typeof(RichTextBox), typeof(ContentPropertyAttribute))!;

        await Assert.That(localizability.ConstructorArguments.Count).IsEqualTo(1);
        await Assert.That(localizability.ConstructorArguments[0].ArgumentType).IsEqualTo(typeof(LocalizationCategory));
        await Assert.That(localizability.ConstructorArguments[0].Value).IsEqualTo(NativeInheritCategory);
        await Assert.That(localizability.NamedArguments.Count).IsEqualTo(0);
        await Assert.That(content.ConstructorArguments.Count).IsEqualTo(1);
        await Assert.That(content.ConstructorArguments[0].ArgumentType).IsEqualTo(typeof(string));
        await Assert.That(content.ConstructorArguments[0].Value).IsEqualTo(nameof(RichTextBox.Document));
        await Assert.That(content.NamedArguments.Count).IsEqualTo(0);
    }

    /// <summary>Derived editors inherit the content and localization metadata and its defaults.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DerivedTypeInheritsAttributes()
    {
        var content = typeof(DerivedRichTextBox).GetCustomAttribute<ContentPropertyAttribute>(inherit: true)!;
        var localizability = typeof(DerivedRichTextBox).GetCustomAttribute<LocalizabilityAttribute>(inherit: true)!;

        await Assert.That(content.Name).IsEqualTo(nameof(RichTextBox.Document));
        await Assert.That(localizability.Category).IsEqualTo(LocalizationCategory.Inherit);
        await Assert.That(localizability.Readability).IsEqualTo(Readability.Readable);
        await Assert.That(localizability.Modifiability).IsEqualTo(Modifiability.Modifiable);
        await Assert.That(FindDeclaredAttribute(typeof(DerivedRichTextBox), typeof(ContentPropertyAttribute))).IsNull();
        await Assert.That(FindDeclaredAttribute(typeof(DerivedRichTextBox), typeof(LocalizabilityAttribute))).IsNull();
    }

    /// <summary>Both ordinary and WPF XAML schema contexts resolve the document content member.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task XamlSchemasResolveDocumentContent()
    {
        XamlSchemaContext ordinary = new();
        XamlSchemaContext wpf = System.Windows.Markup.XamlReader.GetWpfSchemaContext();

        await Assert.That(ordinary.GetXamlType(typeof(RichTextBox)).ContentProperty!.Name).IsEqualTo(nameof(RichTextBox.Document));
        await Assert.That(ordinary.GetXamlType(typeof(DerivedRichTextBox)).ContentProperty!.Name).IsEqualTo(nameof(RichTextBox.Document));
        await Assert.That(wpf.GetXamlType(typeof(RichTextBox)).ContentProperty!.Name).IsEqualTo(nameof(RichTextBox.Document));
        await Assert.That(wpf.GetXamlType(typeof(DerivedRichTextBox)).ContentProperty!.Name).IsEqualTo(nameof(RichTextBox.Document));
    }

    /// <summary>Finds an attribute declared directly on a type.</summary>
    /// <param name="type">The type whose metadata is inspected.</param>
    /// <param name="attributeType">The attribute type to find.</param>
    /// <returns>The declared metadata, or null when absent.</returns>
    private static CustomAttributeData? FindDeclaredAttribute(Type type, Type attributeType)
    {
        foreach (var attribute in type.GetCustomAttributesData())
        {
            if (attribute.AttributeType == attributeType)
            {
                return attribute;
            }
        }

        return null;
    }

    /// <summary>A custom editor which inherits its class metadata.</summary>
    public sealed class DerivedRichTextBox : RichTextBox;
}
