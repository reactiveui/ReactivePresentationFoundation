// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies mapper namespace resolution through XAML object construction.</summary>
public sealed class MapperParsingTests
{
    /// <summary>The mapped XML namespace used by the parser fixture.</summary>
    private const string MappedNamespace = "urn:mapper-parsing";

    /// <summary>The value assigned through the parsed Button content property.</summary>
    private const string ContentValue = "Parsed through the mapper";

    /// <summary>The XAML document exercises the explicit XML namespace mapping.</summary>
    private const string Markup = $"<p:Button xmlns:p=\"{MappedNamespace}\" Content=\"{ContentValue}\" />";

    /// <summary>Parses a Button with the schema context created by its ParserContext mapper.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitNamespaceMappingConstructsAndSetsMappedButton()
    {
        var map = new NamespaceMapEntry(MappedNamespace, GetAssemblyName(typeof(Button)), GetNamespace(typeof(Button)));
        var mapper = new XamlTypeMapper([], [map]);
        var parserContext = new ParserContext
        {
            XamlTypeMapper = mapper,
        };
        var schemaProperty = typeof(ParserContext).GetProperty("SchemaContext", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("ParserContext.SchemaContext was not found.");
        var schema = schemaProperty.GetValue(parserContext) as XamlSchemaContext
            ?? throw new InvalidOperationException("ParserContext did not create a schema context.");

        using var reader = new XamlXmlReader(new StringReader(Markup), schema);
        var result = XamlServices.Load(reader);
        var button = result as Button ?? throw new InvalidOperationException("The mapped XAML type did not construct a Button.");

        await Assert.That(button).IsTypeOf<Button>();
        await Assert.That(button.Content).IsEqualTo(ContentValue);
    }

    /// <summary>Gets the full assembly identity for a mapped type.</summary>
    /// <param name="type">The mapped type.</param>
    /// <returns>The type's assembly identity.</returns>
    private static string GetAssemblyName(Type type) => type.Assembly.FullName ?? throw new InvalidOperationException();

    /// <summary>Gets the CLR namespace containing a mapped type.</summary>
    /// <param name="type">The mapped type.</param>
    /// <returns>The CLR namespace.</returns>
    private static string GetNamespace(Type type) => type.Namespace ?? throw new InvalidOperationException();
}
