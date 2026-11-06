// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Exposes the fallback setting for opt-in Native AOT XAML array creation.</summary>
/// <remarks>When RPF.XamlArrayDynamicCodeFallbackEnabled is false, applications must register each exact element type
/// with <see cref="XamlArrayRegistration{T}.Register"/> before ArrayExtension creates an array.</remarks>
public static class XamlArrayRegistry
{
    /// <summary>Retains factories without preventing collectible element types from unloading.</summary>
    private static readonly ConditionalWeakTable<Type, ArrayFactory> Factories = new();

    /// <summary>Gets whether ArrayExtension may use the runtime's dynamic array creation path.</summary>
    [FeatureSwitchDefinition("RPF.XamlArrayDynamicCodeFallbackEnabled")]
    public static bool DynamicCodeFallbackEnabled =>
        !AppContext.TryGetSwitch("RPF.XamlArrayDynamicCodeFallbackEnabled", out var enabled) || enabled;

    /// <summary>Registers a factory for a particular array element type.</summary>
    /// <param name="type">The exact element type.</param>
    /// <param name="create">The typed allocation delegate.</param>
    internal static void Register(Type type, Func<int, Array> create) => _ = Factories.TryAdd(type, new(create));

    /// <summary>Creates an array of a registered type and copies the current items into it.</summary>
    /// <param name="type">The exact registered element type.</param>
    /// <param name="items">The ArrayExtension item list.</param>
    /// <returns>A fresh typed array.</returns>
    internal static Array Create(Type type, ArrayList items)
    {
        if (!Factories.TryGetValue(type, out var factory))
        {
            throw new InvalidOperationException($"Type '{type}' needs RPF.XamlArrayRegistration<T>.Register() before registered-only XAML array creation.");
        }

        var result = factory.Create(items.Count);
        items.CopyTo(result);
        return result;
    }

    /// <summary>Stores the typed array allocation delegate.</summary>
    /// <param name="create">The allocation delegate.</param>
    private sealed class ArrayFactory(Func<int, Array> create)
    {
        /// <summary>Allocates a typed array of the requested length.</summary>
        /// <param name="length">The array length.</param>
        /// <returns>The new typed array.</returns>
        internal Array Create(int length) => create(length);
    }
}
