// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Xaml;

namespace RPF;

/// <summary>Registers converter discovery for a value serializer's exact value type.</summary>
/// <typeparam name="T">The type whose converter may be requested.</typeparam>
public static class XamlValueSerializerRegistration<
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicFields |
        DynamicallyAccessedMemberTypes.Interfaces | DynamicallyAccessedMemberTypes.PublicProperties |
        DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicEvents)] T>
{
    /// <summary>Registers the current provider and retains the callback for later provider changes.</summary>
    public static void RegisterConverter() => XamlRegisteredConverter.RegisterConverter<T>();
}
