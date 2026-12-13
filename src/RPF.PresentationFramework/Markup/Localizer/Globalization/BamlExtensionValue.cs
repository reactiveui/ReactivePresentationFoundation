// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/XamlNodes.cs.
namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>The value of a property whose value is an optimized extension: a text, a type, or a member of a type.</summary>
/// <param name="Kind">What the value is.</param>
/// <param name="Text">The value, when it is text.</param>
/// <param name="AssemblyName">The full name of the assembly of the type or the owner that the value names.</param>
/// <param name="TypeFullName">The full name of the type or the owner that the value names.</param>
/// <param name="MemberName">The name of the member that the value names.</param>
/// <param name="SystemResourceId">The negative identifier of a system resource, when the value is one.</param>
internal readonly record struct BamlExtensionValue(
    BamlExtensionValueKind Kind,
    string Text,
    string AssemblyName,
    string TypeFullName,
    string MemberName,
    short SystemResourceId = 0)
{
    /// <summary>Creates a value that is text, which is a resource key or the name of a property.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The value.</returns>
    internal static BamlExtensionValue FromText(string text) => new(BamlExtensionValueKind.Text, text, null, null, null);

    /// <summary>Creates a value that is a type.</summary>
    /// <param name="assemblyName">The full name of the assembly of the type.</param>
    /// <param name="typeFullName">The full name of the type.</param>
    /// <returns>The value.</returns>
    internal static BamlExtensionValue FromType(string assemblyName, string typeFullName) => new(BamlExtensionValueKind.Type, null, assemblyName, typeFullName, null);

    /// <summary>Creates a value that is a static member or a dependency property.</summary>
    /// <param name="assemblyName">The full name of the assembly of the owner.</param>
    /// <param name="typeFullName">The full name of the owner.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value.</returns>
    internal static BamlExtensionValue FromMember(string assemblyName, string typeFullName, string memberName) =>
        new(BamlExtensionValueKind.Member, null, assemblyName, typeFullName, memberName);

    /// <summary>Creates a value that is a system resource key or the value of one.</summary>
    /// <param name="systemResourceId">The negative identifier that BAML stores for it.</param>
    /// <returns>The value.</returns>
    internal static BamlExtensionValue FromSystemResource(short systemResourceId) =>
        new(BamlExtensionValueKind.SystemResource, null, null, null, null, systemResourceId);
}

#nullable restore annotations
