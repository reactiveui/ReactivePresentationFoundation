// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlTreeNode.cs.
namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>Implemented by the nodes of the BAML tree that take part in the inheritance of localizability from their ancestors.</summary>
internal interface ILocalizabilityInheritable
{
    /// <summary>Gets the ancestor node to inherit localizability from.</summary>
    ILocalizabilityInheritable LocalizabilityAncestor { get; }

    /// <summary>Gets or sets the localizability that the node passes on to its descendants.</summary>
    LocalizabilityAttribute InheritableAttribute { get; set; }

    /// <summary>Gets or sets a value indicating whether the node is ignored for localization.</summary>
    bool IsIgnored { get; set; }
}

#nullable restore annotations
