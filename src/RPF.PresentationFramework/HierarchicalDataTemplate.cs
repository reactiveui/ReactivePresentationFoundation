// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Data;

namespace System.Windows;

#nullable disable annotations

/// <summary>Describes how a data item and its child items are shown in a hierarchical control.</summary>
public class HierarchicalDataTemplate : DataTemplate
{
    /// <summary>Initializes a new instance of the <see cref="HierarchicalDataTemplate"/> class.</summary>
    public HierarchicalDataTemplate()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="HierarchicalDataTemplate"/> class for a data type.</summary>
    /// <param name="dataType">The data type that the template applies to.</param>
    public HierarchicalDataTemplate(object dataType)
        : base(dataType)
    {
    }

    /// <summary>Gets or sets the number of containers in each alternation group.</summary>
    public int AlternationCount { get; set; }

    /// <summary>Gets or sets the binding group of the item containers.</summary>
    public BindingGroup ItemBindingGroup { get; set; }

    /// <summary>Gets or sets the style applied to the item containers.</summary>
    public Style ItemContainerStyle { get; set; }

    /// <summary>Gets or sets the selector that chooses the style of each item container.</summary>
    public StyleSelector ItemContainerStyleSelector { get; set; }

    /// <summary>Gets or sets the binding that supplies the child items.</summary>
    public BindingBase ItemsSource { get; set; }

    /// <summary>Gets or sets the format string applied to each child item.</summary>
    public string ItemStringFormat { get; set; }

    /// <summary>Gets or sets the template that shows each child item.</summary>
    public DataTemplate ItemTemplate { get; set; }

    /// <summary>Gets or sets the selector that chooses the template of each child item.</summary>
    public DataTemplateSelector ItemTemplateSelector { get; set; }
}

#nullable restore annotations
