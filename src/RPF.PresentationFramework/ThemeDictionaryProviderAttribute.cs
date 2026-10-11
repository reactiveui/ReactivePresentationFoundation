// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>
/// Names the type whose static constructor registers the theme and generic dictionaries an assembly holds. WPF loads these dictionaries
/// from BAML resources of the assembly; RPF builds them in code, and <see cref="SystemResources"/> runs the static constructor when it
/// loads the assembly by name.
/// </summary>
/// <param name="providerType">The provider, whose static constructor calls <see cref="SystemResources.RegisterThemeDictionary"/>.</param>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
internal sealed class ThemeDictionaryProviderAttribute(
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] Type providerType) : Attribute
{
    /// <summary>Gets the provider type.</summary>
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)]
    internal Type ProviderType { get; } = providerType;
}
