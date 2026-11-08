// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Retains provider-input metadata independently of the converter registry's initialization.</summary>
internal static class ReflectionTypeInputRegistry
{
    /// <summary>Retains exact input identities without preventing unloading.</summary>
    private static readonly ConditionalWeakTable<Type, Input> Inputs = new();

    /// <summary>Registers an input before provider callbacks can reenter lookup.</summary>
    /// <param name="type">The exact provider input.</param>
    internal static void Register(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = Inputs.TryAdd(type, new(type));
    }

    /// <summary>Retrieves the input with its preserved metadata.</summary>
    /// <param name="type">The exact provider input.</param>
    /// <returns>The registered type.</returns>
    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)]
    internal static Type Get(Type type) => Inputs.TryGetValue(type, out var input)
        ? input.Type
        : throw new RuntimeTypeRegistrationException($"Type '{type}' needs RPF.RuntimeTypeRegistry.RegisterReflectionTypeInput(type) before registered reflection-type lookup.");

    /// <summary>Stores the preservation contract for an exact provider input.</summary>
    /// <param name="type">The preserved input.</param>
    private sealed class Input(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)] Type type)
    {
        /// <summary>Gets the preserved input.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)]
        internal Type Type { get; } = type;
    }
}
