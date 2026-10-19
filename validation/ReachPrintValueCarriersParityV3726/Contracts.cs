// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Printing;
using System.Reflection;

namespace ReachPrintValueCarriersParityV3726;

/// <summary>Tests the portable managed behavior and metadata of the ReachFramework page value carriers.</summary>
public sealed class Contracts
{
    /// <summary>Every media-size constructor preserves its supplied values without validation.</summary>
    [Test]
    public void MediaSizeConstructorsPreserveRawValues()
    {
        const double Width = -12.5;
        var named = new PageMediaSize((PageMediaSizeName)int.MaxValue);
        Require((int)named.PageMediaSizeName!.Value == int.MaxValue, "Undefined media names must be retained.");
        Require(named.Width is null && named.Height is null, "The name-only constructor must leave dimensions unspecified.");

        var dimensions = new PageMediaSize(Width, double.NaN);
        Require(dimensions.PageMediaSizeName is null, "The dimensions-only constructor must leave the media name unspecified.");
        EqualBits(Width, dimensions.Width!.Value);
        EqualBits(double.NaN, dimensions.Height!.Value);

        var complete = new PageMediaSize(PageMediaSizeName.ISOA4, double.NegativeInfinity, -0.0);
        Require(complete.PageMediaSizeName == PageMediaSizeName.ISOA4, "The named dimensions constructor must retain the name.");
        EqualBits(double.NegativeInfinity, complete.Width!.Value);
        EqualBits(-0.0, complete.Height!.Value);

        var positiveExtreme = new PageMediaSize(0.0, double.PositiveInfinity);
        EqualBits(0.0, positiveExtreme.Width!.Value);
        EqualBits(double.PositiveInfinity, positiveExtreme.Height!.Value);

        var finiteExtremes = new PageMediaSize(PageMediaSizeName.Unknown, double.MinValue, double.MaxValue);
        EqualBits(double.MinValue, finiteExtremes.Width!.Value);
        EqualBits(double.MaxValue, finiteExtremes.Height!.Value);
    }

    /// <summary>Every resolution constructor preserves signed components and undefined enum values.</summary>
    [Test]
    public void ResolutionConstructorsPreserveRawValues()
    {
        const int NegativeResolution = -300;
        var numeric = new PageResolution(int.MinValue, int.MaxValue);
        Require(numeric.X == int.MinValue && numeric.Y == int.MaxValue, "Numeric components must remain unvalidated.");
        Require(numeric.QualitativeResolution is null, "The numeric constructor must leave quality unspecified.");

        var qualitative = new PageResolution((PageQualitativeResolution)(-1));
        Require(qualitative.X is null && qualitative.Y is null, "The qualitative constructor must leave components unspecified.");
        Require((int)qualitative.QualitativeResolution!.Value == -1, "Undefined qualitative values must be retained.");

        var complete = new PageResolution(NegativeResolution, 0, PageQualitativeResolution.High);
        Require(complete.X == NegativeResolution && complete.Y == 0, "The complete constructor must retain both numeric components.");
        Require(complete.QualitativeResolution == PageQualitativeResolution.High, "The complete constructor must retain quality.");
    }

    /// <summary>The canonical text forms preserve literal markers and use the active numeric culture.</summary>
    [Test]
    public void ToStringUsesCanonicalCurrentCultureForms()
    {
        const double MediaTextWidth = 12.5;
        const double MediaTextHeight = -4.25;
        const double NamedTextWidth = 1.5;
        const double NamedTextHeight = 2.5;
        const int TextResolutionX = -72;
        const int TextResolutionY = 144;
        const int StandardResolutionX = 300;
        const int StandardResolutionY = 600;
        var originalCulture = CultureInfo.CurrentCulture;
        var testCulture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        testCulture.NumberFormat.NumberDecimalSeparator = ",";
        testCulture.NumberFormat.NegativeSign = "~";
        try
        {
            CultureInfo.CurrentCulture = testCulture;
            Require(
                new PageMediaSize(PageMediaSizeName.NorthAmericaLetter).ToString() == "NorthAmericaLetter (Null x Null)",
                "The name-only media text must identify unspecified dimensions.");
            Require(
                new PageMediaSize(MediaTextWidth, MediaTextHeight).ToString() == "Null (12,5 x ~4,25)",
                "Media dimensions must use the current culture.");
            Require(
                new PageMediaSize(PageMediaSizeName.ISOA4, NamedTextWidth, NamedTextHeight).ToString() == "ISOA4 (1,5 x 2,5)",
                "Named media dimensions must use the canonical form.");
            Require(
                new PageResolution(PageQualitativeResolution.Draft).ToString() == "Null x Null (QualitativeResolution: Draft)",
                "Qualitative-only text must identify unspecified components.");
            Require(
                new PageResolution(TextResolutionX, TextResolutionY).ToString() == "~72 x 144 (QualitativeResolution: Null)",
                "Numeric resolution text must use the current culture.");
            Require(
                new PageResolution(StandardResolutionX, StandardResolutionY, PageQualitativeResolution.Normal).ToString() ==
                    "300 x 600 (QualitativeResolution: Normal)",
                "Complete resolution text must use the canonical form.");
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    /// <summary>The carriers retain System.Object reference equality and hashing.</summary>
    [Test]
    public void EqualityAndHashingRemainObjectIdentityBased()
    {
        const double IdentityWidth = 10;
        const double IdentityHeight = 20;
        const int StandardResolutionX = 300;
        const int StandardResolutionY = 600;
        object firstMedia = new PageMediaSize(PageMediaSizeName.ISOA4, IdentityWidth, IdentityHeight);
        var sameMedia = firstMedia;
        object equalMediaData = new PageMediaSize(PageMediaSizeName.ISOA4, IdentityWidth, IdentityHeight);
        Require(firstMedia.Equals(sameMedia), "An instance must equal its own reference.");
        Require(!firstMedia.Equals(equalMediaData), "Equal media data must not introduce value equality.");

        object firstResolution = new PageResolution(StandardResolutionX, StandardResolutionY, PageQualitativeResolution.High);
        var sameResolution = firstResolution;
        object equalResolutionData = new PageResolution(StandardResolutionX, StandardResolutionY, PageQualitativeResolution.High);
        Require(firstResolution.Equals(sameResolution), "A resolution instance must equal its own reference.");
        Require(!firstResolution.Equals(equalResolutionData), "Equal resolution data must not introduce value equality.");

        VerifyObjectIdentityMethods(typeof(PageMediaSize));
        VerifyObjectIdentityMethods(typeof(PageResolution));
    }

    /// <summary>Canonical ownership, type flags, members, parameters, fields and attributes match pinned evidence.</summary>
    [Test]
    public void ShapeMatchesReferenceRuntimeAndSource()
    {
        VerifyType(
            typeof(PageMediaSize),
            [
                ([typeof(PageMediaSizeName)], ["mediaSizeName"]),
                ([typeof(double), typeof(double)], ["width", "height"]),
                ([typeof(PageMediaSizeName), typeof(double), typeof(double)], ["mediaSizeName", "width", "height"]),
            ],
            [("PageMediaSizeName", typeof(PageMediaSizeName?)), ("Width", typeof(double?)), ("Height", typeof(double?))],
            [("_mediaSizeName", typeof(PageMediaSizeName?)), ("_width", typeof(double?)), ("_height", typeof(double?))]);
        VerifyType(
            typeof(PageResolution),
            [
                ([typeof(int), typeof(int)], ["resolutionX", "resolutionY"]),
                ([typeof(PageQualitativeResolution)], ["qualitative"]),
                ([typeof(int), typeof(int), typeof(PageQualitativeResolution)], ["resolutionX", "resolutionY", "qualitative"]),
            ],
            [("X", typeof(int?)), ("Y", typeof(int?)), ("QualitativeResolution", typeof(PageQualitativeResolution?))],
            [("_x", typeof(int?)), ("_y", typeof(int?)), ("_qualitative", typeof(PageQualitativeResolution?))]);
    }

    /// <summary>Checks one canonical value-carrier type.</summary>
    /// <param name="type">The type to inspect.</param>
    /// <param name="constructors">The expected constructor signatures and parameter names.</param>
    /// <param name="properties">The expected declared properties.</param>
    /// <param name="fields">The expected private runtime/source fields.</param>
    private static void VerifyType(
        Type type,
        (Type[] Types, string[] Names)[] constructors,
        (string Name, Type Type)[] properties,
        (string Name, Type Type)[] fields)
    {
        const TypeAttributes CanonicalTypeAttributes = TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit;
        Require(type.Assembly.GetName().Name == "ReachFramework", "Physical ownership must be ReachFramework.");
        Require(type.Namespace == "System.Printing" && type.BaseType == typeof(object), "Namespace and direct base type must match WPF.");
        Require(type.Attributes == CanonicalTypeAttributes && !type.IsGenericType, "Type flags must be public, sealed and BeforeFieldInit.");
        Require(type.GetInterfaces().Length == 0, "The canonical carriers implement no interfaces.");
        Require(type.GetCustomAttributesData().Count == 0, "The canonical type has no custom attributes.");

        var actualConstructors = type.GetConstructors();
        Require(actualConstructors.Length == constructors.Length, "Constructor count must match.");
        foreach (var expected in constructors)
        {
            var constructor = type.GetConstructor(expected.Types);
            Require(constructor is not null, "Every canonical constructor signature must exist.");
            VerifyConstructor(constructor!, expected.Names);
        }

        const BindingFlags DeclaredPublic = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
        var actualProperties = type.GetProperties(DeclaredPublic);
        Require(actualProperties.Length == properties.Length, "Only canonical properties may be public.");
        Require(type.GetFields(DeclaredPublic).Length == 0 && type.GetEvents(DeclaredPublic).Length == 0, "No public fields or events may be introduced.");
        foreach (var expected in properties)
        {
            VerifyProperty(type.GetProperty(expected.Name, DeclaredPublic)!, expected.Type);
        }

        var toString = type.GetMethod(nameof(ToString), DeclaredPublic)!;
        const MethodAttributes ToStringAttributes = MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig;
        Require(toString.Attributes == ToStringAttributes, "ToString method flags must match WPF.");
        Require(toString.ReturnType == typeof(string) && toString.GetParameters().Length == 0, "ToString signature must match WPF.");
        Require(toString.GetBaseDefinition().DeclaringType == typeof(object), "ToString must override System.Object.ToString.");
        Require(
            toString.GetCustomAttributesData().Count == 0 && toString.ReturnParameter.GetCustomAttributesData().Count == 0,
            "ToString and its return have no custom attributes.");
        Require(type.GetMethods(DeclaredPublic).Length == properties.Length + 1, "Only property getters and ToString may be declared public methods.");

        VerifyPrivateFields(type, fields);
    }

    /// <summary>Checks canonical constructor flags, attributes and parameters.</summary>
    /// <param name="constructor">The constructor to inspect.</param>
    /// <param name="names">The canonical parameter names.</param>
    private static void VerifyConstructor(ConstructorInfo constructor, string[] names)
    {
        const MethodAttributes ConstructorAttributes =
            MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName;
        Require(constructor.Attributes == ConstructorAttributes, "Constructor flags must match WPF.");
        Require(constructor.GetCustomAttributesData().Count == 0, "Constructors declare no custom attributes.");
        var parameters = constructor.GetParameters();
        Require(parameters.Length == names.Length, "Constructor arity must match.");
        for (var index = 0; index < parameters.Length; index++)
        {
            Require(parameters[index].Name == names[index], "Constructor parameter names must match.");
            Require(parameters[index].Attributes == ParameterAttributes.None, "Constructor parameters have no flags.");
            Require(parameters[index].GetCustomAttributesData().Count == 0, "Constructor parameters declare no custom attributes.");
        }
    }

    /// <summary>Checks one getter-only property and accessor.</summary>
    /// <param name="property">The property to inspect.</param>
    /// <param name="propertyType">The canonical property type.</param>
    private static void VerifyProperty(PropertyInfo property, Type propertyType)
    {
        const MethodAttributes GetterAttributes = MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName;
        Require(property.PropertyType == propertyType && property.Attributes == PropertyAttributes.None, "Property type and flags must match.");
        Require(property.GetMethod is not null && property.SetMethod is null, "Properties must expose only public getters.");
        var getter = property.GetMethod!;
        Require(getter.Attributes == GetterAttributes && getter.GetParameters().Length == 0, "Getter flags and arity must match.");
        Require(
            property.GetCustomAttributesData().Count == 0 && getter.GetCustomAttributesData().Count == 0 &&
            getter.ReturnParameter.GetCustomAttributesData().Count == 0,
            "Properties, getters and returns declare no custom attributes.");
    }

    /// <summary>Checks the exact source-backed private storage fields.</summary>
    /// <param name="type">The carrier type.</param>
    /// <param name="fields">The canonical private fields.</param>
    private static void VerifyPrivateFields(Type type, (string Name, Type Type)[] fields)
    {
        const BindingFlags DeclaredPrivate = BindingFlags.DeclaredOnly | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        var actualFields = type.GetFields(DeclaredPrivate);
        Require(actualFields.Length == fields.Length, "Private field count must match the genuine source.");
        foreach (var expected in fields)
        {
            var field = type.GetField(expected.Name, DeclaredPrivate)!;
            Require(field.FieldType == expected.Type && field.Attributes == FieldAttributes.Private, "Private field type and flags must match.");
            Require(field.GetCustomAttributesData().Count == 0, "Private fields declare no emitted custom attributes.");
        }
    }

    /// <summary>Checks that equality and hashing are inherited without carrier overrides.</summary>
    /// <param name="type">The carrier type.</param>
    private static void VerifyObjectIdentityMethods(Type type)
    {
        Require(type.GetMethod(nameof(Equals), [typeof(object)])!.DeclaringType == typeof(object), "Equals must remain inherited from System.Object.");
        Require(type.GetMethod(nameof(GetHashCode), Type.EmptyTypes)!.DeclaringType == typeof(object), "GetHashCode must remain inherited from System.Object.");
    }

    /// <summary>Checks an exact floating-point bit pattern.</summary>
    /// <param name="expected">The expected value.</param>
    /// <param name="actual">The actual value.</param>
    private static void EqualBits(double expected, double actual) =>
        Require(BitConverter.DoubleToInt64Bits(expected) == BitConverter.DoubleToInt64Bits(actual), "Floating-point bits must be retained exactly.");

    /// <summary>Throws when a contract assertion fails.</summary>
    /// <param name="condition">Whether the assertion passed.</param>
    /// <param name="message">The failure message.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }
}
