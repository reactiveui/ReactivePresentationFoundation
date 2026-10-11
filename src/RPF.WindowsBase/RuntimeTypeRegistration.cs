// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;

namespace RPF;

/// <summary>Provides a strongly typed Native AOT registration for an application's conversion type.</summary>
/// <typeparam name="T">The exact closed source or destination type, including its TypeConverter attributes.</typeparam>
public static class RuntimeTypeRegistration<
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicFields
        | DynamicallyAccessedMemberTypes.Interfaces | DynamicallyAccessedMemberTypes.PublicProperties
        | DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicEvents)] T>
{
    /// <summary>Preserves TypeDescriptor conversion and public Parse methods for the specified type.</summary>
    public static void RegisterConverter()
    {
        ReflectionTypeInputRegistry.Register(typeof(T));
        System.Xaml.XamlRegisteredConverter.RegisterFrameworkConverter<T>();
        RuntimeTypeRegistry.RegisterParsingType(typeof(T), static provider => provider.RegisterType<T>());
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(T));
        RuntimeTypeRegistry.RegisterPublicMethodLookup(typeof(T));
    }
}
