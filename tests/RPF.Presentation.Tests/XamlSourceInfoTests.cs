// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Diagnostics;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the passive XAML source information carrier.</summary>
public sealed class XamlSourceInfoTests
{
    /// <summary>The compiler markers emitted on an unoptimized auto-property field.</summary>
    private const int DebugFieldAttributeCount = 2;

    /// <summary>The number of stored values.</summary>
    private const int PayloadCount = 3;

    /// <summary>The number of generated accessors.</summary>
    private const int AccessorCount = PayloadCount * 2;

    /// <summary>The null-URI test line number.</summary>
    private const int NullLineNumber = -17;

    /// <summary>The null-URI test line position.</summary>
    private const int NullLinePosition = 29;

    /// <summary>The first independent instance line number.</summary>
    private const int FirstLineNumber = 1;

    /// <summary>The first independent instance line position.</summary>
    private const int FirstLinePosition = 2;

    /// <summary>The second independent instance line number.</summary>
    private const int SecondLineNumber = 3;

    /// <summary>The second independent instance line position.</summary>
    private const int SecondLinePosition = 4;

    /// <summary>The genuine runtime debugger display text.</summary>
    private const string DebuggerDisplayText =
        "{line={LineNumber}, offset={LinePosition}, uri={SourceUri}}";

    /// <summary>Checks URI identity and arbitrary signed coordinate storage.</summary>
    /// <param name="lineNumber">The supplied line number.</param>
    /// <param name="linePosition">The supplied line position.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0, 0)]
    [Arguments(-1, -2)]
    [Arguments(int.MinValue, int.MaxValue)]
    [Arguments(int.MaxValue, int.MinValue)]
    public async Task ConstructorPreservesReferenceAndSignedValues(int lineNumber, int linePosition)
    {
        var source = new Uri("views/shell.xaml?revision=1#root", UriKind.Relative);
        var value = new XamlSourceInfo(source, lineNumber, linePosition);

        await Assert.That(value.SourceUri).IsSameReferenceAs(source);
        await Assert.That(value.LineNumber).IsEqualTo(lineNumber);
        await Assert.That(value.LinePosition).IsEqualTo(linePosition);
    }

    /// <summary>Checks that a null URI is accepted and preserved without validation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstructorAcceptsNullUri()
    {
        var value = new XamlSourceInfo(null!, NullLineNumber, NullLinePosition);

        await Assert.That(value.SourceUri).IsNull();
        await Assert.That(value.LineNumber).IsEqualTo(NullLineNumber);
        await Assert.That(value.LinePosition).IsEqualTo(NullLinePosition);
    }

    /// <summary>Checks that separate carriers retain separate references and values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InstancesRetainIndependentValues()
    {
        var firstUri = new Uri("https://example.test/first.xaml", UriKind.Absolute);
        var secondUri = new Uri("second.xaml", UriKind.Relative);
        var first = new XamlSourceInfo(firstUri, FirstLineNumber, FirstLinePosition);
        var second = new XamlSourceInfo(secondUri, SecondLineNumber, SecondLinePosition);

        await Assert.That(first.SourceUri).IsSameReferenceAs(firstUri);
        await Assert.That(first.LineNumber).IsEqualTo(FirstLineNumber);
        await Assert.That(first.LinePosition).IsEqualTo(FirstLinePosition);
        await Assert.That(second.SourceUri).IsSameReferenceAs(secondUri);
        await Assert.That(second.LineNumber).IsEqualTo(SecondLineNumber);
        await Assert.That(second.LinePosition).IsEqualTo(SecondLinePosition);
    }

    /// <summary>Checks exact runtime owner, type, constructor, property, accessor and field metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1523", Justification = "One cohesive reflection test covers the complete selected-type contract.")]
    public async Task MatchesRuntimeMetadataShape()
    {
        const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        const TypeAttributes ExpectedTypeAttributes = TypeAttributes.Public | TypeAttributes.BeforeFieldInit;
        var type = typeof(XamlSourceInfo);

        await Assert.That(type.Assembly.GetName().Name).IsEqualTo("PresentationCore");
        await Assert.That(type.FullName).IsEqualTo("System.Windows.Diagnostics.XamlSourceInfo");
        await Assert.That(type.Attributes).IsEqualTo(ExpectedTypeAttributes);
        await Assert.That(type.BaseType).IsEqualTo(typeof(object));
        await Assert.That(type.IsAbstract).IsFalse();
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.IsGenericType).IsFalse();
        await Assert.That(type.GetInterfaces().Length).IsEqualTo(0);
        await Assert.That(type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Length).IsEqualTo(0);
        await VerifyDebuggerDisplay(type.GetCustomAttributesData());

        var constructors = type.GetConstructors(Declared);
        await Assert.That(constructors.Length).IsEqualTo(1);
        var constructor = constructors[0];
        const MethodAttributes ConstructorAttributes = MethodAttributes.Public | MethodAttributes.HideBySig |
            MethodAttributes.SpecialName | MethodAttributes.RTSpecialName;
        await Assert.That(constructor.Attributes).IsEqualTo(ConstructorAttributes);
        await Assert.That(constructor.GetMethodImplementationFlags()).IsEqualTo(MethodImplAttributes.IL);
        await Assert.That(constructor.GetCustomAttributesData().Count).IsEqualTo(0);
        var parameters = constructor.GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(PayloadCount);
        await VerifyParameter(parameters[0], "sourceUri", typeof(Uri), expectObliviousReference: true);
        await VerifyParameter(parameters[1], "lineNumber", typeof(int), expectObliviousReference: false);
        await VerifyParameter(parameters[2], "linePosition", typeof(int), expectObliviousReference: false);

        await VerifyProperty(type, nameof(XamlSourceInfo.SourceUri), typeof(Uri), "<SourceUri>k__BackingField", expectObliviousReference: true);
        await VerifyProperty(type, nameof(XamlSourceInfo.LineNumber), typeof(int), "<LineNumber>k__BackingField", expectObliviousReference: false);
        await VerifyProperty(type, nameof(XamlSourceInfo.LinePosition), typeof(int), "<LinePosition>k__BackingField", expectObliviousReference: false);
        await Assert.That(type.GetProperties(Declared).Length).IsEqualTo(PayloadCount);
        await Assert.That(type.GetMethods(Declared).Length).IsEqualTo(AccessorCount);
        await Assert.That(type.GetFields(Declared).Length).IsEqualTo(PayloadCount);
        await Assert.That(type.GetEvents(Declared).Length).IsEqualTo(0);
    }

    /// <summary>Checks the single exact runtime type attribute.</summary>
    /// <param name="attributes">The selected type attributes.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyDebuggerDisplay(IList<CustomAttributeData> attributes)
    {
        await Assert.That(attributes.Count).IsEqualTo(1);
        var attribute = attributes[0];
        await Assert.That(attribute.AttributeType).IsEqualTo(typeof(DebuggerDisplayAttribute));
        await Assert.That(attribute.ConstructorArguments.Count).IsEqualTo(1);
        await Assert.That(attribute.ConstructorArguments[0].ArgumentType).IsEqualTo(typeof(string));
        await Assert.That(attribute.ConstructorArguments[0].Value).IsEqualTo(DebuggerDisplayText);
        await Assert.That(attribute.NamedArguments.Count).IsEqualTo(0);
    }

    /// <summary>Checks one constructor or setter parameter.</summary>
    /// <param name="parameter">The reflected parameter.</param>
    /// <param name="expectedName">The exact metadata name.</param>
    /// <param name="expectedType">The exact metadata type.</param>
    /// <param name="expectObliviousReference">Whether oblivious reference nullability must be checked.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyParameter(
        ParameterInfo parameter,
        string expectedName,
        Type expectedType,
        bool expectObliviousReference)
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
        if (!expectObliviousReference)
        {
            return;
        }

        await Assert.That(new NullabilityInfoContext().Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Checks one canonical private-set auto-property.</summary>
    /// <param name="type">The selected type.</param>
    /// <param name="propertyName">The property name.</param>
    /// <param name="propertyType">The property type.</param>
    /// <param name="fieldName">The backing-field name.</param>
    /// <param name="expectObliviousReference">Whether oblivious reference nullability must be checked.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyProperty(
        Type type,
        string propertyName,
        Type propertyType,
        string fieldName,
        bool expectObliviousReference)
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
        if (expectObliviousReference)
        {
            var nullability = new NullabilityInfoContext().Create(property);
            await Assert.That(nullability.ReadState).IsEqualTo(NullabilityState.Unknown);
            await Assert.That(nullability.WriteState).IsEqualTo(NullabilityState.Unknown);
        }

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
        await VerifyParameter(setterParameters[0], "value", propertyType, expectObliviousReference);

        var field = type.GetField(fieldName, Declared)!;
        await Assert.That(field.FieldType).IsEqualTo(propertyType);
        await Assert.That(field.Attributes).IsEqualTo(FieldAttributes.Private);
        await VerifyBackingFieldAttributes(field.GetCustomAttributesData());
    }

    /// <summary>Checks the sole auto-property compiler marker.</summary>
    /// <param name="attributes">The emitted attributes.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyCompilerGeneratedOnly(IList<CustomAttributeData> attributes)
    {
        await Assert.That(attributes.Count).IsEqualTo(1);
        await Assert.That(attributes[0].AttributeType).IsEqualTo(typeof(CompilerGeneratedAttribute));
    }

    /// <summary>Checks auto-property field markers while accounting for unoptimized compiler output.</summary>
    /// <param name="attributes">The emitted field attributes.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyBackingFieldAttributes(IList<CustomAttributeData> attributes)
    {
        if (attributes.Count == 1)
        {
            await VerifyCompilerGeneratedOnly(attributes);
            return;
        }

        await Assert.That(attributes.Count).IsEqualTo(DebugFieldAttributeCount);
        await Assert.That(typeof(XamlSourceInfo).Assembly.GetCustomAttribute<DebuggableAttribute>()?.IsJITOptimizerDisabled).IsTrue();
        await Assert.That(attributes[0].AttributeType).IsEqualTo(typeof(CompilerGeneratedAttribute));
        var debuggerBrowsable = attributes[1];
        await Assert.That(debuggerBrowsable.AttributeType).IsEqualTo(typeof(DebuggerBrowsableAttribute));
        await Assert.That(debuggerBrowsable.ConstructorArguments.Count).IsEqualTo(1);
        await Assert.That(debuggerBrowsable.ConstructorArguments[0].ArgumentType).IsEqualTo(typeof(DebuggerBrowsableState));
        await Assert.That(debuggerBrowsable.ConstructorArguments[0].Value).IsEqualTo((int)DebuggerBrowsableState.Never);
        await Assert.That(debuggerBrowsable.NamedArguments.Count).IsEqualTo(0);
    }
}
