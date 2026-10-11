// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Reflection.Emit;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Verifies process-wide caches used for implicit XML namespace declarations.</summary>
public sealed class XamlNamespaceCacheTests
{
    /// <summary>The intentionally unresolved assembly name on the emitted definition.</summary>
    private const string BogusAssemblyName = "DeliberatelyMissingXmlnsAssembly";

    /// <summary>The name of the type emitted for the fresh namespace.</summary>
    private const string EmittedTypeName = "EmittedNamespaceType";

    /// <summary>Shares implicit namespace misses while discovering later mappings and compatibility declarations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImplicitNamespaceCacheSharesMissesDefinitionsAndCompatibility()
    {
        string id = Guid.NewGuid().ToString("N");
        string cachedMissNamespace = $"urn:rpf:cached-miss:{id}";
        string availableNamespace = $"urn:rpf:available:{id}";
        string compatibleOldNamespace = $"urn:rpf:compat-old:{id}";
        string compatibleNewNamespace = $"urn:rpf:compat-new:{id}";
        string clrNamespace = $"Rpf.Dynamic.Namespace{id}";

        XamlTypeMapper firstMapper = new([]);
        await Assert.That(firstMapper.GetType(cachedMissNamespace, EmittedTypeName)).IsNull();

        AssemblyBuilder dynamicAssembly = AssemblyBuilder.DefineDynamicAssembly(
            new($"Rpf.Dynamic.XmlnsCacheTests.{id}"),
            AssemblyBuilderAccess.Run);
        AddXmlnsDefinition(dynamicAssembly, cachedMissNamespace, $"{clrNamespace}.Cached");
        AddXmlnsDefinition(dynamicAssembly, availableNamespace, clrNamespace, BogusAssemblyName);
        AddXmlnsCompatibility(dynamicAssembly, compatibleOldNamespace, compatibleNewNamespace);

        TypeBuilder typeBuilder = dynamicAssembly.DefineDynamicModule("Main")
            .DefineType($"{clrNamespace}.{EmittedTypeName}", TypeAttributes.Public);
        Type emittedType = typeBuilder.CreateType() ?? throw new InvalidOperationException("The dynamic type was not created.");

        XamlTypeMapper freshMapper = new([]);
        await Assert.That(freshMapper.GetType(cachedMissNamespace, EmittedTypeName)).IsNull();
        await Assert.That(freshMapper.GetType(availableNamespace, EmittedTypeName)).IsEqualTo(emittedType);

        await Assert.That(freshMapper.GetType($"urn:rpf:compat-trigger:{id}", EmittedTypeName)).IsNull();
        FieldInfo compatibilityField = typeof(XamlTypeMapper).GetField("_xmlnsCompatibilityMappings", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("The shared XML namespace compatibility cache was not found.");
        var compatibilityMappings = compatibilityField.GetValue(null) as IDictionary<string, string>
            ?? throw new InvalidOperationException("The shared XML namespace compatibility cache has an unexpected type.");
        await Assert.That(compatibilityMappings[compatibleOldNamespace]).IsEqualTo(compatibleNewNamespace);
    }

    /// <summary>Adds an implicit XML-to-CLR namespace declaration to an emitted assembly.</summary>
    /// <param name="assembly">The dynamic assembly receiving the declaration.</param>
    /// <param name="xmlNamespace">The XML namespace URI.</param>
    /// <param name="clrNamespace">The CLR namespace.</param>
    /// <param name="assemblyName">The optional declared assembly name.</param>
    private static void AddXmlnsDefinition(AssemblyBuilder assembly, string xmlNamespace, string clrNamespace, string? assemblyName = null)
    {
        ConstructorInfo constructor = typeof(XmlnsDefinitionAttribute).GetConstructor([typeof(string), typeof(string)])
            ?? throw new InvalidOperationException("The XML namespace definition constructor was not found.");
        if (assemblyName is null)
        {
            assembly.SetCustomAttribute(new(constructor, [xmlNamespace, clrNamespace]));
            return;
        }

        PropertyInfo assemblyNameProperty = typeof(XmlnsDefinitionAttribute).GetProperty(nameof(XmlnsDefinitionAttribute.AssemblyName))
            ?? throw new InvalidOperationException("The XML namespace definition assembly property was not found.");
        assembly.SetCustomAttribute(new(
            constructor,
            [xmlNamespace, clrNamespace],
            [assemblyNameProperty],
            [assemblyName]));
    }

    /// <summary>Adds an XML namespace compatibility declaration to an emitted assembly.</summary>
    /// <param name="assembly">The dynamic assembly receiving the declaration.</param>
    /// <param name="oldNamespace">The old XML namespace URI.</param>
    /// <param name="newNamespace">The compatible XML namespace URI.</param>
    private static void AddXmlnsCompatibility(AssemblyBuilder assembly, string oldNamespace, string newNamespace)
    {
        ConstructorInfo constructor = typeof(XmlnsCompatibleWithAttribute).GetConstructor([typeof(string), typeof(string)])
            ?? throw new InvalidOperationException("The XML namespace compatibility constructor was not found.");
        assembly.SetCustomAttribute(new(constructor, [oldNamespace, newNamespace]));
    }
}
