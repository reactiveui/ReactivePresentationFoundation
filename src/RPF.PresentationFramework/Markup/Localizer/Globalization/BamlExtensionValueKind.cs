// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/XamlNodes.cs.
namespace MS.Internal.Globalization;

/// <summary>The kinds of value that an optimized extension record holds.</summary>
internal enum BamlExtensionValueKind
{
    /// <summary>The value is text, which is a resource key or the name of a property.</summary>
    Text,

    /// <summary>The value is a type.</summary>
    Type,

    /// <summary>The value is a static member or a dependency property.</summary>
    Member,

    /// <summary>The value is a system resource key or the value of one, which is stored as its negative identifier and not as an attribute.</summary>
    SystemResource,
}
