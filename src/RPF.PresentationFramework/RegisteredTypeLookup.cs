// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace RPF;

/// <summary>Finds a type by its full name in an assembly, through the registered names when reflection discovery is off.</summary>
internal static class RegisteredTypeLookup
{
    /// <summary>Finds a type by its full CLR name in an exact assembly.</summary>
    /// <param name="assembly">The defining assembly.</param>
    /// <param name="fullName">The case-sensitive full CLR name.</param>
    /// <returns>The type, or null when the assembly has no such type, or the type was not registered while reflection discovery is off.</returns>
    internal static Type? Find(Assembly assembly, string fullName) => RuntimeTypeRegistry.ReflectionFallbackEnabled
        ? FindWithReflection(assembly, fullName)
        : FindRegistered(assembly, fullName);

    /// <summary>Finds a type that was registered with <see cref="RuntimeTypeRegistry.RegisterTypeName(Type)"/>.</summary>
    /// <param name="assembly">The defining assembly.</param>
    /// <param name="fullName">The case-sensitive full CLR name.</param>
    /// <returns>The registered type, or null.</returns>
    private static Type? FindRegistered(Assembly assembly, string fullName) =>
        RuntimeTypeRegistry.TryGetRegisteredType(assembly, fullName, out var type) ? type : null;

    /// <summary>Finds a type in an untrimmed assembly.</summary>
    /// <param name="assembly">The defining assembly.</param>
    /// <param name="fullName">The case-sensitive full CLR name.</param>
    /// <returns>The type, or null.</returns>
    [RequiresUnreferencedCode("Unregistered type names require preserved runtime metadata.")]
    private static Type? FindWithReflection(Assembly assembly, string fullName) => assembly.GetType(fullName, false);
}
