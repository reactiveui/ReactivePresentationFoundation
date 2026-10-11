// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Selects a style for a data item and its generated container.</summary>
public class StyleSelector
{
    /// <summary>Selects a style for the supplied data item.</summary>
    /// <param name="item">The data represented by the container.</param>
    /// <param name="container">The generated presentation container.</param>
    /// <returns>The selected style, or null for the default presentation.</returns>
    public virtual Style SelectStyle(object item, DependencyObject container) => null;
}
