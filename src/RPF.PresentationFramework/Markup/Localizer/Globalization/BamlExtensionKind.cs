// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/XamlNodes.cs.
namespace MS.Internal.Globalization;

/// <summary>The markup extensions that are written as a record of their own when their argument is a single value.</summary>
internal enum BamlExtensionKind
{
    /// <summary>Not one of the optimized extensions.</summary>
    None,

    /// <summary>The type extension.</summary>
    Type,

    /// <summary>The static extension.</summary>
    Static,

    /// <summary>The static resource extension.</summary>
    StaticResource,

    /// <summary>The dynamic resource extension.</summary>
    DynamicResource,

    /// <summary>The template binding extension.</summary>
    TemplateBinding,
}
