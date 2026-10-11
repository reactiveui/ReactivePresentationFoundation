// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides utilities for getting or setting a nonvisual content element's parent.</summary>
public static class ContentOperations
{
    /// <summary>Gets the parent associated with the specified content element.</summary>
    /// <param name="reference">The content element whose parent is requested.</param>
    /// <returns>The associated parent, or null when the element has no parent.</returns>
#nullable disable annotations
    public static DependencyObject GetParent(ContentElement reference)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(reference);
        return reference.ContentParent!;
    }

    /// <summary>Sets the parent associated with the specified content element.</summary>
    /// <param name="reference">The content element to reparent.</param>
    /// <param name="parent">The new parent, or null to remove the association.</param>
#nullable disable annotations
    public static void SetParent(ContentElement reference, DependencyObject parent)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(reference);
        reference.ContentParent = parent;
    }
}
