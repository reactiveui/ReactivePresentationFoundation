// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Reflection.Emit;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies type resolution across ordered XML namespace mappings.</summary>
public sealed class XamlNamespacePrecedenceTests
{
    /// <summary>The exact type in the second CLR namespace.</summary>
    private const string SecondPickTypeName = "Second.Pick";

    /// <summary>An exact name in a later mapping wins over an earlier Extension name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExactNameWinsAcrossMappings()
    {
        var fixture = CreateFixture();

        await Assert.That(fixture.Schema.Resolve(fixture.XmlNamespace, "Pick")?.UnderlyingType)
            .IsEqualTo(fixture.Second.GetType(SecondPickTypeName));
        await Assert.That(fixture.Schema.Resolve(fixture.XmlNamespace, "pick")).IsNull();
        await Assert.That(fixture.Schema.Resolve(fixture.XmlNamespace, "Pick[]")?.UnderlyingType)
            .IsEqualTo(fixture.Second.GetType(SecondPickTypeName)!.MakeArrayType());
    }

    /// <summary>Exact generic names win across mappings before array suffixes are applied.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExactGenericNameWinsAcrossMappingsForTypesAndArrays()
    {
        const int rectangularRank = 2;
        var fixture = CreateFixture();
        Type expected = fixture.Second.GetType("Second.Generic`1")!.MakeGenericType(typeof(string));
        XamlType argument = fixture.Schema.GetXamlType(typeof(string));

        await Assert.That(fixture.Schema.Resolve(fixture.XmlNamespace, "Generic", argument)?.UnderlyingType).IsEqualTo(expected);
        await Assert.That(fixture.Schema.Resolve(fixture.XmlNamespace, "Generic[]", argument)?.UnderlyingType).IsEqualTo(expected.MakeArrayType());
        await Assert.That(fixture.Schema.Resolve(fixture.XmlNamespace, "Generic[,]", argument)?.UnderlyingType).IsEqualTo(expected.MakeArrayType(rectangularRank));
    }

    /// <summary>Extension names remain available when no exact name exists in any mapping.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExtensionFallbackResolvesWhenExactNameIsMissing()
    {
        var fixture = CreateFixture();
        Type expectedGeneric = fixture.First.GetType("First.OnlyGenericExtension`1")!.MakeGenericType(typeof(string));
        XamlType argument = fixture.Schema.GetXamlType(typeof(string));

        await Assert.That(fixture.Schema.Resolve(fixture.XmlNamespace, "Only")?.UnderlyingType)
            .IsEqualTo(fixture.First.GetType("First.OnlyExtension"));
        await Assert.That(fixture.Schema.Resolve(fixture.XmlNamespace, "OnlyGeneric", argument)?.UnderlyingType).IsEqualTo(expectedGeneric);
        await Assert.That(fixture.Schema.Resolve(fixture.XmlNamespace, "Only[]")).IsNull();
        await Assert.That(fixture.Schema.Resolve(fixture.XmlNamespace, "Only[,]")).IsNull();
        await Assert.That(fixture.Schema.Resolve(fixture.XmlNamespace, "OnlyGeneric[]", argument)).IsNull();
        await Assert.That(fixture.Schema.Resolve(fixture.XmlNamespace, "OnlyGeneric[,]", argument)).IsNull();
    }

    /// <summary>A constraint failure on the first exact type is not replaced by a later match.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExactGenericConstraintFailureDoesNotFallBack()
    {
        var fixture = CreateFixture();
        XamlType argument = fixture.Schema.GetXamlType(typeof(string));

        await Assert.That(() => fixture.Schema.Resolve(fixture.XmlNamespace, "Box", argument)).Throws<ArgumentException>();
    }

    /// <summary>Malformed generic array suffixes do not resolve a mapped type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MalformedGenericArraySuffixDoesNotResolve()
    {
        var fixture = CreateFixture();
        XamlType argument = fixture.Schema.GetXamlType(typeof(string));

        await Assert.That(fixture.Schema.Resolve(fixture.XmlNamespace, "Generic[x]", argument)).IsNull();
        await Assert.That(fixture.Schema.Resolve(fixture.XmlNamespace, "Generic[]x", argument)).IsNull();
    }

    /// <summary>Language aliases cannot be closed with generic arguments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LanguageAliasesRejectGenericArguments()
    {
        const string markupNamespace = "clr-namespace:System.Windows.Markup;assembly=System.Xaml";
        const string member = "Member";
        const string property = "Property";
        const string memberArray = "Member[]";
        const string propertyArray = "Property[]";
        var schema = new TestSchemaContext([typeof(XamlLanguage).Assembly]);
        XamlType argument = schema.GetXamlType(typeof(string));

        await Assert.That(schema.Resolve(markupNamespace, member)?.UnderlyingType).IsEqualTo(typeof(MemberDefinition));
        await Assert.That(schema.Resolve(markupNamespace, property)?.UnderlyingType).IsEqualTo(typeof(PropertyDefinition));
        await Assert.That(schema.Resolve(markupNamespace, member, argument)).IsNull();
        await Assert.That(schema.Resolve(markupNamespace, property, argument)).IsNull();
        await Assert.That(schema.Resolve(markupNamespace, member, argument, argument)).IsNull();
        await Assert.That(schema.Resolve(markupNamespace, property, argument, argument)).IsNull();
        await Assert.That(schema.Resolve(markupNamespace, memberArray)).IsNull();
        await Assert.That(schema.Resolve(markupNamespace, propertyArray)).IsNull();
        await Assert.That(schema.Resolve(markupNamespace, memberArray, argument)).IsNull();
        await Assert.That(schema.Resolve(markupNamespace, propertyArray, argument)).IsNull();
        await Assert.That(schema.Resolve(markupNamespace, memberArray, argument, argument)).IsNull();
        await Assert.That(schema.Resolve(markupNamespace, propertyArray, argument, argument)).IsNull();
    }

    /// <summary>Creates two ordered dynamic assemblies mapped to one fresh XML namespace.</summary>
    /// <returns>The schema, XML namespace, and emitted assemblies.</returns>
    private static (TestSchemaContext Schema, string XmlNamespace, Assembly First, Assembly Second) CreateFixture()
    {
        string id = Guid.NewGuid().ToString("N");
        string xmlNamespace = $"urn:rpf:namespace-precedence:{id}";
        AssemblyBuilder first = CreateAssembly($"Rpf.Precedence.First.{id}", xmlNamespace, "First");
        ModuleBuilder firstModule = first.DefineDynamicModule("Main");
        _ = DefineType(firstModule, "First.PickExtension");
        _ = DefineType(firstModule, "First.GenericExtension`1", generic: true);
        _ = DefineType(firstModule, "First.OnlyExtension");
        _ = DefineType(firstModule, "First.OnlyGenericExtension`1", generic: true);
        _ = DefineType(firstModule, "First.Box`1", generic: true, valueTypeConstraint: true);

        AssemblyBuilder second = CreateAssembly($"Rpf.Precedence.Second.{id}", xmlNamespace, "Second");
        ModuleBuilder secondModule = second.DefineDynamicModule("Main");
        _ = DefineType(secondModule, SecondPickTypeName);
        _ = DefineType(secondModule, "Second.Generic`1", generic: true);
        _ = DefineType(secondModule, "Second.Box`1", generic: true);

        return (new([first, second]), xmlNamespace, first, second);
    }

    /// <summary>Creates an assembly with an XML namespace declaration.</summary>
    /// <param name="name">The assembly name.</param>
    /// <param name="xmlNamespace">The XML namespace URI.</param>
    /// <param name="clrNamespace">The CLR namespace mapped to the URI.</param>
    /// <returns>The dynamic assembly.</returns>
    private static AssemblyBuilder CreateAssembly(string name, string xmlNamespace, string clrNamespace)
    {
        AssemblyBuilder assembly = AssemblyBuilder.DefineDynamicAssembly(new(name), AssemblyBuilderAccess.Run);
        ConstructorInfo constructor = typeof(XmlnsDefinitionAttribute).GetConstructor([typeof(string), typeof(string)])
            ?? throw new InvalidOperationException("The XML namespace definition constructor was not found.");
        assembly.SetCustomAttribute(new(constructor, [xmlNamespace, clrNamespace]));
        return assembly;
    }

    /// <summary>Defines a public fixture type with an optional generic value-type constraint.</summary>
    /// <param name="module">The module receiving the type.</param>
    /// <param name="name">The full CLR type name.</param>
    /// <param name="generic">Whether the type has one generic parameter.</param>
    /// <param name="valueTypeConstraint">Whether the generic parameter requires a non-nullable value type.</param>
    /// <returns>The created type.</returns>
    private static Type DefineType(ModuleBuilder module, string name, bool generic = false, bool valueTypeConstraint = false)
    {
        TypeBuilder builder = module.DefineType(name, TypeAttributes.Public);
        if (generic)
        {
            GenericTypeParameterBuilder parameter = builder.DefineGenericParameters("T")[0];
            if (valueTypeConstraint)
            {
                parameter.SetGenericParameterAttributes(GenericParameterAttributes.NotNullableValueTypeConstraint | GenericParameterAttributes.DefaultConstructorConstraint);
                parameter.SetBaseTypeConstraint(typeof(ValueType));
            }
        }

        return builder.CreateType() ?? throw new InvalidOperationException("The dynamic type was not created.");
    }

    /// <summary>Exposes the schema's protected qualified-name lookup to tests.</summary>
    /// <param name="assemblies">The assemblies to search in order.</param>
    private sealed class TestSchemaContext(IEnumerable<Assembly> assemblies) : XamlSchemaContext(assemblies)
    {
        /// <summary>Resolves a qualified name with optional generic arguments.</summary>
        /// <param name="xmlNamespace">The XML namespace URI.</param>
        /// <param name="name">The XAML type name.</param>
        /// <param name="arguments">The generic type arguments.</param>
        /// <returns>The resolved descriptor, or null.</returns>
        internal XamlType? Resolve(string xmlNamespace, string name, params XamlType[] arguments) => GetXamlType(xmlNamespace, name, arguments);
    }
}
