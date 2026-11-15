// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonGalleryItem.cs.
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>An item of a category of a ribbon gallery: content that is highlighted by the mouse and the keyboard and selected by a click.</summary>
[SuppressMessage("Design", "SST2304", Justification = "WPF declares these events with their own delegate types.")]
public partial class RibbonGalleryItem : ContentControl, ISyncKeyTipAndContent
{
    /// <summary>Identifies the <see cref="Selected"/> routed event, raised when <see cref="IsSelected"/> becomes true.</summary>
    public static readonly RoutedEvent SelectedEvent = EventManager.RegisterRoutedEvent(nameof(Selected), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(RibbonGalleryItem));

    /// <summary>Identifies the <see cref="Unselected"/> routed event, raised when <see cref="IsSelected"/> becomes false.</summary>
    public static readonly RoutedEvent UnselectedEvent =
        EventManager.RegisterRoutedEvent(nameof(Unselected), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(RibbonGalleryItem));

    /// <summary>Identifies the <see cref="IsSelected"/> dependency property.</summary>
    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(
        nameof(IsSelected),
        typeof(bool),
        typeof(RibbonGalleryItem),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsSelectedChanged));

    /// <summary>Identifies the <see cref="IsHighlighted"/> dependency property.</summary>
    public static readonly DependencyProperty IsHighlightedProperty;

    /// <summary>Identifies the <see cref="IsPressed"/> dependency property.</summary>
    public static readonly DependencyProperty IsPressedProperty;

    /// <summary>Identifies the <see cref="Ribbon"/> dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty = RibbonControlService.RibbonProperty.AddOwner(typeof(RibbonGalleryItem));

    /// <summary>Identifies the <see cref="MouseOverBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty MouseOverBorderBrushProperty = RibbonControlService.MouseOverBorderBrushProperty.AddOwner(typeof(RibbonGalleryItem));

    /// <summary>Identifies the <see cref="MouseOverBackground"/> dependency property.</summary>
    public static readonly DependencyProperty MouseOverBackgroundProperty = RibbonControlService.MouseOverBackgroundProperty.AddOwner(typeof(RibbonGalleryItem));

    /// <summary>Identifies the <see cref="PressedBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty PressedBorderBrushProperty = RibbonControlService.PressedBorderBrushProperty.AddOwner(typeof(RibbonGalleryItem));

    /// <summary>Identifies the <see cref="PressedBackground"/> dependency property.</summary>
    public static readonly DependencyProperty PressedBackgroundProperty = RibbonControlService.PressedBackgroundProperty.AddOwner(typeof(RibbonGalleryItem));

    /// <summary>Identifies the <see cref="CheckedBackground"/> dependency property.</summary>
    public static readonly DependencyProperty CheckedBackgroundProperty = RibbonControlService.CheckedBackgroundProperty.AddOwner(typeof(RibbonGalleryItem));

    /// <summary>Identifies the <see cref="CheckedBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty CheckedBorderBrushProperty = RibbonControlService.CheckedBorderBrushProperty.AddOwner(typeof(RibbonGalleryItem));

    /// <summary>Identifies the <see cref="ToolTipTitle"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipTitleProperty =
        RibbonControlService.ToolTipTitleProperty.AddOwner(typeof(RibbonGalleryItem), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipDescription"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipDescriptionProperty =
        RibbonControlService.ToolTipDescriptionProperty.AddOwner(typeof(RibbonGalleryItem), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipImageSourceProperty =
        RibbonControlService.ToolTipImageSourceProperty.AddOwner(typeof(RibbonGalleryItem), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipFooterTitle"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterTitleProperty =
        RibbonControlService.ToolTipFooterTitleProperty.AddOwner(typeof(RibbonGalleryItem), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipFooterDescription"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterDescriptionProperty =
        RibbonControlService.ToolTipFooterDescriptionProperty.AddOwner(typeof(RibbonGalleryItem), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipFooterImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterImageSourceProperty =
        RibbonControlService.ToolTipFooterImageSourceProperty.AddOwner(typeof(RibbonGalleryItem), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="KeyTip"/> dependency property.</summary>
    public static readonly DependencyProperty KeyTipProperty =
        KeyTipService.KeyTipProperty.AddOwner(typeof(RibbonGalleryItem), new FrameworkPropertyMetadata(null, OnKeyTipChanged, CoerceKeyTip));

    /// <summary>The key that writes the <see cref="IsHighlighted"/> property.</summary>
    private static readonly DependencyPropertyKey IsHighlightedPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsHighlighted), typeof(bool), typeof(RibbonGalleryItem), new FrameworkPropertyMetadata(false, OnIsHighlightedChanged));

    /// <summary>The key that writes the <see cref="IsPressed"/> property.</summary>
    private static readonly DependencyPropertyKey IsPressedPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsPressed), typeof(bool), typeof(RibbonGalleryItem), new FrameworkPropertyMetadata(false));

    /// <summary>The flags of the synchronisation of the key tip and the content.</summary>
    private BitVector32 _bits = new(0);

    /// <summary>Initializes static members of the <see cref="RibbonGalleryItem"/> class.</summary>
    static RibbonGalleryItem()
    {
        IsHighlightedProperty = IsHighlightedPropertyKey.DependencyProperty;
        IsPressedProperty = IsPressedPropertyKey.DependencyProperty;
        var ownerType = typeof(RibbonGalleryItem);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        ContentProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, OnContentChanged, CoerceContent));
        ToolTipProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, RibbonHelper.CoerceRibbonToolTip));
        ToolTipService.ShowOnDisabledProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(true));
        AutomationProperties.IsOffscreenBehaviorProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(IsOffscreenBehavior.FromClip));
        EventManager.RegisterClassHandler(ownerType, KeyTipService.ActivatingKeyTipEvent, new ActivatingKeyTipEventHandler(OnActivatingKeyTipThunk));
        EventManager.RegisterClassHandler(ownerType, KeyTipService.KeyTipAccessedEvent, new KeyTipAccessedEventHandler(OnKeyTipAccessedThunk));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Occurs when <see cref="IsSelected"/> becomes true.</summary>
    public event RoutedEventHandler Selected
    {
        add => AddHandler(SelectedEvent, value);
        remove => RemoveHandler(SelectedEvent, value);
    }

    /// <summary>Occurs when <see cref="IsSelected"/> becomes false.</summary>
    public event RoutedEventHandler Unselected
    {
        add => AddHandler(UnselectedEvent, value);
        remove => RemoveHandler(UnselectedEvent, value);
    }

    /// <summary>The flags of the synchronisation of the key tip and the content.</summary>
    private enum Bits
    {
        /// <summary>The key tip and the access key in the content are kept the same.</summary>
        AreKeyTipAndContentInSync = 0x01,

        /// <summary>The key tip is the one the content follows.</summary>
        IsKeyTipSyncSource = 0x02,

        /// <summary>The two are being brought into line.</summary>
        SyncingKeyTipAndContent = 0x04,
    }

    /// <summary>Gets or sets a value indicating whether the item is selected.</summary>
    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>Gets a value indicating whether the item is highlighted.</summary>
    public bool IsHighlighted
    {
        get => (bool)GetValue(IsHighlightedProperty);
        internal set => SetValue(IsHighlightedPropertyKey, value);
    }

    /// <summary>Gets a value indicating whether the item is pressed by the left mouse button or the space key.</summary>
    public bool IsPressed
    {
        get => (bool)GetValue(IsPressedProperty);
        private set => SetValue(IsPressedPropertyKey, value);
    }

    /// <summary>Gets the ribbon the item belongs to, which holds the brushes of its states.</summary>
    public Ribbon Ribbon => RibbonControlService.GetRibbon(this);

    /// <summary>Gets or sets the brush of the border while the mouse is over the item.</summary>
    public Brush MouseOverBorderBrush
    {
        get => RibbonControlService.GetMouseOverBorderBrush(this);
        set => RibbonControlService.SetMouseOverBorderBrush(this, value);
    }

    /// <summary>Gets or sets the background while the mouse is over the item.</summary>
    public Brush MouseOverBackground
    {
        get => RibbonControlService.GetMouseOverBackground(this);
        set => RibbonControlService.SetMouseOverBackground(this, value);
    }

    /// <summary>Gets or sets the brush of the border while the item is pressed.</summary>
    public Brush PressedBorderBrush
    {
        get => RibbonControlService.GetPressedBorderBrush(this);
        set => RibbonControlService.SetPressedBorderBrush(this, value);
    }

    /// <summary>Gets or sets the background while the item is pressed.</summary>
    public Brush PressedBackground
    {
        get => RibbonControlService.GetPressedBackground(this);
        set => RibbonControlService.SetPressedBackground(this, value);
    }

    /// <summary>Gets or sets the background while the item is selected.</summary>
    public Brush CheckedBackground
    {
        get => RibbonControlService.GetCheckedBackground(this);
        set => RibbonControlService.SetCheckedBackground(this, value);
    }

    /// <summary>Gets or sets the brush of the border while the item is selected.</summary>
    public Brush CheckedBorderBrush
    {
        get => RibbonControlService.GetCheckedBorderBrush(this);
        set => RibbonControlService.SetCheckedBorderBrush(this, value);
    }

    /// <summary>Gets or sets the title of the tooltip.</summary>
    public string ToolTipTitle
    {
        get => RibbonControlService.GetToolTipTitle(this);
        set => RibbonControlService.SetToolTipTitle(this, value);
    }

    /// <summary>Gets or sets the description in the tooltip.</summary>
    public string ToolTipDescription
    {
        get => RibbonControlService.GetToolTipDescription(this);
        set => RibbonControlService.SetToolTipDescription(this, value);
    }

    /// <summary>Gets or sets the image in the tooltip.</summary>
    public ImageSource ToolTipImageSource
    {
        get => RibbonControlService.GetToolTipImageSource(this);
        set => RibbonControlService.SetToolTipImageSource(this, value);
    }

    /// <summary>Gets or sets the title of the footer of the tooltip.</summary>
    public string ToolTipFooterTitle
    {
        get => RibbonControlService.GetToolTipFooterTitle(this);
        set => RibbonControlService.SetToolTipFooterTitle(this, value);
    }

    /// <summary>Gets or sets the description in the footer of the tooltip.</summary>
    public string ToolTipFooterDescription
    {
        get => RibbonControlService.GetToolTipFooterDescription(this);
        set => RibbonControlService.SetToolTipFooterDescription(this, value);
    }

    /// <summary>Gets or sets the image in the footer of the tooltip.</summary>
    public ImageSource ToolTipFooterImageSource
    {
        get => RibbonControlService.GetToolTipFooterImageSource(this);
        set => RibbonControlService.SetToolTipFooterImageSource(this, value);
    }

    /// <summary>Gets or sets the key tip of the item.</summary>
    public string KeyTip
    {
        get => KeyTipService.GetKeyTip(this);
        set => KeyTipService.SetKeyTip(this, value);
    }

    /// <summary>Gets or sets the category that holds the item.</summary>
    internal RibbonGalleryCategory RibbonGalleryCategory { get; set; }

    /// <summary>Gets the gallery that holds the item.</summary>
    internal RibbonGallery RibbonGallery => RibbonGalleryCategory?.RibbonGallery;

    /// <inheritdoc/>
    bool ISyncKeyTipAndContent.KeepKeyTipAndContentInSync
    {
        get => _bits[(int)Bits.AreKeyTipAndContentInSync];
        set => _bits[(int)Bits.AreKeyTipAndContentInSync] = value;
    }

    /// <inheritdoc/>
    bool ISyncKeyTipAndContent.IsKeyTipSyncSource
    {
        get => _bits[(int)Bits.IsKeyTipSyncSource];
        set => _bits[(int)Bits.IsKeyTipSyncSource] = value;
    }

    /// <inheritdoc/>
    bool ISyncKeyTipAndContent.SyncingKeyTipAndContent
    {
        get => _bits[(int)Bits.SyncingKeyTipAndContent];
        set => _bits[(int)Bits.SyncingKeyTipAndContent] = value;
    }

    /// <summary>Brings the key tip and the access key in the content into line.</summary>
    internal void SyncKeyTipAndContent() => KeyTipAndContentSyncHelper.Sync(this, ContentProperty);

    /// <summary>Raises the <see cref="Selected"/> event, brings the item into view and tells the automation clients.</summary>
    /// <param name="e">The event data.</param>
    protected internal virtual void OnSelected(RoutedEventArgs e)
    {
        RaiseEvent(e);
        _ = Dispatcher.BeginInvoke(
            DispatcherPriority.Normal,
            (DispatcherOperationCallback)(static arg =>
            {
                ((RibbonGalleryItem)arg).BringIntoView();
                return null;
            }),
            this);

        if (UIElementAutomationPeer.CreatePeerForElement(this) is not RibbonGalleryItemAutomationPeer peer)
        {
            return;
        }

        peer.RaiseAutomationIsSelectedChanged(true);
        peer.RaiseAutomationSelectionEvent(AutomationEvents.SelectionItemPatternOnElementSelected);
    }

    /// <summary>Raises the <see cref="Unselected"/> event and tells the automation clients.</summary>
    /// <param name="e">The event data.</param>
    protected internal virtual void OnUnselected(RoutedEventArgs e)
    {
        RaiseEvent(e);
        if (UIElementAutomationPeer.CreatePeerForElement(this) is not RibbonGalleryItemAutomationPeer peer)
        {
            return;
        }

        peer.RaiseAutomationIsSelectedChanged(false);
        peer.RaiseAutomationSelectionEvent(AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection);
    }

    /// <inheritdoc/>
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        // A control that hosts the gallery, such as a combo box, does not want the item to take the focus.
        if (RibbonGallery is { } gallery)
        {
            if (gallery.ShouldGalleryItemsAcquireFocus)
            {
                _ = Focus();
            }

            HighlightViaMouse(gallery, true);
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                IsPressed = true;
            }

            e.Handled = true;
        }

        base.OnMouseLeftButtonDown(e);
    }

    /// <inheritdoc/>
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (IsHighlighted)
        {
            SetSelectedOnInput();
        }

        IsPressed = false;
        e.Handled = true;
        base.OnMouseLeftButtonUp(e);
    }

    /// <inheritdoc/>
    protected override void OnMouseLeave(MouseEventArgs e)
    {
        if (RibbonGallery is { } gallery && gallery.DidMouseMove(e))
        {
            HighlightViaMouse(gallery, false);
            IsPressed = false;
            e.Handled = true;
        }

        base.OnMouseLeave(e);
    }

    /// <inheritdoc/>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (RibbonGallery is { } gallery && gallery.DidMouseMove(e))
        {
            if (gallery.ShouldGalleryItemsAcquireFocus)
            {
                _ = Focus();
            }

            HighlightViaMouse(gallery, true);
            e.Handled = true;
        }

        base.OnMouseMove(e);
    }

    /// <inheritdoc/>
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        IsHighlighted = true;
        e.Handled = true;
        base.OnGotKeyboardFocus(e);
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Space)
        {
            // Alt+Space opens the system menu, which is not for the item to handle.
            if ((Keyboard.Modifiers & ModifierKeys.Alt) != ModifierKeys.Alt && ReferenceEquals(e.OriginalSource, this))
            {
                IsPressed = true;
                e.Handled = true;
            }
        }
        else if (e.Key == Key.Enter && ReferenceEquals(e.OriginalSource, this) && IsHighlighted)
        {
            SetSelectedOnInput();
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    /// <inheritdoc/>
    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.Key == Key.Space && (Keyboard.Modifiers & ModifierKeys.Alt) != ModifierKeys.Alt && ReferenceEquals(e.OriginalSource, this))
        {
            SetSelectedOnInput();
            IsPressed = false;
            e.Handled = true;
        }

        base.OnKeyUp(e);
    }

    /// <inheritdoc/>
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        // The first gallery of a combo box keeps the highlight while the focus moves between its items and the combo box, which restores the focus itself.
        if (ReferenceEquals(e.OriginalSource, this) && RibbonGallery is { ShouldGalleryItemsAcquireFocus: true })
        {
            IsPressed = false;
            IsHighlighted = false;
            e.Handled = true;
        }

        base.OnLostKeyboardFocus(e);
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonGalleryItemAutomationPeer(this);

    /// <summary>Places the key tip of the item in the middle of the item when key tips are about to be shown.</summary>
    /// <param name="e">The placement of the key tip.</param>
    protected virtual void OnActivatingKeyTip(ActivatingKeyTipEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, this))
        {
            return;
        }

        e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter;
        e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipCenterAtTargetCenter;
        e.KeyTipHorizontalOffset = 0;
        e.KeyTipVerticalOffset = 0;
    }

    /// <summary>Selects the item when its key tip is typed.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnKeyTipAccessed(KeyTipAccessedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, this))
        {
            return;
        }

        SetSelectedOnInput();
        e.Handled = true;
    }

    /// <summary>Gives the gallery the selection change of an item.</summary>
    /// <param name="d">The item.</param>
    /// <param name="e">The change.</param>
    private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var galleryItem = (RibbonGalleryItem)d;
        if (galleryItem.RibbonGalleryCategory is not { RibbonGallery: { } gallery } category)
        {
            return;
        }

        // The gallery gets the container and the data it was generated for.
        var item = category.ItemContainerGenerator.ItemFromContainer(galleryItem);
        if (item == DependencyProperty.UnsetValue)
        {
            item = galleryItem;
        }

        gallery.ChangeSelection(item, galleryItem, (bool)e.NewValue);
    }

    /// <summary>Gives the gallery the highlight change of an item.</summary>
    /// <param name="d">The item.</param>
    /// <param name="e">The change.</param>
    private static void OnIsHighlightedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var galleryItem = (RibbonGalleryItem)d;
        if (galleryItem.RibbonGalleryCategory is not { RibbonGallery: { } gallery } category)
        {
            return;
        }

        // The gallery gets the container and the data it was generated for.
        var item = category.ItemContainerGenerator.ItemFromContainer(galleryItem);
        gallery.ChangeHighlight(item, galleryItem, (bool)e.NewValue);
    }

    /// <summary>Brings the key tip into line when it changed.</summary>
    /// <param name="d">The item.</param>
    /// <param name="e">The change.</param>
    private static void OnKeyTipChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => KeyTipAndContentSyncHelper.OnKeyTipChanged((ISyncKeyTipAndContent)d, ContentProperty);

    /// <summary>Takes the key tip from the access key of the content when the content leads.</summary>
    /// <param name="d">The item.</param>
    /// <param name="baseValue">The key tip that was set.</param>
    /// <returns>The key tip.</returns>
    private static object CoerceKeyTip(DependencyObject d, object baseValue) => KeyTipAndContentSyncHelper.CoerceKeyTip((ISyncKeyTipAndContent)d, baseValue, ContentProperty);

    /// <summary>Brings the key tip into line when the content changed.</summary>
    /// <param name="d">The item.</param>
    /// <param name="e">The change.</param>
    private static void OnContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        KeyTipAndContentSyncHelper.OnContentPropertyChanged((ISyncKeyTipAndContent)d, ContentProperty);

    /// <summary>Puts the access key into the content when the key tip leads.</summary>
    /// <param name="d">The item.</param>
    /// <param name="baseValue">The content that was set.</param>
    /// <returns>The content.</returns>
    private static object CoerceContent(DependencyObject d, object baseValue) => KeyTipAndContentSyncHelper.CoerceContentProperty((ISyncKeyTipAndContent)d, baseValue);

    /// <summary>Forwards the activating key tip event to the item it is for.</summary>
    /// <param name="sender">The item.</param>
    /// <param name="e">The event data.</param>
    private static void OnActivatingKeyTipThunk(object sender, ActivatingKeyTipEventArgs e) => ((RibbonGalleryItem)sender).OnActivatingKeyTip(e);

    /// <summary>Forwards the key tip accessed event to the item it is for.</summary>
    /// <param name="sender">The item.</param>
    /// <param name="e">The event data.</param>
    private static void OnKeyTipAccessedThunk(object sender, KeyTipAccessedEventArgs e) => ((RibbonGalleryItem)sender).OnKeyTipAccessed(e);

    /// <summary>Highlights or clears the highlight of the item and tells the gallery that the mouse caused it.</summary>
    /// <param name="gallery">The gallery.</param>
    /// <param name="highlighted">Whether the item is highlighted.</param>
    private void HighlightViaMouse(RibbonGallery gallery, bool highlighted)
    {
        try
        {
            gallery.HasHighlightChangedViaMouse = true;
            IsHighlighted = highlighted;
        }
        finally
        {
            gallery.HasHighlightChangedViaMouse = false;
        }
    }

    /// <summary>Selects the item because of the input of the user and closes the popups the gallery is in.</summary>
    private void SetSelectedOnInput()
    {
        IsSelected = true;
        RaiseEvent(new RibbonDismissPopupEventArgs());
    }
}
