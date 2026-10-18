// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Displays independently templated header and content.</summary>
public class HeaderedContentControl : ContentControl
{
    /// <summary>Identifies the header content.</summary>
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(nameof(Header), typeof(object), typeof(HeaderedContentControl));

    /// <summary>Identifies the header template.</summary>
    public static readonly DependencyProperty HeaderTemplateProperty = DependencyProperty.Register(nameof(HeaderTemplate), typeof(DataTemplate), typeof(HeaderedContentControl));

    /// <summary>Identifies the header template selector.</summary>
    public static readonly DependencyProperty HeaderTemplateSelectorProperty = DependencyProperty.Register(
        nameof(HeaderTemplateSelector),
        typeof(DataTemplateSelector),
        typeof(HeaderedContentControl));

    /// <summary>Identifies the header's composite string format.</summary>
    public static readonly DependencyProperty HeaderStringFormatProperty = DependencyProperty.Register(nameof(HeaderStringFormat), typeof(string), typeof(HeaderedContentControl));

    /// <summary>Identifies whether header content is present.</summary>
    public static readonly DependencyProperty HasHeaderProperty;

    /// <summary>Authorizes changes to the computed header state.</summary>
    private static readonly DependencyPropertyKey HasHeaderPropertyKey = DependencyProperty.RegisterReadOnly(nameof(HasHeader), typeof(bool), typeof(HeaderedContentControl), new(false));

    /// <summary>Stores the header presentation tree.</summary>
    private readonly ContentPresenter _headerPresentation = new();

    /// <summary>Stores the content presentation tree.</summary>
    private readonly ContentPresenter _contentPresentation = new();

    /// <summary>Initializes static members of the <see cref="HeaderedContentControl"/> class.</summary>
    static HeaderedContentControl() => HasHeaderProperty = HasHeaderPropertyKey.DependencyProperty;

    /// <summary>Initializes a new instance of the <see cref="HeaderedContentControl"/> class.</summary>
    public HeaderedContentControl()
    {
        UsesComposedContent = true;
        AddChildVisual(_headerPresentation);
        AddChildVisual(_contentPresentation);
    }

    /// <summary>Gets or sets the data displayed as the header.</summary>
    public object? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }

    /// <summary>Gets or sets the template used to display the header.</summary>
    public DataTemplate? HeaderTemplate { get => (DataTemplate?)GetValue(HeaderTemplateProperty); set => SetValue(HeaderTemplateProperty, value); }

    /// <summary>Gets or sets the selector used when no explicit header template is supplied.</summary>
    public DataTemplateSelector? HeaderTemplateSelector { get => (DataTemplateSelector?)GetValue(HeaderTemplateSelectorProperty); set => SetValue(HeaderTemplateSelectorProperty, value); }

    /// <summary>Gets or sets the composite format applied to textual header data.</summary>
    public string? HeaderStringFormat { get => (string?)GetValue(HeaderStringFormatProperty); set => SetValue(HeaderStringFormatProperty, value); }

    /// <summary>Gets whether non-null header content is supplied.</summary>
    public bool HasHeader => (bool)GetValue(HasHeaderProperty)!;

    /// <summary>Gets or sets whether a derived control presents content in a separate owner.</summary>
    internal bool UsesHeaderOnlyPresentation { get; set; }

    /// <summary>Gets the default header presentation host.</summary>
    internal ContentControl HeaderPresentation => _headerPresentation;

    /// <summary>Gets the default content presentation host.</summary>
    internal ContentControl ContentPresentation => _contentPresentation;

    /// <summary>Copies certified content after logical ownership, independently of public observer failures.</summary>
    /// <param name="version">The current outer presentation request.</param>
    internal override void RefreshContentVisual(ulong version)
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        if (IsCommittedContentProjection)
        {
            try
            {
                _contentPresentation.ContentTemplate = ContentTemplate;
            }
            catch (Exception exception)
            {
                failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }

            CopyContentTemplateSelector(version, ref failure);

            if (version == ContentPresentationVersion)
            {
                try
                {
                    _contentPresentation.Content = UsesHeaderOnlyPresentation ? null : Content;
                }
                catch (Exception exception)
                {
                    failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
                }
            }
        }

        if (version == ContentPresentationVersion)
        {
            try
            {
                base.RefreshContentVisual(version);
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Refreshes appearance before measuring the composed presentation.</summary>
    internal void RefreshPresentation()
    {
        _headerPresentation.FontSize = FontSize;
        _headerPresentation.Foreground = Foreground;
        _contentPresentation.FontSize = FontSize;
        _contentPresentation.Foreground = Foreground;
        _contentPresentation.Padding = Padding;
        RefreshContentAlignment();
    }

    /// <summary>Measures current header and content when canonical callbacks request default work.</summary>
    /// <param name="availableSize">The available space.</param>
    /// <returns>The required size.</returns>
    internal override Size MeasureControlContent(Size availableSize)
    {
        if (Template is not null)
        {
            return base.MeasureControlContent(availableSize);
        }

        RefreshPresentation();
        _headerPresentation.Measure(availableSize);
        _contentPresentation.Measure(new(availableSize.Width, Math.Max(0, availableSize.Height - _headerPresentation.DesiredSize.Height)));
        return new(Math.Max(_headerPresentation.DesiredSize.Width, _contentPresentation.DesiredSize.Width), _headerPresentation.DesiredSize.Height + _contentPresentation.DesiredSize.Height);
    }

    /// <summary>Arranges current header and content when canonical callbacks request default work.</summary>
    /// <param name="finalSize">The assigned space.</param>
    /// <returns>The unchanged allocation.</returns>
    internal override Size ArrangeControlContent(Size finalSize)
    {
        if (Template is not null)
        {
            return base.ArrangeControlContent(finalSize);
        }

        var headerHeight = Math.Min(finalSize.Height, _headerPresentation.DesiredSize.Height);
        _headerPresentation.Arrange(new(0, 0, finalSize.Width, headerHeight));
        _contentPresentation.Arrange(new(0, headerHeight, finalSize.Width, Math.Max(0, finalSize.Height - headerHeight)));
        return finalSize;
    }

    /// <summary>Preserves the legacy extension point while routing through inherited canonical callbacks.</summary>
    /// <param name="availableSize">The available space.</param>
    /// <returns>The required size.</returns>
    [SuppressMessage("Style", "SST1181", Justification = "Preserves the existing HeaderedContentControl legacy Core slot while routing inherited canonical callbacks.")]
    protected override Size MeasureCore(Size availableSize) => base.MeasureCore(availableSize);

    /// <summary>Preserves the legacy extension point while routing through inherited canonical callbacks.</summary>
    /// <param name="finalSize">The assigned space.</param>
    [SuppressMessage("Style", "SST1181", Justification = "Preserves the existing HeaderedContentControl legacy Core slot while routing inherited canonical callbacks.")]
    protected override void ArrangeCore(Size finalSize) => base.ArrangeCore(finalSize);

    /// <summary>Updates the header presenter after header data changes.</summary>
    /// <param name="oldHeader">The previous data.</param>
    /// <param name="newHeader">The new data.</param>
    protected virtual void OnHeaderChanged(object? oldHeader, object? newHeader) => UpdateHeaderPresentation();

    /// <summary>Updates header presentation after its template changes.</summary>
    /// <param name="oldHeaderTemplate">The previous template.</param>
    /// <param name="newHeaderTemplate">The new template.</param>
    protected virtual void OnHeaderTemplateChanged(DataTemplate? oldHeaderTemplate, DataTemplate? newHeaderTemplate) => UpdateHeaderPresentation();

    /// <summary>Updates header presentation after its selector changes.</summary>
    /// <param name="oldHeaderTemplateSelector">The previous selector.</param>
    /// <param name="newHeaderTemplateSelector">The new selector.</param>
    protected virtual void OnHeaderTemplateSelectorChanged(DataTemplateSelector? oldHeaderTemplateSelector, DataTemplateSelector? newHeaderTemplateSelector) => UpdateHeaderPresentation();

    /// <summary>Updates textual header presentation after its format changes.</summary>
    /// <param name="oldHeaderStringFormat">The previous format.</param>
    /// <param name="newHeaderStringFormat">The new format.</param>
    protected virtual void OnHeaderStringFormatChanged(string? oldHeaderStringFormat, string? newHeaderStringFormat) => UpdateHeaderPresentation();

    /// <summary>Updates the composed presenters and invokes header change callbacks.</summary>
    /// <param name="e">The dependency-property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (IsContentAlignmentProperty(e.Property))
        {
            RefreshContentAlignment();
        }

        if (e.Property == HeaderProperty)
        {
            SetDerivedReadOnlyBoolean(HasHeaderPropertyKey, static owner => owner.ReadStoredEffectiveValue(HeaderProperty, null) is not null);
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
        else if (IsContentPresentationChange(e))
        {
            _contentPresentation.ContentTemplate = ContentTemplate;
            _contentPresentation.ContentTemplateSelector = ContentTemplateSelector;
            _contentPresentation.Content = UsesHeaderOnlyPresentation ? null : Content;
        }
        else if (e.Property == TemplateProperty)
        {
            UpdatePresentationTree();
        }
    }

    /// <summary>Preserves ordinary template and synthetic subproperty copies independently of certified content writes.</summary>
    /// <param name="args">The original property transition.</param>
    /// <returns>Whether the ordinary composed content route applies.</returns>
    private static bool IsContentPresentationChange(DependencyPropertyChangedEventArgs args) =>
        args.Property == ContentTemplateProperty || args.Property == ContentTemplateSelectorProperty ||
        (args.Property == ContentProperty && ReferenceEquals(args.OldValue, args.NewValue));

    /// <summary>Copies the selector only while the outer content request remains current.</summary>
    /// <param name="version">The captured presentation revision.</param>
    /// <param name="failure">The first failure retained by the caller.</param>
    private void CopyContentTemplateSelector(ulong version, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (version != ContentPresentationVersion)
        {
            return;
        }

        try
        {
            _contentPresentation.ContentTemplateSelector = ContentTemplateSelector;
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Updates the nested content slot without redundant enum assignments.</summary>
    private void RefreshContentAlignment()
    {
        var horizontal = HorizontalContentAlignment;
        if (_contentPresentation.HorizontalContentAlignment != horizontal)
        {
            _contentPresentation.HorizontalContentAlignment = horizontal;
        }

        var vertical = VerticalContentAlignment;
        if (_contentPresentation.VerticalContentAlignment == vertical)
        {
            return;
        }

        _contentPresentation.VerticalContentAlignment = vertical;
    }

    /// <summary>Chooses and formats the header presentation.</summary>
    private void UpdateHeaderPresentation()
    {
        var template = HeaderTemplate ?? HeaderTemplateSelector?.SelectTemplate(Header, this);
        _headerPresentation.ContentTemplate = template;
        _headerPresentation.Content = template is null && Header is not UIElement && HeaderStringFormat is not null
            ? string.Format(Globalization.CultureInfo.CurrentCulture, HeaderStringFormat, Header)
            : Header;
    }

    /// <summary>Replaces default presentation with an explicitly supplied control template.</summary>
    private void UpdatePresentationTree()
    {
        if (Template is not null)
        {
            RemoveChildVisual(_headerPresentation);
            RemoveChildVisual(_contentPresentation);
            _headerPresentation.Content = null;
            _contentPresentation.Content = null;
            return;
        }

        AddChildVisual(_headerPresentation);
        AddChildVisual(_contentPresentation);
        UpdateHeaderPresentation();
        _contentPresentation.ContentTemplate = ContentTemplate;
        _contentPresentation.ContentTemplateSelector = ContentTemplateSelector;
        _contentPresentation.Content = UsesHeaderOnlyPresentation ? null : Content;
    }
}
