// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Component/HighlightComponent.cs.
using System.Xml;
using MS.Internal.Annotations.Component;

namespace MS.Internal.Annotations;

/// <summary>The annotation type and the resource names that highlight annotations use, as the highlight component of WPF defines them.</summary>
internal static class AnnotationTypes
{
    /// <summary>The name of the cargo resource that holds the colours of a highlight.</summary>
    internal const string HighlightResourceName = HighlightComponent.HighlightResourceName;

    /// <summary>The name of the element of the cargo that holds the colours.</summary>
    internal const string ColorsContentName = HighlightComponent.ColorsContentName;

    /// <summary>The name of the attribute that holds the colour of a highlight.</summary>
    internal const string BackgroundAttributeName = HighlightComponent.BackgroundAttributeName;

    /// <summary>The name of the attribute that holds the colour of a highlight that has focus.</summary>
    internal const string ActiveBackgroundAttributeName = HighlightComponent.ActiveBackgroundAttributeName;

    /// <summary>Gets the type of the annotations that highlight text.</summary>
    internal static XmlQualifiedName HighlightTypeName => HighlightComponent.TypeName;
}
