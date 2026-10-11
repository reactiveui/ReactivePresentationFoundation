// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media.Imaging;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the complete passive bitmap metadata blob contract.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "SST1442", Justification = "The selected runtime shape is asserted as one cohesive contract.")]
public sealed class BitmapMetadataBlobTests
{
    /// <summary>Checks fresh cloning, input aliasing, returned-clone isolation, and empty arrays.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicGetterClonesCurrentStoredArray()
    {
        const byte MutatedInputByte = 19;
        const byte MutatedReturnedByte = 41;
        const byte OriginalReturnedByte = 3;
        byte[] input = [1, 2, 3];
        var value = new BitmapMetadataBlob(input);
        var first = value.GetBlobValue();
        var second = value.GetBlobValue();

        await Assert.That(first).IsNotSameReferenceAs(input);
        await Assert.That(second).IsNotSameReferenceAs(input);
        await Assert.That(second).IsNotSameReferenceAs(first);
        await Assert.That(first.SequenceEqual(input)).IsTrue();
        await Assert.That(second.SequenceEqual(input)).IsTrue();

        input[1] = MutatedInputByte;
        var afterInputMutation = value.GetBlobValue();
        await Assert.That(afterInputMutation[1]).IsEqualTo(MutatedInputByte);

        afterInputMutation[2] = MutatedReturnedByte;
        var afterReturnedMutation = value.GetBlobValue();
        await Assert.That(afterReturnedMutation[2]).IsEqualTo(OriginalReturnedByte);

        var empty = new BitmapMetadataBlob([]);
        var emptyFirst = empty.GetBlobValue();
        var emptySecond = empty.GetBlobValue();
        await Assert.That(emptyFirst.Length).IsEqualTo(0);
        await Assert.That(emptySecond.Length).IsEqualTo(0);
        await Assert.That(emptySecond).IsNotSameReferenceAs(emptyFirst);
    }

    /// <summary>Checks canonical null acceptance and deferred public getter failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullIsStoredAndPublicGetterThrows()
    {
        var value = new BitmapMetadataBlob(null!);

        await Assert.That(value).IsNotNull();
        await Assert.That(() => value.GetBlobValue()).Throws<NullReferenceException>();
    }

    /// <summary>Checks the trusted internal getter returns the exact stored identity, including null.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InternalGetterReturnsStoredIdentity()
    {
        const BindingFlags DeclaredInstance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        const byte MutatedStoredByte = 29;
        var method = typeof(BitmapMetadataBlob).GetMethod("InternalGetBlobValue", DeclaredInstance)!;
        byte[] input = [7, 8];
        var value = new BitmapMetadataBlob(input);

        var stored = (byte[])method.Invoke(value, null)!;
        await Assert.That(stored).IsSameReferenceAs(input);
        stored[0] = MutatedStoredByte;
        await Assert.That(value.GetBlobValue()[0]).IsEqualTo(MutatedStoredByte);

        var nullValue = new BitmapMetadataBlob(null!);
        await Assert.That(method.Invoke(nullValue, null)).IsNull();
    }

    /// <summary>Checks the exact public and runtime-private selected metadata shape.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1523", Justification = "One reflection test covers the complete selected-type metadata contract.")]
    public async Task MatchesPinnedRuntimeMetadataShape()
    {
        const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        const TypeAttributes ExpectedTypeAttributes = TypeAttributes.Public | TypeAttributes.BeforeFieldInit;
        const MethodAttributes ConstructorAttributes = MethodAttributes.Public | MethodAttributes.HideBySig |
            MethodAttributes.SpecialName | MethodAttributes.RTSpecialName;
        const MethodAttributes PublicMethodAttributes = MethodAttributes.Public | MethodAttributes.HideBySig;
        const MethodAttributes InternalMethodAttributes = MethodAttributes.Assembly | MethodAttributes.HideBySig;
        const int ExpectedDeclaredMethodCount = 2;
        var type = typeof(BitmapMetadataBlob);

        await Assert.That(type.Assembly.GetName().Name).IsEqualTo("PresentationCore");
        await Assert.That(type.FullName).IsEqualTo("System.Windows.Media.Imaging.BitmapMetadataBlob");
        await Assert.That(type.Attributes).IsEqualTo(ExpectedTypeAttributes);
        await Assert.That(type.BaseType).IsEqualTo(typeof(object));
        await Assert.That(type.IsAbstract).IsFalse();
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.IsGenericType).IsFalse();
        await Assert.That(type.GetInterfaces().Length).IsEqualTo(0);
        await Assert.That(type.GetProperties(Declared).Length).IsEqualTo(0);
        await Assert.That(type.GetEvents(Declared).Length).IsEqualTo(0);
        await Assert.That(type.GetNestedTypes(Declared).Length).IsEqualTo(0);
        await Assert.That(type.GetCustomAttributesData().Count).IsEqualTo(0);

        var constructors = type.GetConstructors(Declared);
        await Assert.That(constructors.Length).IsEqualTo(1);
        var constructor = constructors[0];
        await Assert.That(constructor.Attributes).IsEqualTo(ConstructorAttributes);
        await Assert.That(constructor.GetMethodImplementationFlags()).IsEqualTo(MethodImplAttributes.IL);
        await Assert.That(constructor.GetCustomAttributesData().Count).IsEqualTo(0);
        var parameters = constructor.GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(1);
        var parameter = parameters[0];
        await Assert.That(parameter.Name).IsEqualTo("blob");
        await Assert.That(parameter.ParameterType).IsEqualTo(typeof(byte[]));
        await Assert.That(parameter.Attributes).IsEqualTo(ParameterAttributes.None);
        await Assert.That(parameter.HasDefaultValue).IsFalse();
        await Assert.That(parameter.GetCustomAttributesData().Count).IsEqualTo(0);
        var parameterNullability = new NullabilityInfoContext().Create(parameter);
        await Assert.That(parameterNullability.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(parameterNullability.ElementType!.ReadState).IsEqualTo(NullabilityState.NotNull);

        var methods = type.GetMethods(Declared);
        await Assert.That(methods.Length).IsEqualTo(ExpectedDeclaredMethodCount);
        var publicGetter = type.GetMethod(nameof(BitmapMetadataBlob.GetBlobValue), Declared)!;
        var internalGetter = type.GetMethod("InternalGetBlobValue", Declared)!;
        await VerifyMethod(publicGetter, PublicMethodAttributes);
        await VerifyMethod(internalGetter, InternalMethodAttributes);

        var fields = type.GetFields(Declared);
        await Assert.That(fields.Length).IsEqualTo(1);
        var field = fields[0];
        await Assert.That(field.Name).IsEqualTo("_blob");
        await Assert.That(field.FieldType).IsEqualTo(typeof(byte[]));
        await Assert.That(field.Attributes).IsEqualTo(FieldAttributes.Private);
        await Assert.That(field.IsInitOnly).IsFalse();
        await Assert.That(field.GetCustomAttributesData().Count).IsEqualTo(0);
        var fieldNullability = new NullabilityInfoContext().Create(field);
        await Assert.That(fieldNullability.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(fieldNullability.ElementType!.ReadState).IsEqualTo(NullabilityState.NotNull);
    }

    /// <summary>Checks one getter-shaped method.</summary>
    /// <param name="method">The reflected method.</param>
    /// <param name="attributes">The exact expected method flags.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyMethod(MethodInfo method, MethodAttributes attributes)
    {
        await Assert.That(method.Attributes).IsEqualTo(attributes);
        await Assert.That(method.GetMethodImplementationFlags()).IsEqualTo(MethodImplAttributes.IL);
        await Assert.That(method.ReturnType).IsEqualTo(typeof(byte[]));
        await Assert.That(method.GetParameters().Length).IsEqualTo(0);
        await Assert.That(method.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(method.ReturnParameter.GetCustomAttributesData().Count).IsEqualTo(0);
        var nullability = new NullabilityInfoContext().Create(method.ReturnParameter);
        await Assert.That(nullability.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.ElementType!.ReadState).IsEqualTo(NullabilityState.NotNull);
    }
}
