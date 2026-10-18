// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Xps.Serialization;

namespace ReachXpsResourceStreamParityV3757;

/// <summary>Tests the portable managed behavior and metadata of <see cref="XpsResourceStream"/>.</summary>
public sealed class Contracts
{
    /// <summary>The first byte in the retained test payload.</summary>
    private const byte FirstPayloadByte = 1;

    /// <summary>The second byte in the retained test payload.</summary>
    private const byte SecondPayloadByte = 2;

    /// <summary>The third byte in the retained test payload.</summary>
    private const byte ThirdPayloadByte = 3;

    /// <summary>The fourth byte in the retained test payload.</summary>
    private const byte FourthPayloadByte = 4;

    /// <summary>The byte appended after the carrier releases its reference.</summary>
    private const byte AppendedPayloadByte = 5;

    /// <summary>Construction retains both supplied references without validation or copying.</summary>
    [Test]
    public void ConstructorPreservesReferences()
    {
        using var stream = new MemoryStream([FirstPayloadByte, SecondPayloadByte, ThirdPayloadByte, FourthPayloadByte]);
        var uri = new Uri("resources/image.bin", UriKind.Relative);
        var resource = new XpsResourceStream(stream, uri);

        Require(ReferenceEquals(resource.Stream, stream), "The stream reference must be retained unchanged.");
        Require(ReferenceEquals(resource.Uri, uri), "The URI reference must be retained unchanged.");

        var empty = new XpsResourceStream(null!, null!);
        Require(empty.Stream is null && empty.Uri is null, "The constructor must accept null references without validation.");
    }

    /// <summary>Initialize clears both references, is repeatable, and neither disposes nor mutates the supplied stream.</summary>
    [Test]
    public void InitializeOnlyClearsStoredReferences()
    {
        using var stream = new MemoryStream();
        stream.Write([FirstPayloadByte, SecondPayloadByte, ThirdPayloadByte, FourthPayloadByte]);
        var originalPosition = stream.Position;
        var originalLength = stream.Length;
        var resource = new XpsResourceStream(stream, new Uri("/resource", UriKind.Relative));

        resource.Initialize();
        Require(resource.Stream is null && resource.Uri is null, "Initialize must clear both stored references.");
        Require(stream.CanWrite && stream.Position == originalPosition && stream.Length == originalLength, "Initialize must not dispose or mutate the stream.");
        stream.WriteByte(AppendedPayloadByte);
        Require(stream.Length == originalLength + 1, "The detached stream must remain usable.");

        resource.Initialize();
        Require(resource.Stream is null && resource.Uri is null, "Repeated Initialize calls must remain harmless.");
    }

    /// <summary>The class exposes exactly the pinned public contract and source-backed storage shape.</summary>
    [Test]
    public void MetadataMatchesReferenceRuntimeAndSource()
    {
        var type = typeof(XpsResourceStream);
        const TypeAttributes CanonicalTypeAttributes = TypeAttributes.Public | TypeAttributes.BeforeFieldInit;
        Require(type.Assembly.GetName().Name == "ReachFramework", "Physical ownership must be ReachFramework.");
        Require(type.FullName == "System.Windows.Xps.Serialization.XpsResourceStream", "The owner-qualified name must match.");
        Require(type.Attributes == CanonicalTypeAttributes && type.BaseType == typeof(object), "Type flags and base type must match.");
        Require(!type.IsSealed && !type.IsAbstract && !type.IsGenericType, "The canonical class is concrete, unsealed and non-generic.");
        Require(type.GetInterfaces().Length == 0 && type.GetCustomAttributesData().Count == 0, "The class has no interfaces or custom attributes.");

        const BindingFlags DeclaredPublic = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
        var constructors = type.GetConstructors(DeclaredPublic);
        Require(constructors.Length == 1, "Exactly one public constructor is required.");
        var constructor = constructors[0];
        const MethodAttributes ConstructorAttributes =
            MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName;
        Require(constructor.Attributes == ConstructorAttributes, "Constructor flags must match WPF.");
        Require(constructor.GetCustomAttributesData().Count == 0, "The constructor has no custom attributes.");
        VerifyParameters(constructor, [typeof(Stream), typeof(Uri)], ["stream", "uri"]);

        VerifyProperty(type, nameof(XpsResourceStream.Stream), typeof(Stream));
        VerifyProperty(type, nameof(XpsResourceStream.Uri), typeof(Uri));

        var initialize = type.GetMethod(nameof(XpsResourceStream.Initialize), DeclaredPublic)!;
        Require(initialize.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig), "Initialize flags must match WPF.");
        Require(initialize.ReturnType == typeof(void) && initialize.GetParameters().Length == 0, "Initialize must be parameterless and return void.");
        Require(
            initialize.GetCustomAttributesData().Count == 0 && initialize.ReturnParameter.GetCustomAttributesData().Count == 0,
            "Initialize and its return have no custom attributes.");

        Require(type.GetProperties(DeclaredPublic).Length == 2, "Only Stream and Uri may be public properties.");
        Require(type.GetMethods(DeclaredPublic).Length == 3, "Only both getters and Initialize may be declared public methods.");
        Require(type.GetFields(DeclaredPublic).Length == 0 && type.GetEvents(DeclaredPublic).Length == 0, "No public fields or events may be introduced.");

        VerifyPrivateField(type, "_stream", typeof(Stream));
        VerifyPrivateField(type, "_uri", typeof(Uri));
        const BindingFlags DeclaredPrivate = BindingFlags.DeclaredOnly | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        Require(type.GetFields(DeclaredPrivate).Length == 2, "Only the two canonical private fields may be declared.");
    }

    /// <summary>Checks one canonical property and getter.</summary>
    /// <param name="type">The declaring type.</param>
    /// <param name="name">The property name.</param>
    /// <param name="propertyType">The property type.</param>
    private static void VerifyProperty(Type type, string name, Type propertyType)
    {
        const BindingFlags DeclaredPublic = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
        var property = type.GetProperty(name, DeclaredPublic)!;
        Require(property.PropertyType == propertyType && property.Attributes == PropertyAttributes.None, "Property type and flags must match.");
        Require(property.GetMethod is not null && property.SetMethod is null, "Properties must expose only a public getter.");
        var getter = property.GetMethod!;
        const MethodAttributes GetterAttributes = MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName;
        Require(getter.Attributes == GetterAttributes && getter.GetParameters().Length == 0, "Getter flags and arity must match.");
        Require(
            property.GetCustomAttributesData().Count == 0 && getter.GetCustomAttributesData().Count == 0 &&
            getter.ReturnParameter.GetCustomAttributesData().Count == 0,
            "Properties, getters and returns have no custom attributes.");
        Require(new NullabilityInfoContext().Create(property).ReadState == NullabilityState.Unknown, "Property nullability must remain oblivious.");
    }

    /// <summary>Checks constructor parameter types, names, flags and nullability.</summary>
    /// <param name="method">The constructor to inspect.</param>
    /// <param name="types">The expected parameter types.</param>
    /// <param name="names">The expected parameter names.</param>
    private static void VerifyParameters(MethodBase method, Type[] types, string[] names)
    {
        var parameters = method.GetParameters();
        Require(parameters.Length == types.Length && parameters.Length == names.Length, "Constructor arity must match.");
        var nullability = new NullabilityInfoContext();
        for (var index = 0; index < parameters.Length; index++)
        {
            Require(parameters[index].ParameterType == types[index] && parameters[index].Name == names[index], "Parameter type and name must match.");
            Require(parameters[index].Attributes == ParameterAttributes.None, "Parameter flags must remain empty.");
            Require(parameters[index].GetCustomAttributesData().Count == 0, "Parameters have no custom attributes.");
            Require(nullability.Create(parameters[index]).ReadState == NullabilityState.Unknown, "Parameter nullability must remain oblivious.");
        }
    }

    /// <summary>Checks one source-backed private mutable field.</summary>
    /// <param name="type">The declaring type.</param>
    /// <param name="name">The canonical field name.</param>
    /// <param name="fieldType">The canonical field type.</param>
    private static void VerifyPrivateField(Type type, string name, Type fieldType)
    {
        const BindingFlags DeclaredPrivate = BindingFlags.DeclaredOnly | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        var field = type.GetField(name, DeclaredPrivate)!;
        Require(field.FieldType == fieldType && field.Attributes == FieldAttributes.Private, "Private field type and mutable flags must match source.");
        Require(field.GetCustomAttributesData().Count == 0, "Private fields have no emitted custom attributes.");
    }

    /// <summary>Throws when a contract assertion fails.</summary>
    /// <param name="condition">Whether the assertion passed.</param>
    /// <param name="message">The failure description.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }
}
