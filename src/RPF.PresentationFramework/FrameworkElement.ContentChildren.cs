// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Publishes inherited context to visuals logically owned by document content.</summary>
public partial class FrameworkElement
{
    /// <summary>Refreshes one inherited identity from the actual framework content parent.</summary>
    /// <param name="property">The inherited identity.</param>
    internal void RefreshInheritedContentProperty(DependencyProperty property) => RefreshInheritedProperty(property);

    /// <summary>Refreshes inherited values and resources after an enclosing inline changes context.</summary>
    internal void RefreshContentParentContext() => RefreshContextInheritance();
}
