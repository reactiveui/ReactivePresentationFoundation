// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using XmlnsAttributesValidation;

[assembly: XmlnsDefinition(ContractChecks.NamespaceOne, "Example.One", AssemblyName = "First.Assembly")]
[assembly: XmlnsDefinition(ContractChecks.NamespaceTwo, "Example.Two")]
[assembly: XmlnsPrefix(ContractChecks.NamespaceOne, "one")]
[assembly: XmlnsPrefix(ContractChecks.NamespaceTwo, "two")]
[assembly: XmlnsCompatibleWith("urn:old-one", ContractChecks.NamespaceOne)]
[assembly: XmlnsCompatibleWith("urn:old-two", ContractChecks.NamespaceTwo)]

namespace XmlnsAttributesValidation;

/// <summary>Exercises the XML namespace attributes through reference-compatible calls.</summary>
internal static class ContractChecks
{
    /// <summary>The first fixture XML namespace.</summary>
    internal const string NamespaceOne = "urn:one";

    /// <summary>The second fixture XML namespace.</summary>
    internal const string NamespaceTwo = "urn:two";

    /// <summary>The ordinary XML namespace test input.</summary>
    private const string ExampleNamespace = "urn:example";

    /// <summary>The first namespace constructor parameter name.</summary>
    private const string XmlNamespaceParameter = "xmlNamespace";

    /// <summary>Checks exact constructor storage without namespace or prefix normalization.</summary>
    internal static void PreserveInputs()
    {
        const int LongNameLength = 4096;

        string[] values = [string.Empty, " ", ExampleNamespace, "a.b", "\0", "😀", new string('x', LongNameLength)];
        foreach (var first in values)
        {
            foreach (var second in values)
            {
                var definition = new XmlnsDefinitionAttribute(first, second);
                var prefix = new XmlnsPrefixAttribute(first, second);
                var compatible = new XmlnsCompatibleWithAttribute(first, second);
                Same(definition.XmlNamespace, first);
                Same(definition.ClrNamespace, second);
                Same(prefix.XmlNamespace, first);
                Same(prefix.Prefix, second);
                Same(compatible.OldNamespace, first);
                Same(compatible.NewNamespace, second);
                Same(definition.AssemblyName, null);
            }
        }
    }

    /// <summary>Checks null argument names and the first-argument validation order.</summary>
    internal static void RejectNulls()
    {
        NullArgument(static () => new XmlnsDefinitionAttribute(null, null), XmlNamespaceParameter);
        NullArgument(static () => new XmlnsDefinitionAttribute(null, string.Empty), XmlNamespaceParameter);
        NullArgument(static () => new XmlnsDefinitionAttribute(string.Empty, null), "clrNamespace");
        NullArgument(static () => new XmlnsPrefixAttribute(null, null), XmlNamespaceParameter);
        NullArgument(static () => new XmlnsPrefixAttribute(null, string.Empty), XmlNamespaceParameter);
        NullArgument(static () => new XmlnsPrefixAttribute(string.Empty, null), "prefix");
        NullArgument(static () => new XmlnsCompatibleWithAttribute(null, null), "oldNamespace");
        NullArgument(static () => new XmlnsCompatibleWithAttribute(null, string.Empty), "oldNamespace");
        NullArgument(static () => new XmlnsCompatibleWithAttribute(string.Empty, null), "newNamespace");
    }

    /// <summary>Checks mutable assembly metadata, including clearing and arbitrary values.</summary>
    internal static void ChangeAssemblyName()
    {
        var attribute = new XmlnsDefinitionAttribute(ExampleNamespace, "Example");
        foreach (var value in new string?[] { "Assembly", string.Empty, " ", "\0", "😀", null })
        {
            attribute.AssemblyName = value;
            Same(attribute.AssemblyName, value);
            Same(attribute.XmlNamespace, ExampleNamespace);
            Same(attribute.ClrNamespace, "Example");
        }
    }

    /// <summary>Checks repeated assembly attributes and named property initialization.</summary>
    internal static void ReadAssemblyMetadata()
    {
        var assembly = typeof(ContractChecks).Assembly;
        var definitions = Attribute.GetCustomAttributes(assembly, typeof(XmlnsDefinitionAttribute));
        var prefixes = Attribute.GetCustomAttributes(assembly, typeof(XmlnsPrefixAttribute));
        var compatible = Attribute.GetCustomAttributes(assembly, typeof(XmlnsCompatibleWithAttribute));
        Require(definitions.Length == 2);
        Require(prefixes.Length == 2);
        Require(compatible.Length == 2);
        var firstDefinition = (XmlnsDefinitionAttribute)definitions[0];
        var secondDefinition = (XmlnsDefinitionAttribute)definitions[1];
        var firstPrefix = (XmlnsPrefixAttribute)prefixes[0];
        var secondPrefix = (XmlnsPrefixAttribute)prefixes[1];
        var firstCompatibility = (XmlnsCompatibleWithAttribute)compatible[0];
        var secondCompatibility = (XmlnsCompatibleWithAttribute)compatible[1];
        Require(firstDefinition.XmlNamespace == NamespaceOne && firstDefinition.ClrNamespace == "Example.One" && firstDefinition.AssemblyName == "First.Assembly");
        Require(secondDefinition.XmlNamespace == NamespaceTwo && secondDefinition.ClrNamespace == "Example.Two" && secondDefinition.AssemblyName is null);
        Require(firstPrefix.XmlNamespace == NamespaceOne && firstPrefix.Prefix == "one");
        Require(secondPrefix.XmlNamespace == NamespaceTwo && secondPrefix.Prefix == "two");
        Require(firstCompatibility.OldNamespace == "urn:old-one" && firstCompatibility.NewNamespace == NamespaceOne);
        Require(secondCompatibility.OldNamespace == "urn:old-two" && secondCompatibility.NewNamespace == NamespaceTwo);
    }

    /// <summary>Requires a successful observation.</summary>
    /// <param name="condition">The expected condition.</param>
    private static void Require(bool condition)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException("Assembly attributes did not preserve namespace mappings.");
    }

    /// <summary>Requires the exact stored object reference.</summary>
    /// <param name="actual">The property value.</param>
    /// <param name="expected">The supplied value.</param>
    private static void Same(string? actual, string? expected)
    {
        if (ReferenceEquals(actual, expected))
        {
            return;
        }

        throw new InvalidOperationException("Expected exact input reference preservation.");
    }

    /// <summary>Requires the expected null validation failure.</summary>
    /// <param name="create">The construction operation.</param>
    /// <param name="parameter">The expected parameter name.</param>
    private static void NullArgument(Func<Attribute> create, string parameter)
    {
        try
        {
            _ = create();
        }
        catch (ArgumentNullException error) when (error.ParamName == parameter)
        {
            return;
        }

        throw new InvalidOperationException($"Expected ArgumentNullException for {parameter}");
    }
}
