// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Component/PresentationContext.cs.
namespace MS.Internal.Annotations.Component;

/// <summary>The host that a component is embedded in: it changes the z-order of a component, adds and removes components, and gives access to the host.</summary>
internal interface IPresentationContext
{
    /// <summary>Gets the element of the panel that the component is in, which gives its measurements and clip.</summary>
    UIElement Host { get; }

    /// <summary>Gets the context that encloses this one, or null when there is none.</summary>
    IPresentationContext? EnclosingContext { get; }

    /// <summary>Adds a component to the host, for components that need additional components.</summary>
    /// <param name="component">The component.</param>
    void AddToHost(IAnnotationComponent component);

    /// <summary>Removes a component from the host.</summary>
    /// <param name="component">The component.</param>
    /// <param name="reorder">True to recalculate the z-order of the others.</param>
    void RemoveFromHost(IAnnotationComponent component, bool reorder);

    /// <summary>Invalidates the transform of a component, which is called when the component changed what the transform depends on.</summary>
    /// <param name="component">The component.</param>
    void InvalidateTransform(IAnnotationComponent component);

    /// <summary>Makes a component the top one of its z-level.</summary>
    /// <param name="component">The component.</param>
    void BringToFront(IAnnotationComponent component);

    /// <summary>Makes a component the bottom one of its z-level.</summary>
    /// <param name="component">The component.</param>
    void SendToBack(IAnnotationComponent component);
}
