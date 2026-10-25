// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Displays a visual, a data template, or text content.</summary>
[Markup.ContentProperty(nameof(Content))]
public partial class ContentControl : Control, Markup.IAddChild
{
    /// <summary>Identifies the content property.</summary>
    public static readonly DependencyProperty ContentProperty = DependencyProperty.Register(nameof(Content), typeof(object), typeof(ContentControl));

    /// <summary>Identifies the content template property.</summary>
    public static readonly DependencyProperty ContentTemplateProperty = DependencyProperty.Register(nameof(ContentTemplate), typeof(DataTemplate), typeof(ContentControl));

    /// <summary>Identifies the content template selector property.</summary>
    public static readonly DependencyProperty ContentTemplateSelectorProperty = DependencyProperty.Register(
        nameof(ContentTemplateSelector),
        typeof(DataTemplateSelector),
        typeof(ContentControl));

    /// <summary>Identifies the content string format property.</summary>
    public static readonly DependencyProperty ContentStringFormatProperty = DependencyProperty.Register(nameof(ContentStringFormat), typeof(string), typeof(ContentControl));

    /// <summary>Stores the shared marker for disconnected item content.</summary>
    internal static readonly object DisconnectedItem = new DisconnectedItemValue();

    /// <summary>Stores the current content visual.</summary>
    private UIElement? _contentVisual;

    /// <summary>Stores whether content needs to be recreated.</summary>
    private bool _contentDirty = true;

    /// <summary>Stores logical membership and publication authority only after content is used.</summary>
    private ContentState? _contentState;

    /// <summary>Stores whether item preparation owns the current content.</summary>
    private bool _ownsItemContent;

    /// <summary>Stores the last content assigned by item preparation.</summary>
    private object? _preparedItem;

    /// <summary>Stores the template assigned by item preparation.</summary>
    private DataTemplate? _preparedItemTemplate;

    /// <summary>Stores the template selector assigned by item preparation.</summary>
    private DataTemplateSelector? _preparedItemTemplateSelector;

    /// <summary>Stores whether the item generator owns the context.</summary>
    private bool _ownsItemContext;

    /// <summary>Gets or sets the displayed content.</summary>
#nullable disable annotations
    public object Content
#nullable restore annotations
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>Gets or sets the template used to display data content.</summary>
    public DataTemplate? ContentTemplate { get => (DataTemplate?)GetValue(ContentTemplateProperty); set => SetValue(ContentTemplateProperty, value); }

    /// <summary>Gets or sets the selector used when no explicit content template is supplied.</summary>
    public DataTemplateSelector? ContentTemplateSelector { get => (DataTemplateSelector?)GetValue(ContentTemplateSelectorProperty); set => SetValue(ContentTemplateSelectorProperty, value); }

    /// <summary>Gets or sets the composite format used for textual content.</summary>
    public string? ContentStringFormat { get => (string?)GetValue(ContentStringFormatProperty); set => SetValue(ContentStringFormatProperty, value); }

    /// <summary>Gets or sets whether a derived control composes its own content presenter.</summary>
    internal bool UsesComposedContent { get; set; }

    /// <summary>Gets whether the default adapter consumes owner content alignment.</summary>
    internal virtual bool UsesDefaultContentAlignment => true;

    /// <summary>Gets whether this control owns content rather than copying another owner's presentation.</summary>
    internal virtual bool OwnsLogicalContent => true;

    /// <summary>Gets current content for exact built-in logical context capture without an enumerator.</summary>
    internal object? RetainedLogicalContent => OwnsLogicalContent ? Content : null;

    /// <summary>Gets the current presentation authority without allocating unused content state.</summary>
    internal ulong ContentPresentationVersion => _contentState?.PresentationVersion ?? 0;

    /// <summary>Gets whether the current callback still owns the latest actual content write.</summary>
    internal bool IsCurrentContentHook => _contentState is { Active: { HookActive: true } frame } state && state.CurrentRequest == frame.Request;

    /// <summary>Gets whether projection is continuing a certified content write after its public hook.</summary>
    internal bool IsCommittedContentProjection => _contentState is { Active: { ProjectionActive: true } frame } state && state.CurrentRequest == frame.Request;

    /// <summary>Gets the template that actually generated the current retained data visual.</summary>
    internal DataTemplate? AppliedContentTemplate => _contentVisual is FrameworkElement root ? DataTemplate.GetContentTemplate(root) : null;

    /// <summary>Checks whether this content pipeline still retains a generated root.</summary>
    /// <param name="root">The generated root.</param>
    /// <returns>Whether the root is the retained content visual.</returns>
    internal bool RetainsContentVisual(FrameworkElement root) =>
        ReferenceEquals(_contentVisual, root) && ReferenceEquals(root.VisualParent, this);

    /// <summary>Finds a name only in the currently retained visual generated by a data template.</summary>
    /// <param name="template">The data template definition.</param>
    /// <param name="name">The instance name.</param>
    /// <param name="associated">Whether the retained presentation uses this definition.</param>
    /// <returns>The named instance, or null.</returns>
    internal object? FindDataTemplateName(DataTemplate template, string name, out bool associated)
    {
        associated = false;
        if (_contentVisual is not FrameworkElement root || !DataTemplate.OwnsContent(root, template))
        {
            return null;
        }

        associated = true;
        return NameScope.GetNameScope(root)?.FindName(name) ?? root.FindBindingName(name, null);
    }

    /// <summary>Continues presentation only while this request still owns its visual production.</summary>
    /// <param name="version">The captured presentation revision.</param>
    internal virtual void RefreshContentVisual(ulong version)
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            if (IsCommittedContentProjection)
            {
                RefreshCurrentTemplateOwner();
            }
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        if (version == ContentPresentationVersion)
        {
            try
            {
                RefreshDirectContentVisual(version);
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Assigns context owned by the item generator.</summary>
    /// <param name="item">The represented item.</param>
    internal void PrepareItemContext(object? item)
    {
        _ownsItemContext = true;
        DataContext = item;
    }

    /// <summary>Releases context owned by the item generator.</summary>
    internal void ClearItemContext()
    {
        if (!ReferenceEquals(DataContext, DisconnectedItem))
        {
            DataContext = DisconnectedItem;
        }

        _ownsItemContext = false;
    }

    /// <summary>Assigns item content while preserving independent local values.</summary>
    /// <param name="item">The item.</param>
    /// <param name="template">The presentation template.</param>
    /// <param name="templateSelector">The presentation template selector.</param>
    internal void PrepareItemContent(object? item, DataTemplate? template, DataTemplateSelector? templateSelector)
    {
        if ((_ownsItemContent && ReferenceEquals(Content, _preparedItem)) || !HasLocalValue(ContentProperty))
        {
            Content = item;
            _preparedItem = item;
            _ownsItemContent = true;
        }

        if (template is not null)
        {
            ContentTemplate = template;
            _preparedItemTemplate = template;
        }
        else if (_preparedItemTemplate is not null && ReferenceEquals(ContentTemplate, _preparedItemTemplate))
        {
            ContentTemplate = null;
            _preparedItemTemplate = null;
        }

        if (templateSelector is not null)
        {
            ContentTemplateSelector = templateSelector;
            _preparedItemTemplateSelector = templateSelector;
        }
        else if (_preparedItemTemplateSelector is not null && ReferenceEquals(ContentTemplateSelector, _preparedItemTemplateSelector))
        {
            ContentTemplateSelector = null;
            _preparedItemTemplateSelector = null;
        }
    }

    /// <summary>Disconnects content assigned by item preparation.</summary>
    internal void ClearItemContent()
    {
        if (_ownsItemContext)
        {
            ClearItemContext();
        }

        if (!_ownsItemContent || !ReferenceEquals(Content, _preparedItem))
        {
            return;
        }

        Content = DisconnectedItem;
        _preparedItem = DisconnectedItem;
    }

    /// <summary>Creates explicit item template content before replacing committed containers.</summary>
    internal void StageItemVisual()
    {
        if (!_contentDirty || (ContentTemplate is null && ContentTemplateSelector is null) || Template is not null || UsesComposedContent)
        {
            return;
        }

        CreateAndAttachContentVisual(false);
    }

    /// <summary>Measures the displayed content.</summary>
    /// <param name="availableSize">The available space.</param>
    /// <returns>The required size.</returns>
    internal override Size MeasureControlContent(Size availableSize)
    {
        if (Template is not null)
        {
            var version = ContentPresentationVersion;
            RemoveContentVisual();
            if (version != ContentPresentationVersion)
            {
                return default;
            }

            _contentDirty = true;
            return base.MeasureControlContent(availableSize);
        }

        if (_contentDirty)
        {
            CreateAndAttachContentVisual(true);
        }

        var horizontal = Padding.Left + Padding.Right;
        var vertical = Padding.Top + Padding.Bottom;
        _contentVisual?.Measure(new(Math.Max(0, availableSize.Width - horizontal), Math.Max(0, availableSize.Height - vertical)));
        return new((_contentVisual?.DesiredSize.Width ?? 0) + horizontal, (_contentVisual?.DesiredSize.Height ?? 0) + vertical);
    }

    /// <summary>Arranges the displayed content.</summary>
    /// <param name="finalSize">The final size.</param>
    /// <returns>The unchanged allocation.</returns>
    internal override Size ArrangeControlContent(Size finalSize)
    {
        if (Template is not null)
        {
            return base.ArrangeControlContent(finalSize);
        }

        if (UsesDefaultContentAlignment)
        {
            ArrangeDefaultContent(_contentVisual, new(0, 0, finalSize.Width, finalSize.Height));
        }
        else
        {
            ArrangeContentSlot(_contentVisual, new(0, 0, finalSize.Width, finalSize.Height), HorizontalAlignment.Stretch, VerticalAlignment.Stretch);
        }

        return finalSize;
    }

    /// <summary>Invalidates content when its data or template changes.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        var contentChanged = e.Property == ContentTemplateProperty || e.Property == ContentTemplateSelectorProperty || e.Property == ContentStringFormatProperty || e.Property == TemplateProperty ||
            (e.Property == ContentProperty && ReferenceEquals(e.OldValue, e.NewValue));
        if (contentChanged)
        {
            _ = AdvanceContentPresentation();
        }

        var version = ContentPresentationVersion;
        base.OnPropertyChanged(e);
        if (e.Property == ContentTemplateSelectorProperty)
        {
            OnContentTemplateSelectorChanged((DataTemplateSelector?)e.OldValue, (DataTemplateSelector?)e.NewValue);
        }

        InvalidateDefaultContentAlignment(e.Property);
        if (!contentChanged || version != ContentPresentationVersion)
        {
            return;
        }

        RefreshContentVisual(version);
    }

    /// <summary>Continues the direct adapter after independently refreshing a retained control template.</summary>
    /// <param name="version">The captured presentation revision.</param>
    private void RefreshDirectContentVisual(ulong version)
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            RemoveContentVisual();
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        if (version == ContentPresentationVersion)
        {
            _contentDirty = true;
            if (!UsesComposedContent)
            {
                try
                {
                    AttachDirectContent();
                }
                catch (Exception exception)
                {
                    failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
                }
            }
        }

        try
        {
            InvalidateMeasure();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Requests arrangement only when the default content adapter consumes alignment.</summary>
    /// <param name="property">The changed owner property.</param>
    private void InvalidateDefaultContentAlignment(DependencyProperty property)
    {
        if (Template is not null || UsesComposedContent || !UsesDefaultContentAlignment || !IsContentAlignmentProperty(property))
        {
            return;
        }

        InvalidateArrange();
    }

    /// <summary>Attaches direct visual content before resource and binding resolution.</summary>
    private void AttachDirectContent()
    {
        if (Template is not null || ContentTemplate is not null || ContentTemplateSelector is not null || Content is not UIElement visual)
        {
            return;
        }

        if (visual.VisualParent is not null)
        {
            return;
        }

        ValidateChildAttachment(visual);
        _contentVisual = visual;
        _contentDirty = false;
        AttachInitializedContent(visual);
    }

    /// <summary>Completes attachment only after the content owner fields are committed.</summary>
    /// <param name="visual">The committed content visual.</param>
    private void AttachInitializedContent(UIElement visual)
    {
        var notification = CommitChildAttachment(visual, VisualChildren.Count);
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        CaptureInitializationFailure(notification, ref failure);
        if (ReferenceEquals(_contentVisual, visual) && ReferenceEquals(visual.VisualParent, this))
        {
            InitializeSubtreePreservingFailure(visual, ref failure);
        }

        failure?.Throw();
    }

    /// <summary>Admits a factory result only while its content revision still belongs to the same request.</summary>
    /// <param name="removeExisting">Whether the current measured visual must first be retired.</param>
    private void CreateAndAttachContentVisual(bool removeExisting)
    {
        var version = ContentPresentationVersion;
        if (removeExisting)
        {
            RemoveContentVisual();
        }

        if (version != ContentPresentationVersion)
        {
            return;
        }

        var visual = CreateContentVisual(version, out var appliedTemplate, out var obsolete);
        if (version != ContentPresentationVersion || obsolete)
        {
            return;
        }

        if (visual is not null)
        {
            ValidateChildAttachment(visual);
        }

        _contentVisual = visual;
        if (visual is FrameworkElement root && appliedTemplate is not null)
        {
            DataTemplate.AssociateContent(root, this, appliedTemplate);
        }

        _contentDirty = false;
        if (visual is null)
        {
            return;
        }

        AttachInitializedContent(visual);
    }

    /// <summary>Creates the visual representation of content.</summary>
    /// <param name="version">The presentation revision owning this creation attempt.</param>
    /// <param name="appliedTemplate">The definition that generated the returned visual.</param>
    /// <param name="obsolete">Whether the definition changed during construction.</param>
    /// <returns>The generated visual.</returns>
    private UIElement? CreateContentVisual(ulong version, out DataTemplate? appliedTemplate, out bool obsolete)
    {
        appliedTemplate = null;
        obsolete = false;
        var content = Content;
        if (ReferenceEquals(content, DisconnectedItem))
        {
            return null;
        }

        var template = SelectContentTemplate(content);
        if (version != ContentPresentationVersion || !ReferenceEquals(content, Content))
        {
            return null;
        }

        if (template is not null)
        {
            var contentVersion = template.ContentVersion;
            var result = template.CreateContent(content);
            if (contentVersion != template.ContentVersion)
            {
                obsolete = true;
                return null;
            }

            appliedTemplate = template;
            return result;
        }

        return CreateDefaultContentVisual(content);
    }

    /// <summary>Creates built-in visual or textual presentation for content.</summary>
    /// <param name="content">The captured content.</param>
    /// <returns>The built-in visual, or null for absent content.</returns>
    private UIElement? CreateDefaultContentVisual(object? content)
    {
        if (content is UIElement visual)
        {
            return visual;
        }

        if (content is null || ReferenceEquals(content, DisconnectedItem))
        {
            return null;
        }

        var text = ContentStringFormat is { } format
            ? string.Format(Globalization.CultureInfo.CurrentCulture, format, content)
            : content.ToString() ?? string.Empty;
        return new TextBlock { Text = text };
    }

    /// <summary>Selects explicit, user-selected, exact data-key, or portable type-key presentation.</summary>
    /// <param name="content">The content captured before application callbacks.</param>
    /// <returns>The selected template, or null for built-in content presentation.</returns>
    private DataTemplate? SelectContentTemplate(object? content)
    {
        var template = ContentTemplate ?? ContentTemplateSelector?.SelectTemplate(content, this);
        if (template is not null || content is null || content is UIElement)
        {
            return template;
        }

        var dataType = content.GetType();
        return (dataType != typeof(object) ? TryFindResource(new DataTemplateKey(dataType)) as DataTemplate : null)
            ?? TryFindResource(dataType) as DataTemplate;
    }

    /// <summary>Detaches the previous content tree.</summary>
    private void RemoveContentVisual()
    {
        if (_contentVisual is null)
        {
            return;
        }

        var visual = _contentVisual;
        _contentVisual = null;
        if (visual is FrameworkElement root)
        {
            DataTemplate.ReleaseContent(root);
        }

        RemoveChildVisual(visual);
    }

    /// <summary>Represents item content disconnected from its source.</summary>
    private sealed class DisconnectedItemValue
    {
        /// <inheritdoc/>
        public override string ToString() => "{DisconnectedItem}";
    }
}
