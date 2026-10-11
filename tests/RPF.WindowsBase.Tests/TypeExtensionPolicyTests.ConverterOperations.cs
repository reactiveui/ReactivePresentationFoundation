// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises converter descriptors, unchanged state and inherited BCL fallbacks.</summary>
public sealed partial class TypeExtensionPolicyTests
{
    /// <summary>Acquires the converter through the public consumer path only.</summary>
    /// <returns>The real attributed converter.</returns>
    private static TypeConverter PublicConverter()
    {
        var converter = TypeDescriptor.GetConverter(typeof(TypeExtension));
        Require(
            converter.GetType().FullName == "System.Windows.Markup.TypeExtensionConverter" && converter.GetType().Assembly == typeof(TypeExtension).Assembly,
            "TypeDescriptor discovers the real converter owned by the replacement assembly.");
        return converter;
    }

    /// <summary>Checks a complete descriptor for the current public Type without invoking it.</summary>
    /// <param name="state">The independently constructed public state.</param>
    /// <param name="withContext">Whether to pass the real descriptor context.</param>
    /// <param name="throwOnService">Whether an unexpected context service call throws.</param>
    private static void ConverterDescriptor(ConverterState state, bool withContext = false, bool throwOnService = false)
    {
        var (extension, resolver) = ConverterInstance(state);
        var expectedType = extension.Type;
        var expectedName = extension.TypeName;
        var resolutions = resolver.Resolutions;
        var services = resolver.Services;
        var context = new ConverterContext(extension, throwOnService);
        var converted = PublicConverter().ConvertTo(withContext ? context : null, CultureInfo.InvariantCulture, extension, typeof(InstanceDescriptor));
        Require(converted is InstanceDescriptor, "The public conversion returns a real construction descriptor.");
        var descriptor = (InstanceDescriptor)converted!;
        Require(
            descriptor.MemberInfo is ConstructorInfo { IsPublic: true } constructor && constructor.DeclaringType == typeof(TypeExtension)
                && constructor.GetParameters() is [{ ParameterType: var parameterType }] && parameterType == typeof(Type),
            "Every state, including an unresolved name and a derived extension, uses the base public Type constructor.");
        var arguments = new object?[descriptor.Arguments.Count];
        descriptor.Arguments.CopyTo(arguments, 0);
        Require(
            descriptor.IsComplete && arguments is [var argument] && ReferenceEquals(argument, expectedType),
            "The descriptor retains exactly the current Type, including null, and is never invoked by this test.");
        State(extension, expectedType, expectedName);
        Require(resolver.Resolutions == resolutions && resolver.Services == services, "Conversion adds no resolver calls.");
        Require(context.Calls == 0, "The converter does not consult any real descriptor-context member.");
    }

    /// <summary>Checks inherited string conversion including a real derived ToString override.</summary>
    /// <param name="state">The source state.</param>
    /// <param name="withContext">Whether to supply the real context.</param>
    private static void ConverterString(ConverterState state, bool withContext = false)
    {
        var (extension, resolver) = ConverterInstance(state);
        var context = new ConverterContext(extension);
        var expected = state == ConverterState.Derived ? ConverterDerived.Text : typeof(TypeExtension).FullName;
        var calls = resolver.Resolutions;
        Require(
            PublicConverter().ConvertTo(withContext ? context : null, CultureInfo.InvariantCulture, extension, typeof(string)) is string text && text == expected,
            "String conversion uses the existing BCL ToString fallback.");
        Require(context.Calls == 0 && resolver.Resolutions == calls, "String conversion consults no context or resolver.");
    }

    /// <summary>Checks public capability and inherited descriptor input support.</summary>
    /// <param name="withContext">Whether to supply a real context.</param>
    private static void ConverterCapabilities(bool withContext)
    {
        var converter = PublicConverter();
        var context = new ConverterContext(new TypeExtension());
        var actualContext = withContext ? context : null;
        foreach (var type in new Type?[] { null, typeof(string), typeof(Type), typeof(InstanceDescriptor), typeof(object), typeof(int) })
        {
            Require(converter.CanConvertFrom(actualContext, type!) == (type == typeof(InstanceDescriptor)), "Only BCL descriptor input is supported among the observed input types.");
            Require(
                converter.CanConvertTo(actualContext, type) == (type == typeof(InstanceDescriptor) || type == typeof(string)),
                "Descriptor output augments the BCL string capability.");
        }

        Require(context.Calls == 0, "Capability checks do not consult descriptor context services.");
    }

    /// <summary>Checks an unsupported destination through the base fallback.</summary>
    /// <param name="state">The source state.</param>
    /// <param name="destination">The unsupported destination.</param>
    private static void ConverterUnsupported(ConverterState state, Type destination)
    {
        var (extension, _) = ConverterInstance(state);
        _ = Expect<NotSupportedException>(() => PublicConverter().ConvertTo(null, CultureInfo.InvariantCulture, extension, destination));
    }

    /// <summary>Checks destination validation takes precedence over null/wrong values.</summary>
    /// <param name="value">The source value.</param>
    private static void ConverterNullDestination(object? value)
    {
        var error = Expect<ArgumentNullException>(() => PublicConverter().ConvertTo(null, CultureInfo.InvariantCulture, value, null!));
        Require(error.ParamName == "destinationType", "Null destination is validated before any descriptor value cast.");
    }

    /// <summary>Checks the custom descriptor value error remains distinct from null destination.</summary>
    /// <param name="value">The invalid source.</param>
    private static void ConverterInvalidDescriptor(object? value)
    {
        var error = Expect<ArgumentException>(() => PublicConverter().ConvertTo(null, CultureInfo.InvariantCulture, value, typeof(InstanceDescriptor)));
        Require(
            error.GetType() == typeof(ArgumentException) && error.ParamName is null && error.Message == "'value' must be of type 'TypeExtension'.",
            "Invalid descriptor values preserve the observed plain argument error.");
    }

    /// <summary>Checks null and unrelated values retain BCL string conversion.</summary>
    /// <param name="value">The real input.</param>
    /// <param name="expected">The actual expected fallback text.</param>
    private static void ConverterWrongString(object? value, string expected) => Require(
        PublicConverter().ConvertTo(null, CultureInfo.InvariantCulture, value, typeof(string)) is string text && text == expected,
        "The BCL string fallback is not restricted to TypeExtension instances.");

    /// <summary>Checks a real user ToString exception is not wrapped or replaced.</summary>
    private static void ConverterThrowingString()
    {
        var original = new InvalidOperationException("own converter ToString");
        var actual = Expect<InvalidOperationException>(() => PublicConverter().ConvertTo(null, CultureInfo.InvariantCulture, new ConverterThrowingText(original), typeof(string)));
        Require(ReferenceEquals(actual, original), "Inherited conversion preserves original ToString error identity.");
    }

    /// <summary>Checks unsupported public inputs continue through the BCL conversion policy.</summary>
    /// <param name="value">The unrelated input.</param>
    private static void ConverterFromRejected(object? value) =>
        _ = Expect<NotSupportedException>(() => PublicConverter().ConvertFrom(null, CultureInfo.InvariantCulture, value!));

    /// <summary>Uses a public own constructor to verify inherited ConvertFrom support without invoking any official descriptor.</summary>
    private static void ConverterFromDescriptor()
    {
        var descriptor = new InstanceDescriptor(typeof(ConverterText).GetConstructor(Type.EmptyTypes)!, Array.Empty<object>());
        Require(PublicConverter().ConvertFrom(null, CultureInfo.InvariantCulture, descriptor) is ConverterText, "BCL ConvertFrom can materialize the supplied own public descriptor.");
    }
}
