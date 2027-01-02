// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using RPF;

namespace RPF.DescriptorSpecialMethodAot.Tests;

/// <summary>Checks registered provider projections and method metadata.</summary>
public sealed class SpecialMethodTests
{
    /// <summary>Provider projection is resolved each time and retains public and nonpublic methods.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredProjectionRetainsMethodsAsync()
    {
        await Assert.That(RuntimeTypeRegistry.Fixture).IsTrue();
        RuntimeTypeRegistry.RegisterSpecialMethodInput(typeof(Input));
        RuntimeTypeRegistry.RegisterSpecialMethodInput(typeof(Input));
        RuntimeTypeRegistry.RegisterSpecialMethodLookup(typeof(FirstProjection));
        RuntimeTypeRegistry.RegisterSpecialMethodLookup(typeof(SecondProjection));
        TypeDescriptor.RegisterType<Input>();
        var provider = new ProjectionProvider();
        TypeDescriptor.AddProvider(provider, typeof(Input));
        try
        {
            var projected = RuntimeTypeRegistry.GetSpecialMethodReflectionType(typeof(Input));
            await Assert.That(projected).IsEqualTo(typeof(FirstProjection));
            var publicMethod = projected!.GetMethod("ShouldSerializeValue", BindingFlags.Public | BindingFlags.Instance);
            var privateMethod = projected.GetMethod("ResetValue", BindingFlags.NonPublic | BindingFlags.Instance);
            await Assert.That(publicMethod).IsNotNull();
            await Assert.That(privateMethod).IsNotNull();
            await Assert.That((bool)publicMethod!.Invoke(new FirstProjection(), null)!).IsTrue();
            await Assert.That((string)privateMethod!.Invoke(new FirstProjection(), null)!).IsEqualTo("private");

            provider.UseSecondProjection = true;
            projected = RuntimeTypeRegistry.GetSpecialMethodReflectionType(typeof(Input));
            await Assert.That(projected).IsEqualTo(typeof(SecondProjection));
            var secondMethod = projected!.GetMethod("ShouldSerializeValue", BindingFlags.Public | BindingFlags.Instance);
            await Assert.That((bool)secondMethod!.Invoke(new SecondProjection(), null)!).IsFalse();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(Input));
        }
    }

    /// <summary>Both registration stages and null argument validation are enforced.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingRegistrationsFailAsync()
    {
        await Assert.That(static () => RuntimeTypeRegistry.RegisterSpecialMethodInput(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => RuntimeTypeRegistry.RegisterSpecialMethodLookup(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => RuntimeTypeRegistry.RegisterNoSpecialMethods(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => RuntimeTypeRegistry.GetSpecialMethodReflectionType(typeof(UnregisteredInput)))
            .Throws<RuntimeTypeRegistrationException>();
        RuntimeTypeRegistry.RegisterSpecialMethodInput(typeof(UnregisteredProjection));
        await Assert.That(static () => RuntimeTypeRegistry.GetSpecialMethodReflectionType(typeof(UnregisteredProjection)))
            .Throws<RuntimeTypeRegistrationException>();
        RuntimeTypeRegistry.RegisterNoSpecialMethods(typeof(UnregisteredProjection));
        await Assert.That(RuntimeTypeRegistry.GetSpecialMethodReflectionType(typeof(UnregisteredProjection))).IsNull();
        RuntimeTypeRegistry.RegisterSpecialMethodLookup(typeof(UnregisteredProjection));
        await Assert.That(RuntimeTypeRegistry.GetSpecialMethodReflectionType(typeof(UnregisteredProjection))).IsEqualTo(typeof(UnregisteredProjection));
    }

    /// <summary>Input type for the provider.</summary>
    public sealed class Input
    {
        /// <summary>Gets or sets a fixture value.</summary>
        public int Value { get; set; }
    }

    /// <summary>A registered provider projection.</summary>
    public sealed class FirstProjection
    {
        /// <summary>Gets the projection value.</summary>
        public bool Value { get; } = true;

        /// <summary>Gets the reset result.</summary>
        public string Name { get; } = "private";

        /// <summary>Returns the serialization decision.</summary>
        /// <returns>True.</returns>
        public bool ShouldSerializeValue() => Value;

        /// <summary>Returns the reset marker.</summary>
        /// <returns>The marker.</returns>
        internal string ResetValue() => Name;
    }

    /// <summary>The provider's later projection.</summary>
    public sealed class SecondProjection
    {
        /// <summary>Gets the projection value.</summary>
        public bool Value { get; }

        /// <summary>Returns the serialization decision.</summary>
        /// <returns>False.</returns>
        public bool ShouldSerializeValue() => Value;
    }

    /// <summary>Input omitted from registration.</summary>
    public sealed class UnregisteredInput
    {
        /// <summary>Gets or sets a fixture value.</summary>
        public int Value { get; set; }
    }

    /// <summary>Input registered without its reflection type.</summary>
    public sealed class UnregisteredProjection
    {
        /// <summary>Gets or sets a fixture value.</summary>
        public int Value { get; set; }
    }

    /// <summary>Changes the reflection type returned for the input.</summary>
    private sealed class ProjectionProvider : TypeDescriptionProvider
    {
        /// <summary>Gets or sets whether the later projection is active.</summary>
        internal bool UseSecondProjection { get; set; }

        [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)]
        public override Type GetReflectionType(
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)] Type objectType,
            object? instance) =>
            UseSecondProjection ? typeof(SecondProjection) : typeof(FirstProjection);
    }
}
