// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;

namespace RPF;

/// <summary>Provides the Native AOT registration of an enum with a typed table of its values.</summary>
/// <typeparam name="TEnum">The exact enum.</typeparam>
/// <remarks>
/// This is an RPF addition. <see cref="RuntimeTypeRegistration{T}"/> preserves the public methods of its type argument, and for an
/// enum those include <c>Enum.GetValues(Type)</c>, which a Native AOT publish reports as <c>IL3050</c>. An enum needs none of them: its
/// converter is the framework's <see cref="System.ComponentModel.EnumConverter"/>, which TypeDescriptor supplies for an unregistered
/// enum, and it has no <c>Parse</c> methods. This registration keeps what the enum does need, its public fields and properties for
/// property lookup, and records a typed table of the values that DataGrid columns use, so that no registration reads the values
/// through <c>Enum.GetValues(Type)</c>.
/// </remarks>
public static class RuntimeEnumRegistration<
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields
        | DynamicallyAccessedMemberTypes.PublicProperties)] TEnum>
    where TEnum : struct, Enum
{
    /// <summary>Registers the enum for conversion, property lookup and DataGrid columns.</summary>
    /// <param name="createValues">Creates the values of the enum in the order of <c>Enum.GetValues</c>; it runs when a lookup needs the values, not at registration.</param>
    public static void Register(Func<TEnum[]> createValues)
    {
        ArgumentNullException.ThrowIfNull(createValues);
        ReflectionTypeInputRegistry.Register(typeof(TEnum));
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(TEnum));
        RuntimeTypeRegistry.RegisterEnumType(typeof(TEnum), createValues);
    }

    /// <summary>Registers the enum and reads its values with <c>Enum.GetValues&lt;TEnum&gt;()</c> when a lookup needs them.</summary>
    public static void Register() => Register(static () => Enum.GetValues<TEnum>());
}
