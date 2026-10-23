// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Diagnostics;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the passive resource-dictionary information carrier.</summary>
public sealed class ResourceDictionaryInfoTests
{
    /// <summary>The number of values stored by <see cref="ResourceDictionaryInfo"/>.</summary>
    private const int InfoPayloadCount = 4;

    /// <summary>The getter and setter count emitted for each auto-property.</summary>
    private const int AccessorCountPerProperty = 2;

    /// <summary>The genuine debugger display text.</summary>
    private const string DebuggerDisplayText =
        "Assembly = {Assembly?.GetName()?.Name}, ResourceDictionary SourceUri = {SourceUri?.AbsoluteUri}";

    /// <summary>Checks that the information carrier stores exact references, including nulls.</summary>
    /// <param name="useNulls">Whether every constructor input is null.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ResourceDictionaryInfoPreservesAllReferences(bool useNulls)
    {
        Assembly? assembly = useNulls ? null : typeof(ResourceDictionaryInfoTests).Assembly;
        Assembly? resourceAssembly = useNulls ? null : typeof(Uri).Assembly;
        ResourceDictionary? dictionary = useNulls ? null : new ResourceDictionary();
        Uri? source = useNulls ? null : new Uri("resource.xaml", UriKind.Relative);
        var value = CreateInfo(assembly, resourceAssembly, dictionary, source);

        await Assert.That(value.Assembly).IsSameReferenceAs(assembly);
        await Assert.That(value.ResourceDictionaryAssembly).IsSameReferenceAs(resourceAssembly);
        await Assert.That(value.ResourceDictionary).IsSameReferenceAs(dictionary);
        await Assert.That(value.SourceUri).IsSameReferenceAs(source);
    }

    /// <summary>Checks exact owner, type, constructor, property, field and debugger metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1523", Justification = "One cohesive reflection test covers the complete information-carrier contract.")]
    public async Task ResourceDictionaryInfoMatchesRuntimeMetadataShape()
    {
        var type = typeof(ResourceDictionaryInfo);
        await Assert.That(type.FullName).IsEqualTo("System.Windows.Diagnostics.ResourceDictionaryInfo");
        await VerifyCommonTypeShape(type, typeof(object), expectedTypeAttributeCount: 1);

        var typeAttributes = type.GetCustomAttributesData();
        var debuggerDisplay = typeAttributes[0];
        await Assert.That(debuggerDisplay.AttributeType).IsEqualTo(typeof(DebuggerDisplayAttribute));
        await Assert.That(debuggerDisplay.ConstructorArguments.Count).IsEqualTo(1);
        await Assert.That(debuggerDisplay.ConstructorArguments[0].ArgumentType).IsEqualTo(typeof(string));
        await Assert.That(debuggerDisplay.ConstructorArguments[0].Value).IsEqualTo(DebuggerDisplayText);
        await Assert.That(debuggerDisplay.NamedArguments.Count).IsEqualTo(0);

        var constructor = GetInfoConstructor();
        await VerifyConstructor(
            constructor,
            ["assembly", "resourceDictionaryAssembly", "resourceDictionary", "sourceUri"],
            [typeof(Assembly), typeof(Assembly), typeof(ResourceDictionary), typeof(Uri)]);

        await VerifyAutoProperty(type, nameof(ResourceDictionaryInfo.Assembly), typeof(Assembly), "<Assembly>k__BackingField");
        await VerifyAutoProperty(type, nameof(ResourceDictionaryInfo.ResourceDictionaryAssembly), typeof(Assembly), "<ResourceDictionaryAssembly>k__BackingField");
        await VerifyAutoProperty(type, nameof(ResourceDictionaryInfo.ResourceDictionary), typeof(ResourceDictionary), "<ResourceDictionary>k__BackingField");
        await VerifyAutoProperty(type, nameof(ResourceDictionaryInfo.SourceUri), typeof(Uri), "<SourceUri>k__BackingField");
        await VerifyDeclaredCardinality(type, InfoPayloadCount);
    }

    /// <summary>Checks metadata shared by the selected public class.</summary>
    /// <param name="type">The selected type.</param>
    /// <param name="baseType">The expected direct base type.</param>
    /// <param name="expectedTypeAttributeCount">The exact custom-attribute count.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyCommonTypeShape(Type type, Type baseType, int expectedTypeAttributeCount)
    {
        const TypeAttributes ExpectedTypeAttributes = TypeAttributes.Public | TypeAttributes.BeforeFieldInit;
        await Assert.That(type.Assembly.GetName().Name).IsEqualTo("PresentationFramework");
        await Assert.That(type.Attributes).IsEqualTo(ExpectedTypeAttributes);
        await Assert.That(type.BaseType).IsEqualTo(baseType);
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsAbstract).IsFalse();
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.IsGenericType).IsFalse();
        await Assert.That(type.GetInterfaces().Length).IsEqualTo(0);
        await Assert.That(type.GetCustomAttributesData().Count).IsEqualTo(expectedTypeAttributeCount);
        await Assert.That(type.GetConstructors().Length).IsEqualTo(0);
        await Assert.That(type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Length).IsEqualTo(0);
    }

    /// <summary>Checks one genuine internal constructor.</summary>
    /// <param name="constructor">The constructor to inspect.</param>
    /// <param name="parameterNames">The exact parameter names.</param>
    /// <param name="parameterTypes">The exact parameter types.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyConstructor(
        ConstructorInfo constructor,
        IReadOnlyList<string> parameterNames,
        IReadOnlyList<Type> parameterTypes)
    {
        const MethodAttributes ExpectedAttributes = MethodAttributes.Assembly | MethodAttributes.HideBySig |
            MethodAttributes.SpecialName | MethodAttributes.RTSpecialName;
        await Assert.That(constructor.Attributes).IsEqualTo(ExpectedAttributes);
        await Assert.That(constructor.GetMethodImplementationFlags()).IsEqualTo(MethodImplAttributes.IL);
        await Assert.That(constructor.GetCustomAttributesData().Count).IsEqualTo(0);
        var parameters = constructor.GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(parameterNames.Count);
        for (var index = 0; index < parameters.Length; index++)
        {
            await VerifyParameter(parameters[index], parameterNames[index], parameterTypes[index]);
        }
    }

    /// <summary>Checks one canonical private-set auto-property and its backing field.</summary>
    /// <param name="type">The declaring type.</param>
    /// <param name="propertyName">The exact property name.</param>
    /// <param name="propertyType">The exact property type.</param>
    /// <param name="fieldName">The compiler-generated field name.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyAutoProperty(Type type, string propertyName, Type propertyType, string fieldName)
    {
        const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        const MethodAttributes GetterAttributes = MethodAttributes.Public |
            MethodAttributes.HideBySig | MethodAttributes.SpecialName;
        const MethodAttributes SetterAttributes = MethodAttributes.Private |
            MethodAttributes.HideBySig | MethodAttributes.SpecialName;
        var property = type.GetProperty(propertyName, Declared)!;
        await Assert.That(property.PropertyType).IsEqualTo(propertyType);
        await Assert.That(property.Attributes).IsEqualTo(PropertyAttributes.None);
        await Assert.That(property.GetIndexParameters().Length).IsEqualTo(0);
        await Assert.That(property.GetCustomAttributesData().Count).IsEqualTo(0);

        var nullability = new NullabilityInfoContext();
        await Assert.That(nullability.Create(property).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.Create(property).WriteState).IsEqualTo(NullabilityState.Unknown);

        var getter = property.GetMethod!;
        await Assert.That(getter.Attributes).IsEqualTo(GetterAttributes);
        await Assert.That(getter.GetMethodImplementationFlags()).IsEqualTo(MethodImplAttributes.IL);
        await Assert.That(getter.ReturnType).IsEqualTo(propertyType);
        await Assert.That(getter.GetParameters().Length).IsEqualTo(0);
        await Assert.That(getter.ReturnParameter.GetCustomAttributesData().Count).IsEqualTo(0);
        await VerifyCompilerGeneratedOnly(getter.GetCustomAttributesData());

        var setter = property.GetSetMethod(nonPublic: true)!;
        await Assert.That(property.GetSetMethod()).IsNull();
        await Assert.That(setter.Attributes).IsEqualTo(SetterAttributes);
        await Assert.That(setter.GetMethodImplementationFlags()).IsEqualTo(MethodImplAttributes.IL);
        await Assert.That(setter.ReturnType).IsEqualTo(typeof(void));
        await VerifyCompilerGeneratedOnly(setter.GetCustomAttributesData());
        var setterParameters = setter.GetParameters();
        await Assert.That(setterParameters.Length).IsEqualTo(1);
        await VerifyParameter(setterParameters[0], "value", propertyType);

        var field = type.GetField(fieldName, Declared)!;
        await Assert.That(field.FieldType).IsEqualTo(propertyType);
        await Assert.That(field.Attributes).IsEqualTo(FieldAttributes.Private);
        var attributes = field.GetCustomAttributesData();
        await VerifyBackingFieldAttributes(attributes);
    }

    /// <summary>Checks compiler metadata while allowing the Debug build's private debugger marker.</summary>
    /// <param name="attributes">The private backing field attributes.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyBackingFieldAttributes(IList<CustomAttributeData> attributes)
    {
        const int maximumAttributeCount = 2;
        var generatedCount = 0;
        foreach (var attribute in attributes)
        {
            if (attribute.AttributeType == typeof(CompilerGeneratedAttribute))
            {
                generatedCount++;
                continue;
            }

            await Assert.That(attribute.AttributeType).IsEqualTo(typeof(DebuggerBrowsableAttribute));
            await Assert.That(attribute.ConstructorArguments.Count).IsEqualTo(1);
            await Assert.That(attribute.ConstructorArguments[0].Value).IsEqualTo((int)DebuggerBrowsableState.Never);
            await Assert.That(attribute.NamedArguments.Count).IsEqualTo(0);
        }

        await Assert.That(generatedCount).IsEqualTo(1);
        await Assert.That(attributes.Count <= maximumAttributeCount).IsTrue();
    }

    /// <summary>Checks a required reference parameter and its oblivious nullability.</summary>
    /// <param name="parameter">The parameter to inspect.</param>
    /// <param name="expectedName">The exact metadata name.</param>
    /// <param name="expectedType">The exact metadata type.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyParameter(ParameterInfo parameter, string expectedName, Type expectedType)
    {
        await Assert.That(parameter.Name).IsEqualTo(expectedName);
        await Assert.That(parameter.ParameterType).IsEqualTo(expectedType);
        await Assert.That(parameter.Attributes).IsEqualTo(ParameterAttributes.None);
        await Assert.That(parameter.HasDefaultValue).IsFalse();
        await Assert.That(parameter.IsOptional).IsFalse();
        await Assert.That(parameter.IsOut).IsFalse();
        await Assert.That(parameter.GetRequiredCustomModifiers().Length).IsEqualTo(0);
        await Assert.That(parameter.GetOptionalCustomModifiers().Length).IsEqualTo(0);
        await Assert.That(parameter.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(new NullabilityInfoContext().Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Checks exact declared member cardinality for an auto-property carrier.</summary>
    /// <param name="type">The carrier type.</param>
    /// <param name="propertyCount">The expected property and field count.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyDeclaredCardinality(Type type, int propertyCount)
    {
        const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        await Assert.That(type.GetConstructors(Declared).Length).IsEqualTo(1);
        await Assert.That(type.GetProperties(Declared).Length).IsEqualTo(propertyCount);
        await Assert.That(type.GetMethods(Declared).Length).IsEqualTo(propertyCount * AccessorCountPerProperty);
        await Assert.That(type.GetFields(Declared).Length).IsEqualTo(propertyCount);
        await Assert.That(type.GetEvents(Declared).Length).IsEqualTo(0);
    }

    /// <summary>Checks the sole auto-accessor marker and rejects extra metadata.</summary>
    /// <param name="attributes">The emitted method attributes.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyCompilerGeneratedOnly(IList<CustomAttributeData> attributes)
    {
        await Assert.That(attributes.Count).IsEqualTo(1);
        await Assert.That(attributes[0].AttributeType).IsEqualTo(typeof(CompilerGeneratedAttribute));
    }

    /// <summary>Creates the information carrier through its genuine internal constructor.</summary>
    /// <param name="assembly">The using assembly.</param>
    /// <param name="resourceAssembly">The dictionary assembly.</param>
    /// <param name="dictionary">The resource dictionary.</param>
    /// <param name="source">The source URI.</param>
    /// <returns>The constructed carrier.</returns>
    private static ResourceDictionaryInfo CreateInfo(
        Assembly? assembly,
        Assembly? resourceAssembly,
        ResourceDictionary? dictionary,
        Uri? source) =>
        (ResourceDictionaryInfo)GetInfoConstructor().Invoke([assembly, resourceAssembly, dictionary, source]);

    /// <summary>Finds the genuine information-carrier constructor.</summary>
    /// <returns>The internal four-parameter constructor.</returns>
    private static ConstructorInfo GetInfoConstructor() =>
        typeof(ResourceDictionaryInfo).GetConstructor(
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
            null,
            [typeof(Assembly), typeof(Assembly), typeof(ResourceDictionary), typeof(Uri)],
            null)!;
}
