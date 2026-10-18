// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Displays a selectable tab header whose content is presented by its tab control.</summary>
public partial class TabItem : HeaderedContentControl
{
    /// <summary>Identifies whether this tab is selected.</summary>
    public static readonly DependencyProperty IsSelectedProperty = Primitives.Selector.IsSelectedProperty.AddOwner(
        typeof(TabItem),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>Identifies the selected content's composite string format.</summary>
    public static readonly DependencyProperty ContentStringFormatProperty = DependencyProperty.Register(
        nameof(ContentStringFormat),
        typeof(string),
        typeof(TabItem));

    /// <summary>Identifies the placement inherited from the owning tab control.</summary>
    public static readonly DependencyProperty TabStripPlacementProperty;

    /// <summary>Authorizes changes to the inherited placement.</summary>
    private static readonly DependencyPropertyKey TabStripPlacementPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(TabStripPlacement),
        typeof(Dock),
        typeof(TabItem),
        new(Dock.Top));

    /// <summary>Stores the last header assigned by item preparation.</summary>
    private object? _preparedHeader;

    /// <summary>Stores whether item preparation owns the header.</summary>
    private bool _ownsHeader;

    /// <summary>Stores the last header template assigned by item preparation.</summary>
    private DataTemplate? _preparedHeaderTemplate;

    /// <summary>Stores the last header template selector assigned by item preparation.</summary>
    private DataTemplateSelector? _preparedHeaderTemplateSelector;

    /// <summary>Initializes static members of the <see cref="TabItem"/> class.</summary>
    static TabItem() => TabStripPlacementProperty = TabStripPlacementPropertyKey.DependencyProperty;

    /// <summary>Initializes a new instance of the <see cref="TabItem"/> class.</summary>
    public TabItem()
    {
        UsesHeaderOnlyPresentation = true;
        HeaderPresentation.Focusable = false;
        ContentPresentation.Visibility = Visibility.Collapsed;
        DataContextChanged += (_, _) => Owner?.RefreshSelectedContent();
    }

    /// <summary>Gets or sets whether this tab is selected.</summary>
    public bool IsSelected { get => (bool)GetValue(IsSelectedProperty)!; set => SetValue(IsSelectedProperty, value); }

    /// <summary>Gets or sets the format applied to textual selected content.</summary>
    public string? ContentStringFormat { get => (string?)GetValue(ContentStringFormatProperty); set => SetValue(ContentStringFormatProperty, value); }

    /// <summary>Gets the placement of the owning tab strip.</summary>
    public Dock TabStripPlacement => (Dock)GetValue(TabStripPlacementProperty)!;

    /// <summary>Gets the owning tab control, including before visual realization.</summary>
    internal TabControl? Owner { get; private set; }

    /// <summary>Assigns the owner and updates inherited placement.</summary>
    /// <param name="owner">The tab control, or null when disconnected.</param>
    internal void SetOwner(TabControl? owner)
    {
        Owner = owner;
        UpdatePlacement();
    }

    /// <summary>Prepares a generated header while retaining independent local values.</summary>
    /// <param name="header">The generated header content.</param>
    /// <param name="template">The generated header template.</param>
    /// <param name="templateSelector">The generated header template selector.</param>
    internal void PrepareTabHeader(object? header, DataTemplate? template, DataTemplateSelector? templateSelector)
    {
        PrepareGeneratedHeader(header);
        PrepareGeneratedHeaderTemplate(template);
        PrepareGeneratedHeaderTemplateSelector(templateSelector);
    }

    /// <summary>Disconnects the header assigned by item preparation.</summary>
    internal void ClearTabHeader()
    {
        if (!_ownsHeader || !ReferenceEquals(Header, _preparedHeader))
        {
            return;
        }

        Header = null;
        _preparedHeader = null;
        _ownsHeader = false;
    }

    /// <summary>Updates the computed tab-strip placement.</summary>
    internal void UpdatePlacement() => SetValue(TabStripPlacementPropertyKey, Owner?.TabStripPlacement ?? Dock.Top);

    /// <summary>Raises the selected routed event.</summary>
    /// <param name="e">The selection event.</param>
    protected virtual void OnSelected(RoutedEventArgs e)
    {
        e.RoutedEvent = Primitives.Selector.SelectedEvent;
        RaiseEvent(e);
    }

    /// <summary>Raises the unselected routed event.</summary>
    /// <param name="e">The selection event.</param>
    protected virtual void OnUnselected(RoutedEventArgs e)
    {
        e.RoutedEvent = Primitives.Selector.UnselectedEvent;
        RaiseEvent(e);
    }

    /// <summary>Refreshes the owner's presentation after content changes.</summary>
    /// <param name="oldContent">The previous content.</param>
    /// <param name="newContent">The new content.</param>
#nullable disable annotations
    protected override void OnContentChanged(object oldContent, object newContent)
#nullable restore annotations
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            base.OnContentChanged(oldContent, newContent);
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            if (IsCurrentContentHook)
            {
                Owner?.RefreshSelectedContent();
            }
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Refreshes the owner's presentation after a content template changes.</summary>
    /// <param name="oldContentTemplate">The previous template.</param>
    /// <param name="newContentTemplate">The new template.</param>
    protected virtual void OnContentTemplateChanged(DataTemplate? oldContentTemplate, DataTemplate? newContentTemplate) => Owner?.RefreshSelectedContent();

    /// <summary>Refreshes the owner's presentation after a content selector changes.</summary>
    /// <param name="oldContentTemplateSelector">The previous selector.</param>
    /// <param name="newContentTemplateSelector">The new selector.</param>
    protected override void OnContentTemplateSelectorChanged(DataTemplateSelector? oldContentTemplateSelector, DataTemplateSelector? newContentTemplateSelector) => Owner?.RefreshSelectedContent();

    /// <summary>Measures only the header in the default presentation.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The header's desired size.</returns>
    protected override Size MeasureCore(Size availableSize)
    {
        if (Template is not null)
        {
            return base.MeasureCore(availableSize);
        }

        RefreshPresentation();
        HeaderPresentation.Measure(new(
            Math.Max(0, availableSize.Width - Padding.Left - Padding.Right),
            Math.Max(0, availableSize.Height - Padding.Top - Padding.Bottom)));
        return new(
            HeaderPresentation.DesiredSize.Width + Padding.Left + Padding.Right,
            HeaderPresentation.DesiredSize.Height + Padding.Top + Padding.Bottom);
    }

    /// <summary>Arranges only the header in the default presentation.</summary>
    /// <param name="finalSize">The assigned size.</param>
    protected override void ArrangeCore(Size finalSize)
    {
        if (Template is not null)
        {
            base.ArrangeCore(finalSize);
            return;
        }

        HeaderPresentation.Arrange(new(
            Padding.Left,
            Padding.Top,
            Math.Max(0, finalSize.Width - Padding.Left - Padding.Right),
            Math.Max(0, finalSize.Height - Padding.Top - Padding.Bottom)));
    }

    /// <summary>Draws the selected tab's default underline.</summary>
    /// <param name="drawingContext">The retained drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (!IsSelected || Template is not null)
        {
            return;
        }

        const double IndicatorThickness = 2;
        drawingContext.DrawRectangle(Foreground, null, new(
            0,
            Math.Max(0, RenderSize.Height - IndicatorThickness),
            RenderSize.Width,
            Math.Min(IndicatorThickness, RenderSize.Height)));
    }

    /// <summary>Synchronizes selection and selected-content properties with the owner.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == IsSelectedProperty)
        {
            Owner?.HandleTabSelection(this);
            RaiseSelectionTransition((bool)e.NewValue!);
        }
        else
        {
            UpdateContentProperty(e);
        }
    }

    /// <summary>Selects the tab on a pointer press.</summary>
    /// <param name="position">The element-local position.</param>
    protected override void OnPointerPressed(Point position)
    {
        base.OnPointerPressed(position);
        if (!IsEnabled || Owner?.IsEnabled == false)
        {
            return;
        }

        SetCurrentValue(IsSelectedProperty, true);
    }

    /// <summary>Selects the header when it receives keyboard focus.</summary>
    /// <param name="e">The focus event.</param>
    protected override void OnGotKeyboardFocus(RoutedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        if (!IsKeyboardFocused || !IsEnabled || Owner?.IsEnabled != true)
        {
            return;
        }

        SetCurrentValue(IsSelectedProperty, true);
    }

    /// <summary>Allows the focused header to be selected using activation keys.</summary>
    /// <param name="e">The keyboard event.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !IsEnabled || Owner?.IsEnabled == false || e.Key is not (Input.Key.Space or Input.Key.Return))
        {
            return;
        }

        SetCurrentValue(IsSelectedProperty, true);
        e.Handled = true;
    }

    /// <summary>Assigns generated header data without replacing independent local content.</summary>
    /// <param name="header">The generated header.</param>
    private void PrepareGeneratedHeader(object? header)
    {
        if (!_ownsHeader && HasLocalValue(HeaderProperty))
        {
            return;
        }

        if (_ownsHeader && !ReferenceEquals(Header, _preparedHeader))
        {
            return;
        }

        Header = header;
        _preparedHeader = header;
        _ownsHeader = true;
    }

    /// <summary>Assigns or clears the generator-owned explicit header template.</summary>
    /// <param name="template">The generated header template.</param>
    private void PrepareGeneratedHeaderTemplate(DataTemplate? template)
    {
        if (template is not null && (!HasLocalValue(HeaderTemplateProperty) || ReferenceEquals(HeaderTemplate, _preparedHeaderTemplate)))
        {
            HeaderTemplate = template;
            _preparedHeaderTemplate = template;
        }
        else if (template is null && _preparedHeaderTemplate is not null && ReferenceEquals(HeaderTemplate, _preparedHeaderTemplate))
        {
            HeaderTemplate = null;
            _preparedHeaderTemplate = null;
        }
    }

    /// <summary>Assigns or clears the generator-owned header template selector.</summary>
    /// <param name="templateSelector">The generated header selector.</param>
    private void PrepareGeneratedHeaderTemplateSelector(DataTemplateSelector? templateSelector)
    {
        if (templateSelector is not null && (!HasLocalValue(HeaderTemplateSelectorProperty) || ReferenceEquals(HeaderTemplateSelector, _preparedHeaderTemplateSelector)))
        {
            HeaderTemplateSelector = templateSelector;
            _preparedHeaderTemplateSelector = templateSelector;
        }
        else if (templateSelector is null && _preparedHeaderTemplateSelector is not null && ReferenceEquals(HeaderTemplateSelector, _preparedHeaderTemplateSelector))
        {
            HeaderTemplateSelector = null;
            _preparedHeaderTemplateSelector = null;
        }
    }

    /// <summary>Updates selected content and inherited appearance after property changes.</summary>
    /// <param name="args">The property change.</param>
    private void UpdateContentProperty(DependencyPropertyChangedEventArgs args)
    {
        if (args.Property == ContentTemplateProperty)
        {
            OnContentTemplateChanged((DataTemplate?)args.OldValue, (DataTemplate?)args.NewValue);
        }
        else if (args.Property == ContentStringFormatProperty)
        {
            Owner?.RefreshSelectedContent();
        }
        else if (args.Property == ForegroundProperty || args.Property == FontSizeProperty)
        {
            RefreshPresentation();
            Owner?.RefreshSelectedContent();
        }
    }

    /// <summary>Raises the routed event for a committed selection transition.</summary>
    /// <param name="selected">Whether the tab was selected.</param>
    private void RaiseSelectionTransition(bool selected)
    {
        var selectionEvent = new RoutedEventArgs { Source = this };
        if (selected)
        {
            OnSelected(selectionEvent);
        }
        else
        {
            OnUnselected(selectionEvent);
        }
    }
}
