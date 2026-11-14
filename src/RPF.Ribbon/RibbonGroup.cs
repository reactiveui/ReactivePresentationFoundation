// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;
using System.Windows.Media;
using System.Windows.Threading;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon group.</summary>
[SuppressMessage("Design", "SST2305", Justification = "WPF declares these collection properties with public setters.")]
[SuppressMessage("Design", "SST2318", Justification = "Each method raises the routed event carried by its own event data.")]
public class RibbonGroup : HeaderedItemsControl
{
    /// <summary>Identifies the can add to quick access tool bar directly dependency property.</summary>
    public static readonly DependencyProperty CanAddToQuickAccessToolBarDirectlyProperty =
        DependencyProperty.Register(nameof(CanAddToQuickAccessToolBarDirectly), typeof(bool), typeof(RibbonGroup));

    /// <summary>Identifies the group size definitions dependency property.</summary>
    public static readonly DependencyProperty GroupSizeDefinitionsProperty =
        DependencyProperty.Register(nameof(GroupSizeDefinitions), typeof(RibbonGroupSizeDefinitionBaseCollection), typeof(RibbonGroup));

    /// <summary>Identifies the is collapsed dependency property.</summary>
    public static readonly DependencyProperty IsCollapsedProperty;

    /// <summary>Identifies the is drop down open dependency property.</summary>
    public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(nameof(IsDropDownOpen), typeof(bool), typeof(RibbonGroup));

    /// <summary>Identifies the is in quick access tool bar dependency property.</summary>
    public static readonly DependencyProperty IsInQuickAccessToolBarProperty;

    /// <summary>Identifies the key tip dependency property.</summary>
    public static readonly DependencyProperty KeyTipProperty = DependencyProperty.Register(nameof(KeyTip), typeof(string), typeof(RibbonGroup));

    /// <summary>Identifies the large image source dependency property.</summary>
    public static readonly DependencyProperty LargeImageSourceProperty = DependencyProperty.Register(nameof(LargeImageSource), typeof(ImageSource), typeof(RibbonGroup));

    /// <summary>Identifies the mouse over background dependency property.</summary>
    public static readonly DependencyProperty MouseOverBackgroundProperty = DependencyProperty.Register(nameof(MouseOverBackground), typeof(Brush), typeof(RibbonGroup));

    /// <summary>Identifies the mouse over border brush dependency property.</summary>
    public static readonly DependencyProperty MouseOverBorderBrushProperty = DependencyProperty.Register(nameof(MouseOverBorderBrush), typeof(Brush), typeof(RibbonGroup));

    /// <summary>Identifies the quick access tool bar id dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarIdProperty = DependencyProperty.Register(nameof(QuickAccessToolBarId), typeof(object), typeof(RibbonGroup));

    /// <summary>Identifies the ribbon dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty;

    /// <summary>Identifies the small image source dependency property.</summary>
    public static readonly DependencyProperty SmallImageSourceProperty = DependencyProperty.Register(nameof(SmallImageSource), typeof(ImageSource), typeof(RibbonGroup));

    /// <summary>Identifies the tool tip description dependency property.</summary>
    public static readonly DependencyProperty ToolTipDescriptionProperty = DependencyProperty.Register(nameof(ToolTipDescription), typeof(string), typeof(RibbonGroup));

    /// <summary>Identifies the tool tip footer description dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterDescriptionProperty = DependencyProperty.Register(nameof(ToolTipFooterDescription), typeof(string), typeof(RibbonGroup));

    /// <summary>Identifies the tool tip footer image source dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterImageSourceProperty =
        DependencyProperty.Register(nameof(ToolTipFooterImageSource), typeof(ImageSource), typeof(RibbonGroup));

    /// <summary>Identifies the tool tip footer title dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterTitleProperty = DependencyProperty.Register(nameof(ToolTipFooterTitle), typeof(string), typeof(RibbonGroup));

    /// <summary>Identifies the tool tip image source dependency property.</summary>
    public static readonly DependencyProperty ToolTipImageSourceProperty = DependencyProperty.Register(nameof(ToolTipImageSource), typeof(ImageSource), typeof(RibbonGroup));

    /// <summary>Identifies the tool tip title dependency property.</summary>
    public static readonly DependencyProperty ToolTipTitleProperty = DependencyProperty.Register(nameof(ToolTipTitle), typeof(string), typeof(RibbonGroup));

    /// <summary>The name of the template part that presents the items.</summary>
    private const string ItemsPresenterTemplatePartName = "ItemsPresenter";

    /// <summary>Stores the key that writes the is collapsed dependency property.</summary>
    private static readonly DependencyPropertyKey IsCollapsedPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsCollapsed), typeof(bool), typeof(RibbonGroup), new(default(bool)));

    /// <summary>Stores the key that writes the is in quick access tool bar dependency property.</summary>
    private static readonly DependencyPropertyKey IsInQuickAccessToolBarPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsInQuickAccessToolBar), typeof(bool), typeof(RibbonGroup), new(default(bool)));

    /// <summary>Stores the key that writes the ribbon dependency property.</summary>
    private static readonly DependencyPropertyKey RibbonPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(Ribbon), typeof(Ribbon), typeof(RibbonGroup), new(default(Ribbon)));

    /// <summary>Stores whether the sizes of the group are waiting to be computed again.</summary>
    private bool _isGroupSizeUpdatePending;

    /// <summary>Initializes static members of the <see cref="RibbonGroup"/> class.</summary>
    static RibbonGroup()
    {
        IsCollapsedProperty = IsCollapsedPropertyKey.DependencyProperty;
        IsInQuickAccessToolBarProperty = IsInQuickAccessToolBarPropertyKey.DependencyProperty;
        RibbonProperty = RibbonPropertyKey.DependencyProperty;
    }

    /// <summary>Gets or sets a value indicating whether can add to quick access tool bar directly applies.</summary>
    public bool CanAddToQuickAccessToolBarDirectly
    {
        get => (bool)GetValue(CanAddToQuickAccessToolBarDirectlyProperty);
        set => SetValue(CanAddToQuickAccessToolBarDirectlyProperty, value);
    }

    /// <summary>Gets or sets the group size definitions.</summary>
    public RibbonGroupSizeDefinitionBaseCollection GroupSizeDefinitions
    {
        get => (RibbonGroupSizeDefinitionBaseCollection)GetValue(GroupSizeDefinitionsProperty);
        set => SetValue(GroupSizeDefinitionsProperty, value);
    }

    /// <summary>Gets a value indicating whether is collapsed applies.</summary>
    public bool IsCollapsed
    {
        get => (bool)GetValue(IsCollapsedProperty);
    }

    /// <summary>Gets or sets a value indicating whether is drop down open applies.</summary>
    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>Gets a value indicating whether is in quick access tool bar applies.</summary>
    public bool IsInQuickAccessToolBar
    {
        get => (bool)GetValue(IsInQuickAccessToolBarProperty);
    }

    /// <summary>Gets or sets the key tip.</summary>
    public string KeyTip
    {
        get => (string)GetValue(KeyTipProperty);
        set => SetValue(KeyTipProperty, value);
    }

    /// <summary>Gets or sets the large image source.</summary>
    public ImageSource LargeImageSource
    {
        get => (ImageSource)GetValue(LargeImageSourceProperty);
        set => SetValue(LargeImageSourceProperty, value);
    }

    /// <summary>Gets or sets the mouse over background.</summary>
    public Brush MouseOverBackground
    {
        get => (Brush)GetValue(MouseOverBackgroundProperty);
        set => SetValue(MouseOverBackgroundProperty, value);
    }

    /// <summary>Gets or sets the mouse over border brush.</summary>
    public Brush MouseOverBorderBrush
    {
        get => (Brush)GetValue(MouseOverBorderBrushProperty);
        set => SetValue(MouseOverBorderBrushProperty, value);
    }

    /// <summary>Gets or sets the quick access tool bar id.</summary>
    public object QuickAccessToolBarId
    {
        get => GetValue(QuickAccessToolBarIdProperty);
        set => SetValue(QuickAccessToolBarIdProperty, value);
    }

    /// <summary>Gets the ribbon.</summary>
    public Ribbon Ribbon
    {
        get => (Ribbon)GetValue(RibbonProperty);
    }

    /// <summary>Gets or sets the small image source.</summary>
    public ImageSource SmallImageSource
    {
        get => (ImageSource)GetValue(SmallImageSourceProperty);
        set => SetValue(SmallImageSourceProperty, value);
    }

    /// <summary>Gets or sets the tool tip description.</summary>
    public string ToolTipDescription
    {
        get => (string)GetValue(ToolTipDescriptionProperty);
        set => SetValue(ToolTipDescriptionProperty, value);
    }

    /// <summary>Gets or sets the tool tip footer description.</summary>
    public string ToolTipFooterDescription
    {
        get => (string)GetValue(ToolTipFooterDescriptionProperty);
        set => SetValue(ToolTipFooterDescriptionProperty, value);
    }

    /// <summary>Gets or sets the tool tip footer image source.</summary>
    public ImageSource ToolTipFooterImageSource
    {
        get => (ImageSource)GetValue(ToolTipFooterImageSourceProperty);
        set => SetValue(ToolTipFooterImageSourceProperty, value);
    }

    /// <summary>Gets or sets the tool tip footer title.</summary>
    public string ToolTipFooterTitle
    {
        get => (string)GetValue(ToolTipFooterTitleProperty);
        set => SetValue(ToolTipFooterTitleProperty, value);
    }

    /// <summary>Gets or sets the tool tip image source.</summary>
    public ImageSource ToolTipImageSource
    {
        get => (ImageSource)GetValue(ToolTipImageSourceProperty);
        set => SetValue(ToolTipImageSourceProperty, value);
    }

    /// <summary>Gets or sets the tool tip title.</summary>
    public string ToolTipTitle
    {
        get => (string)GetValue(ToolTipTitleProperty);
        set => SetValue(ToolTipTitleProperty, value);
    }

    /// <summary>Gets the items presenter of the template of the group, which the key tips of its controls are aligned with; null without one.</summary>
    internal ItemsPresenter ItemsPresenter => GetTemplateChild(ItemsPresenterTemplatePartName) as ItemsPresenter;

    /// <summary>
    /// Computes the sizes of the group again, later, so that its controls are in the tree by then: the sizes are derived from the
    /// properties of the controls. Requests made while one is waiting are folded into it.
    /// </summary>
    internal void QueueGroupSizeDefinitionsUpdate()
    {
        if (_isGroupSizeUpdatePending)
        {
            return;
        }

        _isGroupSizeUpdatePending = true;
        _ = Dispatcher.InvokeAsync(UpdateGroupSizeDefinitionsCallback, DispatcherPriority.Loaded);
    }

    /// <summary>Responds to the activating key tip notification.</summary>
    /// <param name="e">The e.</param>
    protected virtual void OnActivatingKeyTip(ActivatingKeyTipEventArgs e) => throw new NotSupportedException("RibbonGroup.OnActivatingKeyTip is not implemented by RPF yet.");

    /// <summary>Responds to the create automation peer notification.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonGroupAutomationPeer(this);

    /// <summary>Responds to the key tip accessed notification.</summary>
    /// <param name="e">The e.</param>
    protected virtual void OnKeyTipAccessed(KeyTipAccessedEventArgs e) => throw new NotSupportedException("RibbonGroup.OnKeyTipAccessed is not implemented by RPF yet.");

    /// <summary>
    /// Coerces the size definitions of the group and asks for a new layout. Applying the current size to the controls of the group
    /// arrives with the port of the group itself.
    /// </summary>
    private void UpdateGroupSizeDefinitionsCallback()
    {
        CoerceValue(GroupSizeDefinitionsProperty);
        InvalidateMeasure();
        _isGroupSizeUpdatePending = false;
    }
}
