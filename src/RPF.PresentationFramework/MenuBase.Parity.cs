// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

using System.Windows.Input;

namespace System.Windows.Controls.Primitives;

/// <summary>Container template selection and mouse hooks of <see cref="MenuBase"/>.</summary>
public abstract partial class MenuBase
{
    /// <summary>Identifies the property that selects container templates by item.</summary>
    public static readonly DependencyProperty ItemContainerTemplateSelectorProperty = DependencyProperty.Register(
        nameof(ItemContainerTemplateSelector),
        typeof(ItemContainerTemplateSelector),
        typeof(MenuBase),
        new FrameworkPropertyMetadata(new DefaultItemContainerTemplateSelector()));

    /// <summary>Identifies the property that enables container templates for items.</summary>
    public static readonly DependencyProperty UsesItemContainerTemplateProperty = DependencyProperty.Register(
        nameof(UsesItemContainerTemplate),
        typeof(bool),
        typeof(MenuBase),
        new FrameworkPropertyMetadata(false));

    /// <summary>Gets or sets the selector that chooses container templates.</summary>
    public ItemContainerTemplateSelector ItemContainerTemplateSelector
    {
        get => (ItemContainerTemplateSelector)GetValue(ItemContainerTemplateSelectorProperty);
        set => SetValue(ItemContainerTemplateSelectorProperty, value);
    }

    /// <summary>Gets or sets whether container templates are used for items.</summary>
    public bool UsesItemContainerTemplate
    {
        get => (bool)GetValue(UsesItemContainerTemplateProperty);
        set => SetValue(UsesItemContainerTemplateProperty, value);
    }

    /// <summary>Handles a mouse button press that reaches the menu.</summary>
    /// <param name="e">The mouse button event data.</param>
    protected virtual void HandleMouseButton(MouseButtonEventArgs e) => ArgumentNullException.ThrowIfNull(e);
}
