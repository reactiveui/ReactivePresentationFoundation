// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Ribbon.cs.
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>The dependency properties of the ribbon.</content>
public partial class Ribbon
{
    /// <summary>Identifies the <see cref="Collapsed"/> routed event, which is raised when the ribbon is collapsed.</summary>
    public static readonly RoutedEvent CollapsedEvent = EventManager.RegisterRoutedEvent(nameof(Collapsed), RoutingStrategy.Direct, typeof(RoutedEventHandler), typeof(Ribbon));

    /// <summary>Identifies the <see cref="Expanded"/> routed event, which is raised when the ribbon is expanded.</summary>
    public static readonly RoutedEvent ExpandedEvent = EventManager.RegisterRoutedEvent(nameof(Expanded), RoutingStrategy.Direct, typeof(RoutedEventHandler), typeof(Ribbon));

    /// <summary>Identifies the <see cref="ApplicationMenu"/> dependency property.</summary>
    public static readonly DependencyProperty ApplicationMenuProperty =
        DependencyProperty.Register(nameof(ApplicationMenu), typeof(RibbonApplicationMenu), typeof(Ribbon), new FrameworkPropertyMetadata(null, OnApplicationMenuChanged));

    /// <summary>Identifies the <see cref="CheckedBackground"/> dependency property.</summary>
    public static readonly DependencyProperty CheckedBackgroundProperty =
        DependencyProperty.Register(nameof(CheckedBackground), typeof(Brush), typeof(Ribbon), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="CheckedBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty CheckedBorderBrushProperty =
        DependencyProperty.Register(nameof(CheckedBorderBrush), typeof(Brush), typeof(Ribbon), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="ContextualTabGroupHeaderTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty ContextualTabGroupHeaderTemplateProperty = DependencyProperty.Register(
        nameof(ContextualTabGroupHeaderTemplate),
        typeof(DataTemplate),
        typeof(Ribbon),
        new FrameworkPropertyMetadata(null, OnNotifyContextualTabGroupPropertyChanged));

    /// <summary>Identifies the <see cref="ContextualTabGroupsSource"/> dependency property.</summary>
    public static readonly DependencyProperty ContextualTabGroupsSourceProperty = DependencyProperty.Register(
        nameof(ContextualTabGroupsSource),
        typeof(IEnumerable),
        typeof(Ribbon),
        new FrameworkPropertyMetadata((IEnumerable)null, OnContextualTabGroupsSourceChanged));

    /// <summary>Identifies the <see cref="ContextualTabGroupStyle"/> dependency property.</summary>
    public static readonly DependencyProperty ContextualTabGroupStyleProperty = DependencyProperty.Register(
        nameof(ContextualTabGroupStyle),
        typeof(Style),
        typeof(Ribbon),
        new FrameworkPropertyMetadata(null, OnNotifyContextualTabGroupPropertyChanged));

    /// <summary>Identifies the <see cref="FocusedBackground"/> dependency property.</summary>
    public static readonly DependencyProperty FocusedBackgroundProperty =
        DependencyProperty.Register(nameof(FocusedBackground), typeof(Brush), typeof(Ribbon), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="FocusedBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(nameof(FocusedBorderBrush), typeof(Brush), typeof(Ribbon), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="HelpPaneContent"/> dependency property.</summary>
    public static readonly DependencyProperty HelpPaneContentProperty = DependencyProperty.Register(nameof(HelpPaneContent), typeof(object), typeof(Ribbon), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="HelpPaneContentTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty HelpPaneContentTemplateProperty =
        DependencyProperty.Register(nameof(HelpPaneContentTemplate), typeof(DataTemplate), typeof(Ribbon), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IsCollapsed"/> dependency property.</summary>
    public static readonly DependencyProperty IsCollapsedProperty =
        DependencyProperty.Register(nameof(IsCollapsed), typeof(bool), typeof(Ribbon), new FrameworkPropertyMetadata(false, OnIsCollapsedChanged, CoerceIsCollapsed));

    /// <summary>Identifies the <see cref="IsDropDownOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsDropDownOpenProperty =
        DependencyProperty.Register(nameof(IsDropDownOpen), typeof(bool), typeof(Ribbon), new FrameworkPropertyMetadata(false, OnIsDropDownOpenChanged, OnCoerceIsDropDownOpen));

    /// <summary>Identifies the <see cref="IsHostedInRibbonWindow"/> dependency property.</summary>
    public static readonly DependencyProperty IsHostedInRibbonWindowProperty;

    /// <summary>Identifies the <see cref="IsMinimized"/> dependency property.</summary>
    public static readonly DependencyProperty IsMinimizedProperty =
        DependencyProperty.Register(nameof(IsMinimized), typeof(bool), typeof(Ribbon), new FrameworkPropertyMetadata(false, OnIsMinimizedChanged, CoerceIsMinimized));

    /// <summary>Identifies the <see cref="MouseOverBackground"/> dependency property.</summary>
    public static readonly DependencyProperty MouseOverBackgroundProperty =
        DependencyProperty.Register(nameof(MouseOverBackground), typeof(Brush), typeof(Ribbon), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="MouseOverBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty MouseOverBorderBrushProperty =
        DependencyProperty.Register(nameof(MouseOverBorderBrush), typeof(Brush), typeof(Ribbon), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="PressedBackground"/> dependency property.</summary>
    public static readonly DependencyProperty PressedBackgroundProperty =
        DependencyProperty.Register(nameof(PressedBackground), typeof(Brush), typeof(Ribbon), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="PressedBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty PressedBorderBrushProperty =
        DependencyProperty.Register(nameof(PressedBorderBrush), typeof(Brush), typeof(Ribbon), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="QuickAccessToolBar"/> dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarProperty = DependencyProperty.Register(
        nameof(QuickAccessToolBar),
        typeof(RibbonQuickAccessToolBar),
        typeof(Ribbon),
        new FrameworkPropertyMetadata(null, OnQuickAccessToolBarChanged));

    /// <summary>Identifies the <see cref="ShowQuickAccessToolBarOnTop"/> dependency property.</summary>
    public static readonly DependencyProperty ShowQuickAccessToolBarOnTopProperty =
        DependencyProperty.Register(nameof(ShowQuickAccessToolBarOnTop), typeof(bool), typeof(Ribbon), new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="TabHeaderStyle"/> dependency property.</summary>
    public static readonly DependencyProperty TabHeaderStyleProperty =
        DependencyProperty.Register(nameof(TabHeaderStyle), typeof(Style), typeof(Ribbon), new FrameworkPropertyMetadata(null, OnNotifyTabHeaderPropertyChanged));

    /// <summary>Identifies the <see cref="TabHeaderTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty TabHeaderTemplateProperty =
        DependencyProperty.Register(nameof(TabHeaderTemplate), typeof(DataTemplate), typeof(Ribbon), new FrameworkPropertyMetadata(null, OnNotifyTabHeaderPropertyChanged));

    /// <summary>Identifies the <see cref="Title"/> dependency property.</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(nameof(Title), typeof(object), typeof(Ribbon), new FrameworkPropertyMetadata(null, null, OnCoerceTitle));

    /// <summary>Identifies the <see cref="TitleTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty TitleTemplateProperty = DependencyProperty.Register(nameof(TitleTemplate), typeof(DataTemplate), typeof(Ribbon), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="WindowIconVisibility"/> dependency property.</summary>
    public static readonly DependencyProperty WindowIconVisibilityProperty = DependencyProperty.Register(
        nameof(WindowIconVisibility),
        typeof(Visibility),
        typeof(Ribbon),
        new UIPropertyMetadata(Visibility.Visible, OnWindowIconVisibilityChanged));

    /// <summary>Stores the key that writes the <see cref="IsHostedInRibbonWindow"/> dependency property.</summary>
    private static readonly DependencyPropertyKey IsHostedInRibbonWindowPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsHostedInRibbonWindow), typeof(bool), typeof(Ribbon), new FrameworkPropertyMetadata(false));

    /// <summary>The contextual tab groups of the ribbon, created when they are first asked for.</summary>
    private ObservableCollection<RibbonContextualTabGroup> _tabGroupHeaders;

    /// <summary>Occurs when the ribbon is collapsed.</summary>
    public event RoutedEventHandler Collapsed
    {
        add => AddHandler(CollapsedEvent, value, false);
        remove => RemoveHandler(CollapsedEvent, value);
    }

    /// <summary>Occurs when the ribbon is expanded.</summary>
    public event RoutedEventHandler Expanded
    {
        add => AddHandler(ExpandedEvent, value, false);
        remove => RemoveHandler(ExpandedEvent, value);
    }

    /// <summary>Gets or sets the application menu of the ribbon.</summary>
    public RibbonApplicationMenu ApplicationMenu
    {
        get => (RibbonApplicationMenu)GetValue(ApplicationMenuProperty);
        set => SetValue(ApplicationMenuProperty, value);
    }

    /// <summary>Gets or sets the background of a ribbon control in the checked state.</summary>
    public Brush CheckedBackground
    {
        get => (Brush)GetValue(CheckedBackgroundProperty);
        set => SetValue(CheckedBackgroundProperty, value);
    }

    /// <summary>Gets or sets the border brush of a ribbon control in the checked state.</summary>
    public Brush CheckedBorderBrush
    {
        get => (Brush)GetValue(CheckedBorderBrushProperty);
        set => SetValue(CheckedBorderBrushProperty, value);
    }

    /// <summary>Gets or sets the template of the headers of the contextual tab groups.</summary>
    public DataTemplate ContextualTabGroupHeaderTemplate
    {
        get => (DataTemplate)GetValue(ContextualTabGroupHeaderTemplateProperty);
        set => SetValue(ContextualTabGroupHeaderTemplateProperty, value);
    }

    /// <summary>Gets the contextual tab groups of the ribbon. They cannot be used together with <see cref="ContextualTabGroupsSource"/>.</summary>
    [System.ComponentModel.Bindable(true)]
    public Collection<RibbonContextualTabGroup> ContextualTabGroups
    {
        get
        {
            if (_tabGroupHeaders is null)
            {
                _tabGroupHeaders = [];
                _tabGroupHeaders.CollectionChanged += OnContextualTabGroupsCollectionChanged;
            }

            return _tabGroupHeaders;
        }
    }

    /// <summary>Gets or sets the source of the contextual tab groups.</summary>
    public IEnumerable ContextualTabGroupsSource
    {
        get => (IEnumerable)GetValue(ContextualTabGroupsSourceProperty);
        set => SetValue(ContextualTabGroupsSourceProperty, value);
    }

    /// <summary>Gets or sets the style of the headers of the contextual tab groups.</summary>
    public Style ContextualTabGroupStyle
    {
        get => (Style)GetValue(ContextualTabGroupStyleProperty);
        set => SetValue(ContextualTabGroupStyleProperty, value);
    }

    /// <summary>Gets or sets the background of a ribbon control in the focused state.</summary>
    public Brush FocusedBackground
    {
        get => (Brush)GetValue(FocusedBackgroundProperty);
        set => SetValue(FocusedBackgroundProperty, value);
    }

    /// <summary>Gets or sets the border brush of a ribbon control in the focused state.</summary>
    public Brush FocusedBorderBrush
    {
        get => (Brush)GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
    }

    /// <summary>Gets or sets the content of the help pane, which shows to the right of the tab headers.</summary>
    public object HelpPaneContent
    {
        get => GetValue(HelpPaneContentProperty);
        set => SetValue(HelpPaneContentProperty, value);
    }

    /// <summary>Gets or sets the template of the content of the help pane.</summary>
    public DataTemplate HelpPaneContentTemplate
    {
        get => (DataTemplate)GetValue(HelpPaneContentTemplateProperty);
        set => SetValue(HelpPaneContentTemplateProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the ribbon is collapsed, which it is while the window that hosts it is too small.</summary>
    public bool IsCollapsed
    {
        get => (bool)GetValue(IsCollapsedProperty);
        set => SetValue(IsCollapsedProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the popup of the selected tab is open, which it can be only while the ribbon is minimized.</summary>
    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>Gets a value indicating whether the ribbon is hosted in a ribbon window.</summary>
    public bool IsHostedInRibbonWindow
    {
        get => (bool)GetValue(IsHostedInRibbonWindowProperty);
        private set => SetValue(IsHostedInRibbonWindowPropertyKey, value);
    }

    /// <summary>Gets or sets a value indicating whether the ribbon is minimized: the groups of a tab show in a popup while its header is clicked.</summary>
    public bool IsMinimized
    {
        get => (bool)GetValue(IsMinimizedProperty);
        set => SetValue(IsMinimizedProperty, value);
    }

    /// <summary>Gets or sets the background of a ribbon control while the mouse is over it.</summary>
    public Brush MouseOverBackground
    {
        get => (Brush)GetValue(MouseOverBackgroundProperty);
        set => SetValue(MouseOverBackgroundProperty, value);
    }

    /// <summary>Gets or sets the border brush of a ribbon control while the mouse is over it.</summary>
    public Brush MouseOverBorderBrush
    {
        get => (Brush)GetValue(MouseOverBorderBrushProperty);
        set => SetValue(MouseOverBorderBrushProperty, value);
    }

    /// <summary>Gets or sets the background of a ribbon control while it is pressed.</summary>
    public Brush PressedBackground
    {
        get => (Brush)GetValue(PressedBackgroundProperty);
        set => SetValue(PressedBackgroundProperty, value);
    }

    /// <summary>Gets or sets the border brush of a ribbon control while it is pressed.</summary>
    public Brush PressedBorderBrush
    {
        get => (Brush)GetValue(PressedBorderBrushProperty);
        set => SetValue(PressedBorderBrushProperty, value);
    }

    /// <summary>Gets or sets the quick access toolbar of the ribbon.</summary>
    public RibbonQuickAccessToolBar QuickAccessToolBar
    {
        get => (RibbonQuickAccessToolBar)GetValue(QuickAccessToolBarProperty);
        set => SetValue(QuickAccessToolBarProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the quick access toolbar shows above the ribbon, in its title bar, or below it.</summary>
    public bool ShowQuickAccessToolBarOnTop
    {
        get => (bool)GetValue(ShowQuickAccessToolBarOnTopProperty);
        set => SetValue(ShowQuickAccessToolBarOnTopProperty, value);
    }

    /// <summary>Gets or sets the style of the headers of the tabs.</summary>
    public Style TabHeaderStyle
    {
        get => (Style)GetValue(TabHeaderStyleProperty);
        set => SetValue(TabHeaderStyleProperty, value);
    }

    /// <summary>Gets or sets the template of the headers of the tabs.</summary>
    public DataTemplate TabHeaderTemplate
    {
        get => (DataTemplate)GetValue(TabHeaderTemplateProperty);
        set => SetValue(TabHeaderTemplateProperty, value);
    }

    /// <summary>Gets or sets the title of the ribbon, which shows in its title bar; the title of the ribbon window replaces it while the ribbon is hosted in one.</summary>
    public object Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets or sets the template of the title.</summary>
    public DataTemplate TitleTemplate
    {
        get => (DataTemplate)GetValue(TitleTemplateProperty);
        set => SetValue(TitleTemplateProperty, value);
    }

    /// <summary>Gets or sets the visibility of the icon of the ribbon window that hosts the ribbon.</summary>
    public Visibility WindowIconVisibility
    {
        get => (Visibility)GetValue(WindowIconVisibilityProperty);
        set => SetValue(WindowIconVisibilityProperty, value);
    }

    /// <summary>Makes the application menu a logical child of the ribbon.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="e">The change.</param>
    private static void OnApplicationMenuChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var ribbon = (Ribbon)sender;
        if (e.OldValue is RibbonApplicationMenu oldMenu)
        {
            ribbon.RemoveLogicalChild(oldMenu);
        }

        if (e.NewValue is not RibbonApplicationMenu newMenu)
        {
            return;
        }

        ribbon.AddLogicalChild(newMenu);
    }

    /// <summary>Makes the quick access toolbar a logical child of the ribbon.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="e">The change.</param>
    private static void OnQuickAccessToolBarChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var ribbon = (Ribbon)sender;
        if (e.OldValue is RibbonQuickAccessToolBar oldToolBar)
        {
            ribbon.RemoveLogicalChild(oldToolBar);
        }

        if (e.NewValue is not RibbonQuickAccessToolBar newToolBar)
        {
            return;
        }

        ribbon.AddLogicalChild(newToolBar);
    }

    /// <summary>Gives the control that shows the contextual tab groups the new template or style for their headers.</summary>
    /// <param name="d">The ribbon.</param>
    /// <param name="e">The change.</param>
    private static void OnNotifyContextualTabGroupPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((Ribbon)d).ContextualTabGroupItemsControl?.NotifyPropertyChanged(e);

    /// <summary>Gives the tabs the new tab header style or template of the ribbon.</summary>
    /// <param name="d">The ribbon.</param>
    /// <param name="e">The change.</param>
    private static void OnNotifyTabHeaderPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ribbon = (Ribbon)d;
        var itemCount = ribbon.Items.Count;
        for (var i = 0; i < itemCount; i++)
        {
            (ribbon.ItemContainerGenerator.ContainerFromIndex(i) as RibbonTab)?.NotifyPropertyChanged(e);
        }
    }

    /// <summary>Gives the contextual tab groups to the control that shows their headers, and rejects the source while there are groups.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="args">The change.</param>
    /// <exception cref="InvalidOperationException">The ribbon has contextual tab groups already.</exception>
    private static void OnContextualTabGroupsSourceChanged(object sender, DependencyPropertyChangedEventArgs args)
    {
        var ribbon = (Ribbon)sender;
        if (ribbon.ContextualTabGroupsSource is not null && ribbon.ContextualTabGroups.Count > 0)
        {
            throw new InvalidOperationException(RibbonStrings.ContextualTabHeadersSourceInvalid);
        }

        ribbon.ContextualTabGroupItemsControl?.ItemsSource = (IEnumerable)args.NewValue;
    }

    /// <summary>Rejects a contextual tab group while the ribbon takes them from a source.</summary>
    /// <param name="sender">The collection.</param>
    /// <param name="e">The change.</param>
    /// <exception cref="InvalidOperationException">The ribbon has a source of contextual tab groups.</exception>
    private void OnContextualTabGroupsCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (ContextualTabGroupsSource is null || ContextualTabGroups.Count == 0)
        {
            return;
        }

        throw new InvalidOperationException(RibbonStrings.ContextualTabHeadersSourceInvalid);
    }
}
