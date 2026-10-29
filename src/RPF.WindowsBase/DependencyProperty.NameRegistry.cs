// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace System.Windows;

/// <summary>Provides exact owner-name registration and lazy inherited name lookup.</summary>
public sealed partial class DependencyProperty
{
    /// <summary>Retains identities registered explicitly for each exact owner and ordinal name.</summary>
    private static readonly Dictionary<(Type OwnerType, string Name), DependencyProperty> PropertiesByName = [];

    /// <summary>Initializes and searches each requested owner before proceeding to its base type.</summary>
    /// <param name="name">The exact, case-sensitive property name.</param>
    /// <param name="ownerType">The first owner type to initialize and search.</param>
    /// <returns>The first registered identity, or null when no owner registers the name.</returns>
    internal static DependencyProperty? FromName(string name, Type ownerType)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(ownerType);
        for (var type = ownerType; type is not null; type = type.BaseType)
        {
            RuntimeHelpers.RunClassConstructor(type.TypeHandle);
            lock (RegistrationGate)
            {
                if (PropertiesByName.TryGetValue((type, name), out var property))
                {
                    return property;
                }
            }
        }

        return null;
    }

    /// <summary>Checks exact registered ownership, including AddOwner, without class initialization or metadata callbacks.</summary>
    /// <param name="ownerType">The actual already constructed owner type.</param>
    /// <returns>Whether this identity is registered on the owner or one of its bases.</returns>
    internal bool IsRegisteredOwner(Type ownerType)
    {
        lock (RegistrationGate)
        {
            for (var type = ownerType; type is not null; type = type.BaseType)
            {
                if (PropertiesByName.TryGetValue((type, Name), out var property) && ReferenceEquals(property, this))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Rejects duplicate registrations before executing metadata callbacks.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="ownerType">The exact registering owner.</param>
    private static void CheckNameAvailable(string name, Type ownerType)
    {
        lock (RegistrationGate)
        {
            if (PropertiesByName.ContainsKey((ownerType, name)))
            {
                throw new ArgumentException($"'{name}' property was already registered by '{ownerType.Name}'.");
            }
        }
    }
}
