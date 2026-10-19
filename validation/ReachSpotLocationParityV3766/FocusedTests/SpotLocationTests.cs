// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Xps.Packaging;

namespace RPF.ReachFramework.Tests;

/// <summary>Verifies the passive XPS signature spot location carrier.</summary>
public sealed class SpotLocationTests
{
    /// <summary>The explicit constructor preserves the CLR defaults.</summary>
    [Test]
    public void ConstructorProvidesCanonicalDefaults()
    {
        var value = new SpotLocation();

        Require(value.PageUri is null, "PageUri must default to null.");
        EqualBits(0L, value.StartX, "StartX must default to positive zero.");
        EqualBits(0L, value.StartY, "StartY must default to positive zero.");
    }

    /// <summary>Every property stores the supplied reference or floating-point bit pattern without validation.</summary>
    [Test]
    public void PropertiesPreserveReferencesAndDoubleBits()
    {
        long[] patterns =
        [
            0L,
            long.MinValue,
            1L,
            -1L,
            0x7ff0000000000000L,
            unchecked((long)0xfff0000000000000UL),
            0x7fefffffffffffffL,
            unchecked((long)0xffefffffffffffffUL),
            0x7ff8000000000042L,
            unchecked((long)0xfff8000000000024UL),
        ];
        var value = new SpotLocation();
        var first = new Uri("pages/1.fpage", UriKind.Relative);
        var second = new Uri("https://example.invalid/pages/2.fpage", UriKind.Absolute);

        value.PageUri = first;
        Require(ReferenceEquals(value.PageUri, first), "PageUri must preserve the original URI reference.");
        value.PageUri = second;
        Require(ReferenceEquals(value.PageUri, second), "PageUri must remain freely replaceable.");
        value.PageUri = null!;
        Require(value.PageUri is null, "PageUri must accept null without validation.");

        for (var index = 0; index < patterns.Length; index++)
        {
            var xBits = patterns[index];
            var yBits = patterns[patterns.Length - index - 1];
            value.StartX = BitConverter.Int64BitsToDouble(xBits);
            value.StartY = BitConverter.Int64BitsToDouble(yBits);
            EqualBits(xBits, value.StartX, "StartX must preserve every IEEE 754 bit pattern.");
            EqualBits(yBits, value.StartY, "StartY must preserve every IEEE 754 bit pattern.");
        }
    }

    /// <summary>Separate and derived instances retain independent mutable storage.</summary>
    [Test]
    public void InstancesAndDerivedStorageRemainIndependent()
    {
        const double FirstX = 12.5;
        const double FirstY = -7.25;
        const double SecondX = -0.125;
        const double SecondY = 1024.5;
        var firstUri = new Uri("first", UriKind.Relative);
        var secondUri = new Uri("second", UriKind.Relative);
        SpotLocation first = new DerivedSpotLocation
        {
            PageUri = firstUri,
            StartX = FirstX,
            StartY = FirstY,
        };
        var second = new SpotLocation
        {
            PageUri = secondUri,
            StartX = SecondX,
            StartY = SecondY,
        };

        Require(first.GetType() == typeof(DerivedSpotLocation), "The public unsealed class must remain derivable.");
        Require(ReferenceEquals(first.PageUri, firstUri), "A derived instance must retain its URI in canonical base storage.");
        EqualBits(BitConverter.DoubleToInt64Bits(FirstX), first.StartX, "A derived instance must retain its X bits in canonical base storage.");
        EqualBits(BitConverter.DoubleToInt64Bits(FirstY), first.StartY, "A derived instance must retain its Y bits in canonical base storage.");
        Require(ReferenceEquals(second.PageUri, secondUri), "A separate instance must retain its own URI.");
        EqualBits(BitConverter.DoubleToInt64Bits(SecondX), second.StartX, "A separate instance must retain its own X bits.");
        EqualBits(BitConverter.DoubleToInt64Bits(SecondY), second.StartY, "A separate instance must retain its own Y bits.");
    }

    /// <summary>The class exposes exactly the pinned public contract and source-backed private storage.</summary>
    [Test]
    public void MatchesDeclaredRuntimeShape()
    {
        var type = typeof(SpotLocation);
        const TypeAttributes CanonicalTypeAttributes = TypeAttributes.Public | TypeAttributes.BeforeFieldInit;
        const BindingFlags DeclaredPublic = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
        const BindingFlags DeclaredPrivate = BindingFlags.DeclaredOnly | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        Require(type.Assembly.GetName().Name == "ReachFramework", "Physical ownership must be ReachFramework.");
        Require(type.FullName == "System.Windows.Xps.Packaging.SpotLocation", "The owner-qualified type name must match WPF.");
        Require(type.Attributes == CanonicalTypeAttributes && type.BaseType == typeof(object), "Type flags and base type must match WPF.");
        Require(!type.IsSealed && !type.IsAbstract && !type.IsGenericType, "The canonical class is public, concrete, unsealed and non-generic.");
        Require(type.GetInterfaces().Length == 0 && type.GetCustomAttributesData().Count == 0, "The class declares no interfaces or emitted attributes.");

        var constructors = type.GetConstructors(DeclaredPublic);
        Require(constructors.Length == 1, "Exactly one public constructor is required.");
        const MethodAttributes ConstructorAttributes =
            MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName;
        Require(constructors[0].Attributes == ConstructorAttributes && constructors[0].GetParameters().Length == 0, "The parameterless constructor flags must match WPF.");
        Require(constructors[0].GetCustomAttributesData().Count == 0, "The constructor declares no emitted attributes.");

        VerifyProperty(type, nameof(SpotLocation.PageUri), typeof(Uri), referenceType: true);
        VerifyProperty(type, nameof(SpotLocation.StartX), typeof(double), referenceType: false);
        VerifyProperty(type, nameof(SpotLocation.StartY), typeof(double), referenceType: false);
        Require(type.GetProperties(DeclaredPublic).Length == 3, "Only the three canonical properties may be public.");
        Require(type.GetMethods(DeclaredPublic).Length == 6, "Only the three getter/setter pairs may be declared public methods.");
        Require(type.GetFields(DeclaredPublic).Length == 0 && type.GetEvents(DeclaredPublic).Length == 0, "No public fields or events may be introduced.");

        VerifyPrivateField(type, "_pageUri", typeof(Uri));
        VerifyPrivateField(type, "_startX", typeof(double));
        VerifyPrivateField(type, "_startY", typeof(double));
        Require(type.GetFields(DeclaredPrivate).Length == 3, "Only the three canonical private fields may be declared.");
    }

    /// <summary>Checks a canonical read/write property and both accessors.</summary>
    private static void VerifyProperty(Type type, string name, Type propertyType, bool referenceType)
    {
        const BindingFlags DeclaredPublic = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
        const MethodAttributes AccessorAttributes = MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName;
        var property = type.GetProperty(name, DeclaredPublic)!;
        Require(property.PropertyType == propertyType && property.Attributes == PropertyAttributes.None, "Property type and flags must match WPF.");
        Require(property.GetIndexParameters().Length == 0 && property.GetMethod is not null && property.SetMethod is not null, "Each property must have public getter and setter accessors.");
        Require(property.GetCustomAttributesData().Count == 0, "Canonical properties declare no emitted attributes.");

        var getter = property.GetMethod!;
        Require(getter.Attributes == AccessorAttributes && getter.GetParameters().Length == 0, "Getter flags and arity must match WPF.");
        Require(getter.ReturnType == propertyType && getter.GetCustomAttributesData().Count == 0 && getter.ReturnParameter.GetCustomAttributesData().Count == 0, "Getter type and attributes must match WPF.");
        Require(!getter.IsDefined(typeof(CompilerGeneratedAttribute)), "Explicit getters must not acquire CompilerGeneratedAttribute.");

        var setter = property.SetMethod!;
        var parameter = setter.GetParameters().Single();
        Require(setter.Attributes == AccessorAttributes && setter.ReturnType == typeof(void), "Setter flags and return type must match WPF.");
        Require(parameter.Name == "value" && parameter.ParameterType == propertyType && parameter.Attributes == ParameterAttributes.None, "Setter parameter metadata must match WPF.");
        Require(setter.GetCustomAttributesData().Count == 0 && parameter.GetCustomAttributesData().Count == 0, "Setter and parameter attributes must remain empty.");
        Require(!setter.IsDefined(typeof(CompilerGeneratedAttribute)), "Explicit setters must not acquire CompilerGeneratedAttribute.");

        if (referenceType)
        {
            var nullability = new NullabilityInfoContext().Create(property);
            Require(nullability.ReadState == NullabilityState.Unknown && nullability.WriteState == NullabilityState.Unknown, "PageUri nullability must remain oblivious.");
        }
    }

    /// <summary>Checks one source-backed private mutable field.</summary>
    private static void VerifyPrivateField(Type type, string name, Type fieldType)
    {
        const BindingFlags DeclaredPrivate = BindingFlags.DeclaredOnly | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        var field = type.GetField(name, DeclaredPrivate)!;
        Require(field.FieldType == fieldType && field.Attributes == FieldAttributes.Private, "Private field type and mutable flags must match source.");
        Require(field.GetCustomAttributesData().Count == 0, "Private fields declare no emitted attributes.");
    }

    /// <summary>Requires an exact floating-point bit pattern.</summary>
    private static void EqualBits(long expectedBits, double actual, string message) =>
        Require(BitConverter.DoubleToInt64Bits(actual) == expectedBits, message);

    /// <summary>Throws when a contract assertion fails.</summary>
    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class DerivedSpotLocation : SpotLocation
    {
    }
}
