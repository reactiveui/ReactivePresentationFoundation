// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Displays a separately templated header above retained eager item containers.</summary>
public class HeaderedItemsControl : ItemsControl
{
    /// <summary>Identifies the header content.</summary>
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(nameof(Header), typeof(object), typeof(HeaderedItemsControl));

    /// <summary>Identifies the header template.</summary>
    public static readonly DependencyProperty HeaderTemplateProperty = DependencyProperty.Register(nameof(HeaderTemplate), typeof(DataTemplate), typeof(HeaderedItemsControl));

    /// <summary>Identifies the header template selector.</summary>
    public static readonly DependencyProperty HeaderTemplateSelectorProperty = DependencyProperty.Register(
        nameof(HeaderTemplateSelector),
        typeof(DataTemplateSelector),
        typeof(HeaderedItemsControl));

    /// <summary>Identifies the header's composite string format.</summary>
    public static readonly DependencyProperty HeaderStringFormatProperty = DependencyProperty.Register(nameof(HeaderStringFormat), typeof(string), typeof(HeaderedItemsControl));

    /// <summary>Identifies whether header content is supplied.</summary>
    public static readonly DependencyProperty HasHeaderProperty;

    /// <summary>Authorizes changes to the derived header state.</summary>
    private static readonly DependencyPropertyKey HasHeaderPropertyKey = DependencyProperty.RegisterReadOnly(nameof(HasHeader), typeof(bool), typeof(HeaderedItemsControl), new(false));

    /// <summary>Stores the default header presentation.</summary>
    private readonly ContentPresenter _headerPresentation = new();

    /// <summary>Fences header presentation when owner properties change during callbacks.</summary>
    private ulong _headerPresentationVersion;

    /// <summary>Initializes static members of the <see cref="HeaderedItemsControl"/> class.</summary>
    static HeaderedItemsControl() => HasHeaderProperty = HasHeaderPropertyKey.DependencyProperty;

    /// <summary>Initializes a new instance of the <see cref="HeaderedItemsControl"/> class.</summary>
    public HeaderedItemsControl()
    {
        AddChildVisual(_headerPresentation);
        ObserveHeaderResources();
    }

    /// <summary>Gets or sets the data displayed as the header.</summary>
    public object? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }

    /// <summary>Gets or sets the explicit template used to display the header.</summary>
    public DataTemplate? HeaderTemplate { get => (DataTemplate?)GetValue(HeaderTemplateProperty); set => SetValue(HeaderTemplateProperty, value); }

    /// <summary>Gets or sets the selector used when no explicit header template is supplied.</summary>
    public DataTemplateSelector? HeaderTemplateSelector { get => (DataTemplateSelector?)GetValue(HeaderTemplateSelectorProperty); set => SetValue(HeaderTemplateSelectorProperty, value); }

    /// <summary>Gets or sets the composite format applied to textual header data.</summary>
    public string? HeaderStringFormat { get => (string?)GetValue(HeaderStringFormatProperty); set => SetValue(HeaderStringFormatProperty, value); }

    /// <summary>Gets whether non-null header content is supplied.</summary>
    public bool HasHeader => (bool)GetValue(HasHeaderProperty)!;

    /// <summary>Gets whether default item visuals participate in inline header layout.</summary>
    internal virtual bool PresentsItemsInline => true;

    /// <inheritdoc/>
    internal override bool UsesBaseItemPresentationTree => false;

    /// <inheritdoc/>
    internal override bool RestoresDefaultItemPresentation => PresentsItemsInline;

    /// <summary>Gets the actual default header visual for framework control composition.</summary>
    internal FrameworkElement HeaderPresentation => _headerPresentation;

    /// <summary>Measures the default header and items, or an explicit control template.</summary>
    /// <param name="availableSize">The available extent.</param>
    /// <returns>The required extent.</returns>
    internal override Size MeasureControlContent(Size availableSize)
    {
        if (Template is not null)
        {
            _ = ApplyTemplate();
            TemplateRoot?.Measure(availableSize);
            return TemplateRoot?.DesiredSize ?? new();
        }

        _headerPresentation.Measure(availableSize);
        var items = MeasureItemPresentation(new(availableSize.Width, Math.Max(0, availableSize.Height - _headerPresentation.DesiredSize.Height)));
        return new(Math.Max(_headerPresentation.DesiredSize.Width, items.Width), _headerPresentation.DesiredSize.Height + items.Height);
    }

    /// <summary>Arranges retained items below the header, or arranges an explicit template.</summary>
    /// <param name="finalSize">The assigned extent.</param>
    /// <returns>The assigned control extent.</returns>
    internal override Size ArrangeControlContent(Size finalSize)
    {
        if (Template is not null)
        {
            TemplateRoot?.Arrange(new(0, 0, finalSize.Width, finalSize.Height));
            return finalSize;
        }

        var headerHeight = Math.Min(finalSize.Height, _headerPresentation.DesiredSize.Height);
        _headerPresentation.Arrange(new(0, 0, finalSize.Width, headerHeight));
        ItemPresentation.Arrange(new(0, headerHeight, finalSize.Width, Math.Max(0, finalSize.Height - headerHeight)));
        return finalSize;
    }

    /// <summary>Forwards legacy measurement through the inherited canonical callback.</summary>
    /// <param name="availableSize">The available extent.</param>
    /// <returns>The canonical callback's requested extent.</returns>
    [SuppressMessage("Style", "SST1181", Justification = "Preserves the existing HeaderedItemsControl legacy Core slot while routing inherited canonical callbacks.")]
    protected override Size MeasureCore(Size availableSize) => base.MeasureCore(availableSize);

    /// <summary>Forwards legacy arrangement through the inherited canonical callback.</summary>
    /// <param name="finalSize">The assigned extent.</param>
    [SuppressMessage("Style", "SST1181", Justification = "Preserves the existing HeaderedItemsControl legacy Core slot while routing inherited canonical callbacks.")]
    protected override void ArrangeCore(Size finalSize) => base.ArrangeCore(finalSize);

    /// <summary>Refreshes the header presentation after its data changes.</summary>
    /// <param name="oldHeader">The previous header data.</param>
    /// <param name="newHeader">The new header data.</param>
    protected virtual void OnHeaderChanged(object? oldHeader, object? newHeader) => UpdateHeaderPresentation();

    /// <summary>Refreshes the header presentation after its explicit template changes.</summary>
    /// <param name="oldHeaderTemplate">The previous template.</param>
    /// <param name="newHeaderTemplate">The new template.</param>
    protected virtual void OnHeaderTemplateChanged(DataTemplate? oldHeaderTemplate, DataTemplate? newHeaderTemplate) => UpdateHeaderPresentation();

    /// <summary>Refreshes the header presentation after its template selector changes.</summary>
    /// <param name="oldHeaderTemplateSelector">The previous selector.</param>
    /// <param name="newHeaderTemplateSelector">The new selector.</param>
    protected virtual void OnHeaderTemplateSelectorChanged(DataTemplateSelector? oldHeaderTemplateSelector, DataTemplateSelector? newHeaderTemplateSelector) => UpdateHeaderPresentation();

    /// <summary>Refreshes the header presentation after its composite format changes.</summary>
    /// <param name="oldHeaderStringFormat">The previous format.</param>
    /// <param name="newHeaderStringFormat">The new format.</param>
    protected virtual void OnHeaderStringFormatChanged(string? oldHeaderStringFormat, string? newHeaderStringFormat) => UpdateHeaderPresentation();

    /// <inheritdoc/>
    protected override object? BeginPropertyChange(DependencyPropertyChangedEventArgs args)
    {
        if (args.Property == HeaderProperty || args.Property == HeaderTemplateProperty || args.Property == HeaderTemplateSelectorProperty ||
            args.Property == HeaderStringFormatProperty || args.Property == TemplateProperty)
        {
            _headerPresentationVersion = unchecked(_headerPresentationVersion + 1);
        }

        return base.BeginPropertyChange(args);
    }

    /// <summary>Resolves implicit header templates against the current visual ancestry.</summary>
    protected override void OnVisualParentChanged()
    {
        _headerPresentationVersion = unchecked(_headerPresentationVersion + 1);
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            base.OnVisualParentChanged();
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            UpdateHeaderPresentation();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Publishes derived header state and updates genuine visual ownership.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == HeaderProperty)
        {
            SetValue(HasHeaderPropertyKey, Header is not null);
            OnHeaderChanged(e.OldValue, e.NewValue);
        }
        else if (e.Property == HeaderTemplateProperty)
        {
            OnHeaderTemplateChanged((DataTemplate?)e.OldValue, (DataTemplate?)e.NewValue);
        }
        else if (e.Property == HeaderTemplateSelectorProperty)
        {
            OnHeaderTemplateSelectorChanged((DataTemplateSelector?)e.OldValue, (DataTemplateSelector?)e.NewValue);
        }
        else if (e.Property == HeaderStringFormatProperty)
        {
            OnHeaderStringFormatChanged((string?)e.OldValue, (string?)e.NewValue);
        }
        else if (e.Property == TemplateProperty)
        {
            UpdatePresentationTree();
        }
    }

    /// <summary>Formats plain data before checking whether user formatting reentered the owner.</summary>
    /// <param name="header">The captured header data.</param>
    /// <param name="template">The captured selected template.</param>
    /// <param name="format">The captured composite format.</param>
    /// <returns>The actual formatted data or original header.</returns>
    private static object FormatHeader(object header, DataTemplate? template, string? format) =>
        template is null && header is not UIElement && format is not null
            ? string.Format(Globalization.CultureInfo.CurrentCulture, format, header)
            : header;

    /// <summary>Selects a real template or formats plain header data.</summary>
    private void UpdateHeaderPresentation()
    {
        VerifyAccess();
        var version = _headerPresentationVersion;
        var header = Header;
        var ownerTemplate = Template;
        var headerTemplate = HeaderTemplate;
        var selector = HeaderTemplateSelector;
        var format = HeaderStringFormat;
        if (version != _headerPresentationVersion)
        {
            return;
        }

        if (ownerTemplate is not null || header is null)
        {
            ClearHeaderPresentation(version);
            return;
        }

        var template = headerTemplate ?? selector?.SelectTemplate(header, this);
        if (version != _headerPresentationVersion)
        {
            return;
        }

        if (template is null && header is not UIElement)
        {
            template = TryFindResource(header.GetType()) as DataTemplate;
        }

        if (version != _headerPresentationVersion)
        {
            return;
        }

        PublishHeaderContent(header, template, format, version);
    }

    /// <summary>Publishes selected header content only while formatting and presentation callbacks preserve its owner revision.</summary>
    /// <param name="header">The captured non-null header data.</param>
    /// <param name="template">The selected data template.</param>
    /// <param name="format">The captured composite format.</param>
    /// <param name="version">The captured owner revision.</param>
    private void PublishHeaderContent(object header, DataTemplate? template, string? format, ulong version)
    {
        var content = FormatHeader(header, template, format);
        if (version != _headerPresentationVersion)
        {
            return;
        }

        _headerPresentation.ContentTemplate = template;
        if (version != _headerPresentationVersion)
        {
            return;
        }

        _headerPresentation.Content = content;
    }

    /// <summary>Clears retired content without overwriting a nested current presentation.</summary>
    /// <param name="version">The owner revision before clearing.</param>
    private void ClearHeaderPresentation(ulong version)
    {
        _headerPresentation.Content = null;
        if (version != _headerPresentationVersion)
        {
            return;
        }

        _headerPresentation.ContentTemplate = null;
    }

    /// <summary>Exchanges default hosts with an explicit template without discarding item containers.</summary>
    private void UpdatePresentationTree()
    {
        VerifyAccess();
        var version = _headerPresentationVersion;
        var template = Template;
        if (version != _headerPresentationVersion)
        {
            return;
        }

        if (template is not null)
        {
            RetireDefaultHosts(version);
            return;
        }

        if (PresentsItemsInline)
        {
            AttachDefaultHost(ItemPresentation);
        }

        if (version != _headerPresentationVersion)
        {
            return;
        }

        AttachDefaultHost(_headerPresentation);
        if (version != _headerPresentationVersion)
        {
            return;
        }

        UpdateHeaderPresentation();
    }

    /// <summary>Completes both host releases after callback failures while respecting nested replacements.</summary>
    /// <param name="version">The current presentation request revision.</param>
    private void RetireDefaultHosts(ulong version)
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        DetachDefaultHost(_headerPresentation, ref failure);
        if (version == _headerPresentationVersion)
        {
            DetachDefaultHost(ItemPresentation, ref failure);
        }

        if (version == _headerPresentationVersion)
        {
            try
            {
                UpdateHeaderPresentation();
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Attempts one real host release without replacing an earlier callback failure.</summary>
    /// <param name="host">The actual retained default host.</param>
    /// <param name="failure">The first release failure.</param>
    private void DetachDefaultHost(FrameworkElement host, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            RemoveChildVisual(host);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Restores a retained default host only when it is not already attached.</summary>
    /// <param name="host">The actual retained host.</param>
    private void AttachDefaultHost(FrameworkElement host)
    {
        if (ReferenceEquals(host.VisualParent, this))
        {
            return;
        }

        AddChildVisual(host);
    }

    /// <summary>Refreshes implicit header resources without a static event retaining the control.</summary>
    private void ObserveHeaderResources()
    {
        var weak = new WeakReference<HeaderedItemsControl>(this);
        EventHandler? changed = null;
        changed = (_, _) =>
        {
            if (!weak.TryGetTarget(out var owner))
            {
                ResourceDictionary.Changed -= changed;
                return;
            }

            if (!owner.CheckAccess() || owner.Header is null || owner.Header is UIElement || owner.HeaderTemplate is not null)
            {
                return;
            }

            owner._headerPresentationVersion = unchecked(owner._headerPresentationVersion + 1);
            owner.UpdateHeaderPresentation();
        };
        ResourceDictionary.Changed += changed;
    }
}
