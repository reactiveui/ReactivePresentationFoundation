// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Selects a data template for an item and its presentation container.</summary>
public class DataTemplateSelector
{
    /// <summary>Selects a template for the specified item.</summary>
    /// <param name="item">The data to present.</param>
    /// <param name="container">The presentation container.</param>
    /// <returns>The selected template, or null to use default presentation.</returns>
    public virtual DataTemplate SelectTemplate(object item, DependencyObject container) => null;
}
