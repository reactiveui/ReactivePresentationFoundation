// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the canonical serializer extension surface independently of its implementation.</summary>
public sealed partial class ValueSerializerFoundationTests
{
    /// <summary>The canonical public virtual slot count.</summary>
    private const int SerializerVirtualSlotCount = 5;

    /// <summary>The canonical protected error helper count.</summary>
    private const int SerializerErrorHelperCount = 2;

    /// <summary>The canonical static discovery overload count.</summary>
    private const int SerializerDiscoveryOverloadCount = 4;

    /// <summary>The abstract base exposes concrete overridable behavior and protected construction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SerializerShapeRetainsCanonicalExtensionMembers()
    {
        var type = typeof(ValueSerializer);
        await AssertSerializerConstruction(type);
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var virtualCount = 0;
        var helperCount = 0;
        foreach (var method in methods)
        {
            await Assert.That(!method.IsAbstract).IsTrue();
            if (method.IsPublic)
            {
                virtualCount++;
                await Assert.That(method.IsVirtual && !method.IsFinal && method.GetBaseDefinition() == method).IsTrue();
            }
            else
            {
                helperCount++;
                await Assert.That(method.IsFamily && !method.IsVirtual && method.ReturnType == typeof(Exception)).IsTrue();
            }
        }

        await Assert.That(virtualCount).IsEqualTo(SerializerVirtualSlotCount);
        await Assert.That(helperCount).IsEqualTo(SerializerErrorHelperCount);
        await Assert.That(type.IsDefined(typeof(SuppressMessageAttribute), inherit: false)).IsFalse();
    }

    /// <summary>Discovery overloads retain their identity and oblivious WPF reference contracts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SerializerDiscoveryRetainsCanonicalMetadata()
    {
        var type = typeof(ValueSerializer);
        var assembly = type.Assembly.GetName();
        await Assert.That(type.FullName).IsEqualTo("System.Windows.Markup.ValueSerializer");
        await Assert.That(assembly.Name).IsEqualTo("System.Xaml");
        await Assert.That(assembly.Version).IsEqualTo(new(10, 0, 0, 0));
        await Assert.That(Convert.ToHexString(assembly.GetPublicKeyToken() ?? [])).IsEqualTo("B77A5C561934E089");
        var discovery = type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
        await Assert.That(discovery.Length).IsEqualTo(SerializerDiscoveryOverloadCount);
        foreach (var signature in GetSerializerDiscoverySignatures())
        {
            var method = type.GetMethod(nameof(ValueSerializer.GetSerializerFor), signature);
            await Assert.That(method is { IsPublic: true, IsStatic: true } && method.ReturnType == type).IsTrue();
        }

        var nullability = new NullabilityInfoContext();
        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            if (!method.ReturnType.IsValueType)
            {
                await Assert.That(nullability.Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
            }

            foreach (var parameter in method.GetParameters())
            {
                await Assert.That(nullability.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
            }
        }
    }

    /// <summary>Checks the abstract base and its protected parameterless constructor.</summary>
    /// <param name="type">The compatibility serializer type.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertSerializerConstruction(Type type)
    {
        await Assert.That(type.IsPublic && type.IsAbstract && !type.IsSealed && type.BaseType == typeof(object)).IsTrue();
        var constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        await Assert.That(constructors.Length == 1 && constructors[0].IsFamily && constructors[0].GetParameters().Length == 0).IsTrue();
    }

    /// <summary>Lists the WPF type and property discovery overloads.</summary>
    /// <returns>The required parameter signatures.</returns>
    private static Type[][] GetSerializerDiscoverySignatures() =>
    [
        [typeof(Type)],
        [typeof(Type), typeof(IValueSerializerContext)],
        [typeof(PropertyDescriptor)],
        [typeof(PropertyDescriptor), typeof(IValueSerializerContext)],
    ];
}
