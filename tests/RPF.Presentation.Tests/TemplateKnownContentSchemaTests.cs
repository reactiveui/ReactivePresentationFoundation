// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;
using WpfXamlReader = System.Windows.Markup.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Checks exact framework known-content metadata without changing public CLR attributes.</summary>
public sealed class TemplateKnownContentSchemaTests
{
    /// <summary>The presentation XML namespace.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>Known template types route implicit children to their existing deferred content member.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExactFrameworkTypesHaveKnownDeferredContent()
    {
        XamlSchemaContext schema = WpfXamlReader.GetWpfSchemaContext();
        await AssertKnownContent(schema, typeof(FrameworkTemplate));
        await AssertKnownContent(schema, typeof(ControlTemplate));
        await AssertKnownContent(schema, typeof(DataTemplate));
    }

    /// <summary>Namespace lookup reuses the same cached known descriptor as CLR lookup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NamespaceAndClrEntryPointsShareKnownDescriptor()
    {
        XamlSchemaContext schema = WpfXamlReader.GetWpfSchemaContext();
        XamlType byType = schema.GetXamlType(typeof(ControlTemplate));
        XamlType byName = schema.GetXamlType(new XamlTypeName(PresentationNamespace, nameof(ControlTemplate)));
        await Assert.That(byName).IsSameReferenceAs(byType);
        await Assert.That(schema.GetXamlType(typeof(ControlTemplate))).IsSameReferenceAs(byType);
    }

    /// <summary>The public attribute and ordinary derived-type reflection retain the canonical VisualTree member.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomTypesKeepReflectedContentMetadata()
    {
        XamlSchemaContext schema = WpfXamlReader.GetWpfSchemaContext();
        var attribute = typeof(FrameworkTemplate).GetCustomAttribute<ContentPropertyAttribute>();
        await Assert.That(attribute!.Name).IsEqualTo(nameof(FrameworkTemplate.VisualTree));
        await Assert.That(schema.GetXamlType(typeof(CustomControlTemplate)).ContentProperty!.Name)
            .IsEqualTo(nameof(FrameworkTemplate.VisualTree));
        await Assert.That(schema.GetXamlType(typeof(CustomContentTemplate)).ContentProperty!.Name)
            .IsEqualTo(nameof(CustomContentTemplate.Content));
        await Assert.That(new XamlSchemaContext().GetXamlType(typeof(ControlTemplate)).ContentProperty!.Name)
            .IsEqualTo(nameof(FrameworkTemplate.VisualTree));
    }

    /// <summary>Checks known content identity and the existing typed deferring loader.</summary>
    /// <param name="schema">The shared framework schema.</param>
    /// <param name="type">The exact framework type to inspect.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertKnownContent(XamlSchemaContext schema, Type type)
    {
        XamlType descriptor = schema.GetXamlType(type);
        XamlMember content = descriptor.ContentProperty!;
        await Assert.That(content.Name).IsEqualTo(nameof(FrameworkTemplate.Template));
        await Assert.That(content).IsSameReferenceAs(descriptor.GetMember(nameof(FrameworkTemplate.Template)));
        await Assert.That(content.Type.UnderlyingType).IsEqualTo(typeof(TemplateContent));
        await Assert.That(content.DeferringLoader!.ConverterType).IsEqualTo(typeof(TemplateContentLoader));
        await Assert.That(content.Type.DeferringLoader!.ConverterType).IsEqualTo(typeof(TemplateContentLoader));
        await Assert.That(descriptor.GetMember(nameof(FrameworkTemplate.VisualTree)).Type.UnderlyingType)
            .IsEqualTo(typeof(FrameworkElementFactory));
    }

    /// <summary>A custom template inheriting the public CLR content attribute.</summary>
    public sealed class CustomControlTemplate : ControlTemplate;

    /// <summary>A custom template overriding its ordinary CLR content attribute.</summary>
    [ContentProperty(nameof(Content))]
    public sealed class CustomContentTemplate : ControlTemplate
    {
        /// <summary>Gets or sets the custom content destination.</summary>
        public object? Content { get; set; }
    }
}
