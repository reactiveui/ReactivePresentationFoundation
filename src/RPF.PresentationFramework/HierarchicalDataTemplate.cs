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
    public int AlternationCount
    {
        get => field;
        set
        {
            CheckSealed();
            field = value;
            IsAlternationCountSet = true;
        }
    }

    /// <summary>Gets or sets the binding group of the item containers.</summary>
    public BindingGroup ItemBindingGroup
    {
        get => field;
        set
        {
            CheckSealed();
            field = value;
            IsItemBindingGroupSet = true;
        }
    }

    /// <summary>Gets or sets the style applied to the item containers.</summary>
    public Style ItemContainerStyle
    {
        get => field;
        set
        {
            CheckSealed();
            field = value;
            IsItemContainerStyleSet = true;
        }
    }

    /// <summary>Gets or sets the selector that chooses the style of each item container.</summary>
    public StyleSelector ItemContainerStyleSelector
    {
        get => field;
        set
        {
            CheckSealed();
            field = value;
            IsItemContainerStyleSelectorSet = true;
        }
    }

    /// <summary>Gets or sets the binding that supplies the child items.</summary>
    public BindingBase ItemsSource
    {
        get => field;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets the format string applied to each child item.</summary>
    public string ItemStringFormat
    {
        get => field;
        set
        {
            CheckSealed();
            field = value;
            IsItemStringFormatSet = true;
        }
    }

    /// <summary>Gets or sets the template that shows each child item.</summary>
    public DataTemplate ItemTemplate
    {
        get => field;
        set
        {
            CheckSealed();
            field = value;
            IsItemTemplateSet = true;
        }
    }

    /// <summary>Gets or sets the selector that chooses the template of each child item.</summary>
    public DataTemplateSelector ItemTemplateSelector
    {
        get => field;
        set
        {
            CheckSealed();
            field = value;
            IsItemTemplateSelectorSet = true;
        }
    }

    /// <summary>Gets whether the alternation count was assigned.</summary>
    internal bool IsAlternationCountSet { get; private set; }

    /// <summary>Gets whether the item binding group was assigned.</summary>
    internal bool IsItemBindingGroupSet { get; private set; }

    /// <summary>Gets whether the item container style was assigned.</summary>
    internal bool IsItemContainerStyleSet { get; private set; }

    /// <summary>Gets whether the item container style selector was assigned.</summary>
    internal bool IsItemContainerStyleSelectorSet { get; private set; }

    /// <summary>Gets whether the item string format was assigned.</summary>
    internal bool IsItemStringFormatSet { get; private set; }

    /// <summary>Gets whether the item template was assigned.</summary>
    internal bool IsItemTemplateSet { get; private set; }

    /// <summary>Gets whether the item template selector was assigned.</summary>
    internal bool IsItemTemplateSelectorSet { get; private set; }
}

#nullable restore annotations
