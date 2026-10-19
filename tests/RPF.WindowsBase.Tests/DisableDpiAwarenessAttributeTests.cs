// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media;

[assembly: DisableDpiAwareness]

namespace RPF.WindowsBase.Tests;

/// <summary>Verifies the canonical assembly marker contract and its reflection behavior.</summary>
public sealed class DisableDpiAwarenessAttributeTests
{
    /// <summary>Direct construction creates independent stateless marker instances.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ConstructorCreatesStatelessMarkerInstances()
    {
        var first = new DisableDpiAwarenessAttribute();
        var second = new DisableDpiAwarenessAttribute();

        Require(!ReferenceEquals(first, second), "Each construction must return a distinct marker instance.");
        Require(first.GetType() == typeof(DisableDpiAwarenessAttribute), "Construction must return the canonical marker type.");
        return Task.CompletedTask;
    }

    /// <summary>An actual assembly declaration is discoverable as exactly one marker.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task AssemblyReflectionDiscoversSingleMarker()
    {
        var declarations = typeof(DisableDpiAwarenessAttributeTests).Assembly
            .GetCustomAttributes(typeof(DisableDpiAwarenessAttribute), inherit: false);

        Require(declarations.Length == 1, "The test assembly must expose one marker declaration.");
        Require(declarations[0].GetType() == typeof(DisableDpiAwarenessAttribute), "Reflection must materialize the canonical marker type.");
        return Task.CompletedTask;
    }

    /// <summary>The complete declared public metadata matches the WPF 10.0.13 contract.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task PublicMetadataMatchesCanonicalContract()
    {
        var type = typeof(DisableDpiAwarenessAttribute);
        const BindingFlags DeclaredMembers = BindingFlags.DeclaredOnly |
            BindingFlags.Instance |
            BindingFlags.Static |
            BindingFlags.Public |
            BindingFlags.NonPublic;

        Require(type.Assembly.GetName().Name == "WindowsBase", "The physical owner must be WindowsBase.");
        Require(type.FullName == "System.Windows.Media.DisableDpiAwarenessAttribute", "The canonical type name must match.");
        Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit), "The type flags must match.");
        Require(type.BaseType == typeof(Attribute) && type.GetInterfaces().Length == 0, "The hierarchy must match.");
        Require(type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Length == 0, "The marker must declare no nested types.");

        var attributes = type.GetCustomAttributesData();
        Require(attributes.Count == 1 && attributes[0].AttributeType == typeof(AttributeUsageAttribute), "Only AttributeUsage metadata may be declared.");
        var usage = type.GetCustomAttribute<AttributeUsageAttribute>(inherit: false)!;
        Require(usage.ValidOn == AttributeTargets.Assembly, "The marker may target assemblies only.");
        Require(!usage.AllowMultiple && usage.Inherited, "The marker must be single-use with the canonical inherited default.");

        var constructors = type.GetConstructors(DeclaredMembers);
        Require(constructors.Length == 1, "The marker must declare exactly one constructor.");
        var constructor = constructors[0];
        Require(
            constructor.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName),
            "The constructor flags must match.");
        Require(constructor.GetMethodImplementationFlags() == MethodImplAttributes.IL, "The constructor implementation flag must match.");
        Require(constructor.CallingConvention == (CallingConventions.Standard | CallingConventions.HasThis), "The constructor calling convention must include the canonical standard instance flags.");
        Require(constructor.GetParameters().Length == 0 && constructor.GetCustomAttributesData().Count == 0, "The constructor must be parameterless and unadorned.");

        Require(type.GetMethods(DeclaredMembers).Length == 0, "The marker must declare no methods.");
        Require(type.GetFields(DeclaredMembers).Length == 0, "The marker must declare no fields.");
        Require(type.GetProperties(DeclaredMembers).Length == 0, "The marker must declare no properties.");
        Require(type.GetEvents(DeclaredMembers).Length == 0, "The marker must declare no events.");
        return Task.CompletedTask;
    }

    /// <summary>Asserts a contract invariant.</summary>
    /// <param name="condition">Whether the invariant holds.</param>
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
