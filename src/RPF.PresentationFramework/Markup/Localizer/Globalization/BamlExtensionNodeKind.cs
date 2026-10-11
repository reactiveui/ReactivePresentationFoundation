// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/XamlNodes.cs.
namespace MS.Internal.Globalization;

/// <summary>The kinds of node that the compilation of a markup extension produces, which is the subset of XAML nodes that WPF's BAML writer accepts for an extension.</summary>
internal enum BamlExtensionNodeKind
{
    /// <summary>The start of a complex property that holds the extension.</summary>
    PropertyStart,

    /// <summary>The end of a complex property that holds the extension.</summary>
    PropertyEnd,

    /// <summary>The start of the element of the extension.</summary>
    ElementStart,

    /// <summary>The end of the element of the extension.</summary>
    ElementEnd,

    /// <summary>The start of the constructor arguments of the extension.</summary>
    ConstructorStart,

    /// <summary>The end of the constructor arguments of the extension.</summary>
    ConstructorEnd,

    /// <summary>A constructor argument that is text.</summary>
    Text,

    /// <summary>A property of the extension, whose value is text.</summary>
    Property,

    /// <summary>A property whose value is a static resource, a dynamic resource, a static member or a template binding.</summary>
    PropertyWithExtension,

    /// <summary>A property whose value is a type.</summary>
    PropertyWithType,

    /// <summary>The element of an extension whose type could not be resolved, which WPF's BAML writer cannot write.</summary>
    Unknown,
}
