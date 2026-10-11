// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ItemsControl.cs.
namespace System.Windows.Controls;

/// <summary>Tells where an element lies in relation to the visible part of a viewport along an axis.</summary>
internal enum ElementViewportPosition
{
    /// <summary>The element is not in the viewport, or has no position.</summary>
    None,

    /// <summary>The element is before the viewport.</summary>
    BeforeViewport,

    /// <summary>The element is partly in the viewport.</summary>
    PartiallyInViewport,

    /// <summary>The element is completely in the viewport.</summary>
    CompletelyInViewport,

    /// <summary>The element is after the viewport.</summary>
    AfterViewport,
}
