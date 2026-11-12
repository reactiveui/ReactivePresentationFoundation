// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon content presenter.</summary>
public class RibbonContentPresenter : ContentPresenter
{
    /// <summary>Identifies the control size definition dependency property.</summary>
    public static readonly DependencyProperty ControlSizeDefinitionProperty =
        DependencyProperty.Register(nameof(ControlSizeDefinition), typeof(RibbonControlSizeDefinition), typeof(RibbonContentPresenter));

    /// <summary>Identifies the is in control group dependency property.</summary>
    public static readonly DependencyProperty IsInControlGroupProperty;

    /// <summary>Identifies the is in quick access tool bar dependency property.</summary>
    public static readonly DependencyProperty IsInQuickAccessToolBarProperty;

    /// <summary>Stores the key that writes the is in control group dependency property.</summary>
    private static readonly DependencyPropertyKey IsInControlGroupPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsInControlGroup), typeof(bool), typeof(RibbonContentPresenter), new(default(bool)));

    /// <summary>Stores the key that writes the is in quick access tool bar dependency property.</summary>
    private static readonly DependencyPropertyKey IsInQuickAccessToolBarPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsInQuickAccessToolBar), typeof(bool), typeof(RibbonContentPresenter), new(default(bool)));

    /// <summary>Initializes static members of the <see cref="RibbonContentPresenter"/> class.</summary>
    static RibbonContentPresenter()
    {
        IsInControlGroupProperty = IsInControlGroupPropertyKey.DependencyProperty;
        IsInQuickAccessToolBarProperty = IsInQuickAccessToolBarPropertyKey.DependencyProperty;
    }

    /// <summary>Gets or sets the control size definition.</summary>
    public RibbonControlSizeDefinition ControlSizeDefinition
    {
        get => (RibbonControlSizeDefinition)GetValue(ControlSizeDefinitionProperty);
        set => SetValue(ControlSizeDefinitionProperty, value);
    }

    /// <summary>Gets a value indicating whether is in control group applies.</summary>
    public bool IsInControlGroup
    {
        get => (bool)GetValue(IsInControlGroupProperty);
    }

    /// <summary>Gets a value indicating whether is in quick access tool bar applies.</summary>
    public bool IsInQuickAccessToolBar
    {
        get => (bool)GetValue(IsInQuickAccessToolBarProperty);
    }
}
