// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Registers enum values used by auto-generated DataGrid columns.</summary>
/// <remarks>When dynamic code is unavailable or RPF.DataGridEnumDynamicCodeFallbackEnabled is false, register each exact enum type before generating its column.</remarks>
public static class DataGridEnumValuesRegistry
{
    /// <summary>Retains typed factories without independently rooting collectible enum types.</summary>
    private static readonly ConditionalWeakTable<Type, Factory> Factories = new();

    /// <summary>Gets whether column generation permits dynamic enum array construction when available.</summary>
    [FeatureSwitchDefinition("RPF.DataGridEnumDynamicCodeFallbackEnabled")]
    public static bool DynamicCodeFallbackEnabled =>
        !AppContext.TryGetSwitch("RPF.DataGridEnumDynamicCodeFallbackEnabled", out var enabled) || enabled;

    /// <summary>Registers an exact enum type for auto-generated columns.</summary>
    /// <param name="type">The exact enum type.</param>
    /// <param name="create">The strongly typed values factory.</param>
    internal static void Register(Type type, Func<Array> create) => _ = Factories.TryAdd(type, new(create));

    /// <summary>Creates a fresh enum array, preserving the default runtime result.</summary>
    /// <param name="type">The exact enum type.</param>
    /// <returns>The values in runtime enum order.</returns>
    internal static Array GetValues(Type type)
    {
        if (RuntimeFeature.IsDynamicCodeSupported && DynamicCodeFallbackEnabled)
        {
            return Enum.GetValues(type);
        }

        return Factories.TryGetValue(type, out var factory)
            ? factory.Create()
            : throw new InvalidOperationException($"Type '{type}' needs RPF.DataGridEnumValuesRegistration<TEnum>.Register() before registered-only DataGrid enum column generation.");
    }

    /// <summary>Creates values for a registered enum.</summary>
    /// <param name="create">The typed factory.</param>
    private sealed class Factory(Func<Array> create)
    {
        /// <summary>Creates an independent array.</summary>
        /// <returns>The enum values.</returns>
        internal Array Create() => create();
    }
}
