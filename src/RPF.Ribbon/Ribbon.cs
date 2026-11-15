// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Ribbon.cs.
using System.Collections;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Input;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>
/// The main ribbon control, which consists of several tabs that contain groups of controls. The ribbon also provides improved context menus, enhanced screen
/// tips and keyboard shortcuts.
/// </summary>
[SuppressMessage("Design", "SST2304", Justification = "WPF declares these events with the delegate type RoutedEventHandler.")]
[SuppressMessage("Design", "RCS1159", Justification = "WPF declares these events with the delegate type RoutedEventHandler.")]
[StyleTypedProperty(Property = nameof(ContextualTabGroupStyle), StyleTargetType = typeof(RibbonContextualTabGroup))]
[StyleTypedProperty(Property = nameof(TabHeaderStyle), StyleTargetType = typeof(RibbonTabHeader))]
[TemplatePart(Name = ContextualTabGroupItemsControlTemplateName, Type = typeof(RibbonContextualTabGroupItemsControl))]
[TemplatePart(Name = TitlePanelTemplateName, Type = typeof(RibbonTitlePanel))]
[TemplatePart(Name = TitleHostTemplateName, Type = typeof(ContentPresenter))]
[TemplatePart(Name = QatHostTemplateName, Type = typeof(Grid))]
[TemplatePart(Name = HelpPaneTemplateName, Type = typeof(ContentPresenter))]
[TemplatePart(Name = ItemsPresenterPopupTemplateName, Type = typeof(Popup))]
public partial class Ribbon : Selector
{
    /// <summary>The name of the part that shows the headers of the contextual tab groups.</summary>
    private const string ContextualTabGroupItemsControlTemplateName = "PART_ContextualTabGroupItemsControl";

    /// <summary>The name of the part that lays out the title bar.</summary>
    private const string TitlePanelTemplateName = "PART_TitlePanel";

    /// <summary>The name of the part that shows the title.</summary>
    private const string TitleHostTemplateName = "PART_TitleHost";

    /// <summary>The name of the part that hosts the quick access toolbar above the ribbon.</summary>
    private const string QatHostTemplateName = "QatTopHost";

    /// <summary>The name of the part that shows the help pane.</summary>
    private const string HelpPaneTemplateName = "PART_HelpPane";

    /// <summary>The name of the popup that shows the groups of the selected tab while the ribbon is minimized.</summary>
    private const string ItemsPresenterPopupTemplateName = "PART_ITEMSPRESENTERPOPUP";

    /// <summary>The name of the part that shows the tabs.</summary>
    private const string ItemsPresenterTemplateName = "ItemsPresenter";

    /// <summary>The name of the part that shows the headers of the tabs.</summary>
    private const string TabHeaderItemsControlTemplateName = "TabHeaderItemsControl";

    /// <summary>The width below which the window collapses the ribbon.</summary>
    private const double CollapseWidth = 300.0;

    /// <summary>The height below which the window collapses the ribbon.</summary>
    private const double CollapseHeight = 250.0;

    /// <summary>The accumulated wheel delta that changes the selected tab.</summary>
    private const double MouseWheelSelectionChangeThreshold = 100;

    /// <summary>The headers the tab header items control shows, one for each tab.</summary>
    private readonly ObservableCollection<object> _tabHeaderItemsSource = [];

    /// <summary>The items control that hosts the headers of the tabs.</summary>
    private RibbonTabHeaderItemsControl _tabHeaderItemsControl;

    /// <summary>The popup that shows the groups of the selected tab while the ribbon is minimized.</summary>
    private Popup _itemsPresenterPopup;

    /// <summary>The presenter of the tabs.</summary>
    private ItemsPresenter _itemsPresenter;

    /// <summary>The element that hosts the help pane.</summary>
    private UIElement _helpPaneHost;

    /// <summary>The element that hosts the quick access toolbar above the ribbon.</summary>
    private UIElement _qatTopHost;

    /// <summary>The element that shows the title.</summary>
    private UIElement _titleHost;

    /// <summary>The control that shows the headers of the contextual tab groups.</summary>
    private RibbonContextualTabGroupItemsControl _groupHeaderItemsControl;

    /// <summary>Whether the tab whose header was clicked was selected before.</summary>
    private bool _selectedTabClicked;

    /// <summary>The sum of the wheel deltas since the selected tab changed.</summary>
    private double _mouseWheelCumulativeDelta;

    /// <summary>Whether a context menu of the ribbon is open.</summary>
    private bool _inContextMenu;

    /// <summary>Whether Escape gives the focus back to the header of the selected tab, which it does while the keyboard was used last.</summary>
    private bool _retainFocusOnEscape;

    /// <summary>The window that hosts the ribbon.</summary>
    private Window _window;

    /// <summary>The listener that takes the focus when key tip mode was entered; the service holds it weakly.</summary>
    private KeyTipService.KeyTipFocusEventHandler _keyTipEnterFocusHandler;

    /// <summary>The listener that restores the focus when key tip mode is left; the service holds it weakly.</summary>
    private KeyTipService.KeyTipFocusEventHandler _keyTipExitRestoreFocusHandler;

    /// <summary>Initializes static members of the <see cref="Ribbon"/> class: its default style, its panel, the commands of its context menu and its class handlers.</summary>
    static Ribbon()
    {
        IsHostedInRibbonWindowProperty = IsHostedInRibbonWindowPropertyKey.DependencyProperty;
        var ownerType = typeof(Ribbon);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        var itemsPanel = new ItemsPanelTemplate { StandaloneFactory = static () => new RibbonTabsPanel() };
        itemsPanel.Seal();
        ItemsPanelProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(itemsPanel));
        FocusManager.IsFocusScopeProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(true));
        BorderBrushProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnBorderBrushChanged));
        ContextMenuProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(RibbonHelper.OnContextMenuChanged, RibbonHelper.OnCoerceContextMenu));
        KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(KeyboardNavigationMode.Contained));
        KeyboardNavigation.TabNavigationProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(KeyboardNavigationMode.Cycle));
        RegisterClassHandlers(ownerType);
        RegisterCommandBindings(ownerType);
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Initializes a new instance of the <see cref="Ribbon"/> class and hooks the loaded event, which gives the ribbon its default application menu and toolbar.</summary>
    public Ribbon()
    {
        Loaded += OnLoaded;
        Loaded += OnLoadedInWindow;
        Unloaded += OnUnloadedFromWindow;
        AddHandler(PresentationSource.SourceChangedEvent, new SourceChangedEventHandler(OnSourceChangedHandler));
        SetOwnRibbon();

        // The key tip service holds these weakly, so the ribbon keeps them.
        _keyTipEnterFocusHandler = OnKeyTipEnterFocus;
        KeyTipService.Current.AddKeyTipEnterFocusHandler(_keyTipEnterFocusHandler);
        _keyTipExitRestoreFocusHandler = OnKeyTipExitRestoreFocus;
        KeyTipService.Current.AddKeyTipExitRestoreFocusHandler(_keyTipExitRestoreFocusHandler);
        ItemContainerGenerator.StatusChanged += OnItemContainerGeneratorStatusChanged;
        IsVisibleChanged += HandleIsVisibleChanged;
    }

    /// <summary>Gets the element the context menu that is open was opened on.</summary>
    internal UIElement ContextMenuOriginalSource { get; private set; }

    /// <summary>Gets the panel that lays out the title bar.</summary>
    internal RibbonTitlePanel RibbonTitlePanel { get; private set; }

    /// <summary>Gets the control that shows the headers of the contextual tab groups.</summary>
    internal RibbonContextualTabGroupItemsControl ContextualTabGroupItemsControl
    {
        get => _groupHeaderItemsControl;
        private set => _groupHeaderItemsControl = value;
    }

    /// <summary>Gets the element that hosts the quick access toolbar above the ribbon.</summary>
    internal UIElement QatTopHost
    {
        get => _qatTopHost;
        private set => _qatTopHost = value;
    }

    /// <summary>Gets the element that shows the title.</summary>
    internal UIElement TitleHost
    {
        get => _titleHost;
        private set => _titleHost = value;
    }

    /// <summary>Gets the element that hosts the help pane.</summary>
    internal UIElement HelpPaneHost
    {
        get => _helpPaneHost;
        private set => _helpPaneHost = value;
    }

    /// <summary>Gets the map from the position of a tab in the collection to the position of its header on screen; the panel of the tab headers fills it while it arranges.</summary>
    internal Dictionary<int, int> TabIndexToDisplayIndexMap { get; } = [];

    /// <summary>Gets the map from the position of a tab header on screen to the position of its tab in the collection; the panel of the tab headers fills it while it arranges.</summary>
    internal Dictionary<int, int> TabDisplayIndexToIndexMap { get; } = [];

    /// <summary>Gets the items control that hosts the headers of the tabs.</summary>
    internal RibbonTabHeaderItemsControl RibbonTabHeaderItemsControl
    {
        get => _tabHeaderItemsControl;
        private set => _tabHeaderItemsControl = value;
    }

    /// <summary>Gets the popup that shows the groups of the selected tab while the ribbon is minimized.</summary>
    internal Popup ItemsPresenterPopup
    {
        get => _itemsPresenterPopup;
        private set => _itemsPresenterPopup = value;
    }

    /// <summary>Gets the headers of the tabs, which the tab header items control presents.</summary>
    internal ObservableCollection<object> TabHeaderItemsSource => _tabHeaderItemsSource;

    /// <summary>Gets an enumerator for the logical children of the ribbon: its items, its application menu and its quick access toolbar.</summary>
    protected internal override IEnumerator LogicalChildren => GetLogicalChildren();

    /// <summary>Finds the parts of the template: the tab headers, the contextual tab groups, the title, the toolbar host and the help pane.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _itemsPresenter = GetTemplateChild(ItemsPresenterTemplateName) as ItemsPresenter;
        ItemsPresenterPopup = GetTemplateChild(ItemsPresenterPopupTemplateName) as Popup;
        RibbonTabHeaderItemsControl = GetTemplateChild(TabHeaderItemsControlTemplateName) as RibbonTabHeaderItemsControl;
        if (_tabHeaderItemsControl is not null && _tabHeaderItemsControl.ItemsSource is null)
        {
            _tabHeaderItemsControl.ItemsSource = _tabHeaderItemsSource;
        }

        ContextualTabGroupItemsControl = GetTemplateChild(ContextualTabGroupItemsControlTemplateName) as RibbonContextualTabGroupItemsControl;
        InitializeContextualTabGroupItemsControl();
        RibbonTitlePanel = GetTemplateChild(TitlePanelTemplateName) as RibbonTitlePanel;
        QatTopHost = GetTemplateChild(QatHostTemplateName) as UIElement;
        TitleHost = GetTemplateChild(TitleHostTemplateName) as UIElement;
        HelpPaneHost = GetTemplateChild(HelpPaneTemplateName) as UIElement;

        UpdateItemsPresenterHost();

        // Coerce to get a default context menu if none has been specified.
        PropertyHelper.TransferProperty(this, ContextMenuProperty);
        PropertyHelper.TransferProperty(this, RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty);
    }

    /// <summary>Creates the automation peer of the ribbon.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonAutomationPeer(this);

    /// <summary>Registers the handlers of the events the ribbon handles for its class: the dismissal of popups, the cloning of controls and the context menu.</summary>
    /// <param name="ownerType">The type of the ribbon.</param>
    private static void RegisterClassHandlers(Type ownerType)
    {
        EventManager.RegisterClassHandler(ownerType, Mouse.PreviewMouseDownOutsideCapturedElementEvent, new MouseButtonEventHandler(OnClickThroughThunk));
        EventManager.RegisterClassHandler(ownerType, Mouse.LostMouseCaptureEvent, new MouseEventHandler(OnLostMouseCaptureThunk));
        EventManager.RegisterClassHandler(ownerType, RibbonControlService.DismissPopupEvent, new RibbonDismissPopupEventHandler(OnDismissPopupThunk));
        EventManager.RegisterClassHandler(ownerType, RibbonQuickAccessToolBar.CloneEvent, new RibbonQuickAccessToolBarCloneEventHandler(OnCloneThunk));
        EventManager.RegisterClassHandler(ownerType, ContextMenuOpeningEvent, new ContextMenuEventHandler(OnContextMenuOpeningThunk), true);
        EventManager.RegisterClassHandler(ownerType, ContextMenuClosingEvent, new ContextMenuEventHandler(OnContextMenuClosingThunk), true);
    }

    /// <summary>Gives the ribbon its default application menu and quick access toolbar once it is loaded.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="e">The event data.</param>
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;

        // Create the default application menu if none is set.
        ApplicationMenu ??= new();

        // Create the default quick access toolbar if none is set.
        QuickAccessToolBar ??= new();
    }

    /// <summary>Makes the ribbon the ribbon of itself, which every element below it inherits.</summary>
    private void SetOwnRibbon() => SetValue(RibbonControlService.RibbonPropertyKey, this);

    /// <summary>Gives the contextual tab groups, or their source, to the control that shows their headers.</summary>
    /// <exception cref="InvalidOperationException">The ribbon has contextual tab groups and a source of them.</exception>
    private void InitializeContextualTabGroupItemsControl()
    {
        if (_groupHeaderItemsControl is null || _groupHeaderItemsControl.ItemsSource is not null)
        {
            return;
        }

        if (ContextualTabGroupsSource is not null && ContextualTabGroups.Count > 0)
        {
            throw new InvalidOperationException(RibbonStrings.ContextualTabHeadersSourceInvalid);
        }

        if (ContextualTabGroupsSource is not null)
        {
            _groupHeaderItemsControl.ItemsSource = ContextualTabGroupsSource;
        }
        else
        {
            _groupHeaderItemsControl.ItemsSource = ContextualTabGroups;
        }
    }

    /// <summary>Enumerates the logical children: the items, then the application menu and the quick access toolbar.</summary>
    /// <returns>The enumerator.</returns>
    private IEnumerator GetLogicalChildren()
    {
        var children = base.LogicalChildren;
        while (children.MoveNext())
        {
            yield return children.Current;
        }

        if (ApplicationMenu is not null)
        {
            yield return ApplicationMenu;
        }

        if (QuickAccessToolBar is not null)
        {
            yield return QuickAccessToolBar;
        }
    }
}
