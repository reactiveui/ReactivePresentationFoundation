// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Component/IHighlightRange.cs.
using System.Windows.Annotations;

namespace MS.Internal.Annotations.Component;

/// <summary>A range of text that an annotation component highlights in the highlight layer of the text container.</summary>
internal interface IHighlightRange
{
    /// <summary>Gets the colour of the highlight.</summary>
    Color Background { get; }

    /// <summary>Gets the colour of the highlight while it is active.</summary>
    Color SelectedBackground { get; }

    /// <summary>Gets the text that is highlighted.</summary>
    TextAnchor Range { get; }

    /// <summary>Gets the priority of the highlight: where highlights overlap, the one with the highest priority is drawn.</summary>
    int Priority { get; }

    /// <summary>Gets a value indicating whether only the content of tables, figures and floaters is highlighted.</summary>
    bool HighlightContent { get; }
}
