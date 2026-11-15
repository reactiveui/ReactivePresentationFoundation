// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon.</summary>
[SuppressMessage("Design", "SST2304", Justification = "WPF declares these events with their own delegate types.")]
[SuppressMessage("Design", "RCS1159", Justification = "WPF declares these events with their own delegate types.")]
[SuppressMessage("Design", "SST2318", Justification = "Each method raises the routed event carried by its own event data.")]
public partial class Ribbon : Selector
{
    /// <summary>Identifies the application menu dependency property.</summary>
    public static readonly DependencyProperty ApplicationMenuProperty = DependencyProperty.Register(nameof(ApplicationMenu), typeof(RibbonApplicationMenu), typeof(Ribbon));

    /// <summary>Identifies the checked background dependency property.</summary>
    public static readonly DependencyProperty CheckedBackgroundProperty = DependencyProperty.Register(nameof(CheckedBackground), typeof(Brush), typeof(Ribbon));

    /// <summary>Identifies the checked border brush dependency property.</summary>
    public static readonly DependencyProperty CheckedBorderBrushProperty = DependencyProperty.Register(nameof(CheckedBorderBrush), typeof(Brush), typeof(Ribbon));

    /// <summary>Identifies the collapsed routed event.</summary>
    public static readonly RoutedEvent CollapsedEvent = EventManager.RegisterRoutedEvent(nameof(Collapsed), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(Ribbon));

    /// <summary>Identifies the contextual tab group header template dependency property.</summary>
    public static readonly DependencyProperty ContextualTabGroupHeaderTemplateProperty =
        DependencyProperty.Register(nameof(ContextualTabGroupHeaderTemplate), typeof(DataTemplate), typeof(Ribbon));

    /// <summary>Identifies the contextual tab groups source dependency property.</summary>
    public static readonly DependencyProperty ContextualTabGroupsSourceProperty =
        DependencyProperty.Register(nameof(ContextualTabGroupsSource), typeof(IEnumerable), typeof(Ribbon));

    /// <summary>Identifies the contextual tab group style dependency property.</summary>
    public static readonly DependencyProperty ContextualTabGroupStyleProperty = DependencyProperty.Register(nameof(ContextualTabGroupStyle), typeof(Style), typeof(Ribbon));

    /// <summary>Identifies the expanded routed event.</summary>
    public static readonly RoutedEvent ExpandedEvent = EventManager.RegisterRoutedEvent(nameof(Expanded), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(Ribbon));

    /// <summary>Identifies the focused background dependency property.</summary>
    public static readonly DependencyProperty FocusedBackgroundProperty = DependencyProperty.Register(nameof(FocusedBackground), typeof(Brush), typeof(Ribbon));

    /// <summary>Identifies the focused border brush dependency property.</summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty = DependencyProperty.Register(nameof(FocusedBorderBrush), typeof(Brush), typeof(Ribbon));

    /// <summary>Identifies the help pane content dependency property.</summary>
    public static readonly DependencyProperty HelpPaneContentProperty = DependencyProperty.Register(nameof(HelpPaneContent), typeof(object), typeof(Ribbon));

    /// <summary>Identifies the help pane content template dependency property.</summary>
    public static readonly DependencyProperty HelpPaneContentTemplateProperty = DependencyProperty.Register(nameof(HelpPaneContentTemplate), typeof(DataTemplate), typeof(Ribbon));

    /// <summary>Identifies the is collapsed dependency property.</summary>
    public static readonly DependencyProperty IsCollapsedProperty = DependencyProperty.Register(nameof(IsCollapsed), typeof(bool), typeof(Ribbon));

    /// <summary>Identifies the is drop down open dependency property.</summary>
    public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(nameof(IsDropDownOpen), typeof(bool), typeof(Ribbon));

    /// <summary>Identifies the is hosted in ribbon window dependency property.</summary>
    public static readonly DependencyProperty IsHostedInRibbonWindowProperty;

    /// <summary>Identifies the is minimized dependency property.</summary>
    public static readonly DependencyProperty IsMinimizedProperty = DependencyProperty.Register(nameof(IsMinimized), typeof(bool), typeof(Ribbon));

    /// <summary>Identifies the mouse over background dependency property.</summary>
    public static readonly DependencyProperty MouseOverBackgroundProperty = DependencyProperty.Register(nameof(MouseOverBackground), typeof(Brush), typeof(Ribbon));

    /// <summary>Identifies the mouse over border brush dependency property.</summary>
    public static readonly DependencyProperty MouseOverBorderBrushProperty = DependencyProperty.Register(nameof(MouseOverBorderBrush), typeof(Brush), typeof(Ribbon));

    /// <summary>Identifies the pressed background dependency property.</summary>
    public static readonly DependencyProperty PressedBackgroundProperty = DependencyProperty.Register(nameof(PressedBackground), typeof(Brush), typeof(Ribbon));

    /// <summary>Identifies the pressed border brush dependency property.</summary>
    public static readonly DependencyProperty PressedBorderBrushProperty = DependencyProperty.Register(nameof(PressedBorderBrush), typeof(Brush), typeof(Ribbon));

    /// <summary>Identifies the quick access tool bar dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarProperty =
        DependencyProperty.Register(nameof(QuickAccessToolBar), typeof(RibbonQuickAccessToolBar), typeof(Ribbon));

    /// <summary>Identifies the show quick access tool bar on top dependency property.</summary>
    public static readonly DependencyProperty ShowQuickAccessToolBarOnTopProperty = DependencyProperty.Register(nameof(ShowQuickAccessToolBarOnTop), typeof(bool), typeof(Ribbon));

    /// <summary>Identifies the tab header style dependency property.</summary>
    public static readonly DependencyProperty TabHeaderStyleProperty =
        DependencyProperty.Register(nameof(TabHeaderStyle), typeof(Style), typeof(Ribbon), new FrameworkPropertyMetadata(OnTabHeaderPropertyChanged));

    /// <summary>Identifies the tab header template dependency property.</summary>
    public static readonly DependencyProperty TabHeaderTemplateProperty =
        DependencyProperty.Register(nameof(TabHeaderTemplate), typeof(DataTemplate), typeof(Ribbon), new FrameworkPropertyMetadata(OnTabHeaderPropertyChanged));

    /// <summary>Identifies the title dependency property.</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(nameof(Title), typeof(object), typeof(Ribbon));

    /// <summary>Identifies the title template dependency property.</summary>
    public static readonly DependencyProperty TitleTemplateProperty = DependencyProperty.Register(nameof(TitleTemplate), typeof(DataTemplate), typeof(Ribbon));

    /// <summary>Identifies the window icon visibility dependency property.</summary>
    public static readonly DependencyProperty WindowIconVisibilityProperty = DependencyProperty.Register(nameof(WindowIconVisibility), typeof(Visibility), typeof(Ribbon));

    /// <summary>Stores the key that writes the is hosted in ribbon window dependency property.</summary>
    private static readonly DependencyPropertyKey IsHostedInRibbonWindowPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsHostedInRibbonWindow), typeof(bool), typeof(Ribbon), new(default(bool)));

    /// <summary>Initializes static members of the <see cref="Ribbon"/> class.</summary>
    static Ribbon()
    {
        IsHostedInRibbonWindowProperty = IsHostedInRibbonWindowPropertyKey.DependencyProperty;
        var ownerType = typeof(Ribbon);
        EventManager.RegisterClassHandler(ownerType, ContextMenuOpeningEvent, new ContextMenuEventHandler(OnContextMenuOpeningThunk), true);
        EventManager.RegisterClassHandler(ownerType, ContextMenuClosingEvent, new ContextMenuEventHandler(OnContextMenuClosingThunk), true);
    }

    /// <summary>Occurs when the collapsed event is raised.</summary>
    public event RoutedEventHandler Collapsed
    {
        add => AddHandler(CollapsedEvent, value);
        remove => RemoveHandler(CollapsedEvent, value);
    }

    /// <summary>Occurs when the expanded event is raised.</summary>
    public event RoutedEventHandler Expanded
    {
        add => AddHandler(ExpandedEvent, value);
        remove => RemoveHandler(ExpandedEvent, value);
    }

    /// <summary>Gets or sets the application menu.</summary>
    public RibbonApplicationMenu ApplicationMenu
    {
        get => (RibbonApplicationMenu)GetValue(ApplicationMenuProperty);
        set => SetValue(ApplicationMenuProperty, value);
    }

    /// <summary>Gets or sets the checked background.</summary>
    public Brush CheckedBackground
    {
        get => (Brush)GetValue(CheckedBackgroundProperty);
        set => SetValue(CheckedBackgroundProperty, value);
    }

    /// <summary>Gets or sets the checked border brush.</summary>
    public Brush CheckedBorderBrush
    {
        get => (Brush)GetValue(CheckedBorderBrushProperty);
        set => SetValue(CheckedBorderBrushProperty, value);
    }

    /// <summary>Gets or sets the contextual tab group header template.</summary>
    public DataTemplate ContextualTabGroupHeaderTemplate
    {
        get => (DataTemplate)GetValue(ContextualTabGroupHeaderTemplateProperty);
        set => SetValue(ContextualTabGroupHeaderTemplateProperty, value);
    }

    /// <summary>Gets the contextual tab groups.</summary>
    public Collection<RibbonContextualTabGroup> ContextualTabGroups { get; } = new();

    /// <summary>Gets or sets the contextual tab groups source.</summary>
    public IEnumerable ContextualTabGroupsSource
    {
        get => (IEnumerable)GetValue(ContextualTabGroupsSourceProperty);
        set => SetValue(ContextualTabGroupsSourceProperty, value);
    }

    /// <summary>Gets or sets the contextual tab group style.</summary>
    public Style ContextualTabGroupStyle
    {
        get => (Style)GetValue(ContextualTabGroupStyleProperty);
        set => SetValue(ContextualTabGroupStyleProperty, value);
    }

    /// <summary>Gets or sets the focused background.</summary>
    public Brush FocusedBackground
    {
        get => (Brush)GetValue(FocusedBackgroundProperty);
        set => SetValue(FocusedBackgroundProperty, value);
    }

    /// <summary>Gets or sets the focused border brush.</summary>
    public Brush FocusedBorderBrush
    {
        get => (Brush)GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
    }

    /// <summary>Gets or sets the help pane content.</summary>
    public object HelpPaneContent
    {
        get => GetValue(HelpPaneContentProperty);
        set => SetValue(HelpPaneContentProperty, value);
    }

    /// <summary>Gets or sets the help pane content template.</summary>
    public DataTemplate HelpPaneContentTemplate
    {
        get => (DataTemplate)GetValue(HelpPaneContentTemplateProperty);
        set => SetValue(HelpPaneContentTemplateProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether is collapsed applies.</summary>
    public bool IsCollapsed
    {
        get => (bool)GetValue(IsCollapsedProperty);
        set => SetValue(IsCollapsedProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether is drop down open applies.</summary>
    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>Gets a value indicating whether is hosted in ribbon window applies.</summary>
    public bool IsHostedInRibbonWindow
    {
        get => (bool)GetValue(IsHostedInRibbonWindowProperty);
    }

    /// <summary>Gets or sets a value indicating whether is minimized applies.</summary>
    public bool IsMinimized
    {
        get => (bool)GetValue(IsMinimizedProperty);
        set => SetValue(IsMinimizedProperty, value);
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

    /// <summary>Gets or sets the pressed background.</summary>
    public Brush PressedBackground
    {
        get => (Brush)GetValue(PressedBackgroundProperty);
        set => SetValue(PressedBackgroundProperty, value);
    }

    /// <summary>Gets or sets the pressed border brush.</summary>
    public Brush PressedBorderBrush
    {
        get => (Brush)GetValue(PressedBorderBrushProperty);
        set => SetValue(PressedBorderBrushProperty, value);
    }

    /// <summary>Gets or sets the quick access tool bar.</summary>
    public RibbonQuickAccessToolBar QuickAccessToolBar
    {
        get => (RibbonQuickAccessToolBar)GetValue(QuickAccessToolBarProperty);
        set => SetValue(QuickAccessToolBarProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether show quick access tool bar on top applies.</summary>
    public bool ShowQuickAccessToolBarOnTop
    {
        get => (bool)GetValue(ShowQuickAccessToolBarOnTopProperty);
        set => SetValue(ShowQuickAccessToolBarOnTopProperty, value);
    }

    /// <summary>Gets or sets the tab header style.</summary>
    public Style TabHeaderStyle
    {
        get => (Style)GetValue(TabHeaderStyleProperty);
        set => SetValue(TabHeaderStyleProperty, value);
    }

    /// <summary>Gets or sets the tab header template.</summary>
    public DataTemplate TabHeaderTemplate
    {
        get => (DataTemplate)GetValue(TabHeaderTemplateProperty);
        set => SetValue(TabHeaderTemplateProperty, value);
    }

    /// <summary>Gets or sets the title.</summary>
    public object Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets or sets the title template.</summary>
    public DataTemplate TitleTemplate
    {
        get => (DataTemplate)GetValue(TitleTemplateProperty);
        set => SetValue(TitleTemplateProperty, value);
    }

    /// <summary>Gets or sets the window icon visibility.</summary>
    public Visibility WindowIconVisibility
    {
        get => (Visibility)GetValue(WindowIconVisibilityProperty);
        set => SetValue(WindowIconVisibilityProperty, value);
    }

    /// <summary>Gets the element the context menu that is open was opened on.</summary>
    internal UIElement ContextMenuOriginalSource { get; private set; }

    /// <summary>
    /// Gets the popup that shows the groups of the selected tab while the ribbon is minimized. The template of the ribbon is not ported yet, so the popup is
    /// only found when a template has a part with the name WPF uses.
    /// </summary>
    internal Popup ItemsPresenterPopup => GetTemplateChild("PART_ITEMSPRESENTERPOPUP") as Popup;

    /// <summary>Gives up the keyboard focus and the mouse capture of the ribbon, unless key tips are shown.</summary>
    /// <param name="force">Whether to give them up while key tips are shown as well.</param>
    internal void RestoreFocusAndCapture(bool force)
    {
        if (!force && KeyTipService.Current.State != KeyTipService.KeyTipState.None)
        {
            return;
        }

        RibbonHelper.RestoreFocusAndCapture(this, this);
    }

    /// <summary>Gives up the keyboard focus and the mouse capture when a context menu closed and the ribbon shows no drop down.</summary>
    internal void RestoreFocusOnContextMenuClose()
    {
        if (IsDropDownOpen)
        {
            return;
        }

        RestoreFocusAndCapture(false);
    }

    /// <summary>Responds to the create automation peer notification.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonAutomationPeer(this);

    /// <summary>Remembers the element a context menu is opened on.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="e">The event data.</param>
    private static void OnContextMenuOpeningThunk(object sender, ContextMenuEventArgs e) => ((Ribbon)sender).ContextMenuOriginalSource = e.OriginalSource as UIElement;

    /// <summary>Forgets the element a context menu was opened on.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="e">The event data.</param>
    private static void OnContextMenuClosingThunk(object sender, ContextMenuEventArgs e) => ((Ribbon)sender).ContextMenuOriginalSource = null;
}
