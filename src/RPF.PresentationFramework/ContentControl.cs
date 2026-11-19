// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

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

    /// <summary>Rejects recursive construction of the same content presentation request.</summary>
    private ulong? _contentFactoryVersion;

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
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataTemplateSelector? ContentTemplateSelector { get => (DataTemplateSelector?)GetValue(ContentTemplateSelectorProperty); set => SetValue(ContentTemplateSelectorProperty, value); }

    /// <summary>Gets or sets the composite format used for textual content.</summary>
    public string? ContentStringFormat { get => (string?)GetValue(ContentStringFormatProperty); set => SetValue(ContentStringFormatProperty, value); }

    /// <summary>Gets or sets whether a derived control composes its own content presenter.</summary>
    internal bool UsesComposedContent { get; set; }

    /// <summary>Gets whether the default adapter consumes owner content alignment.</summary>
    internal virtual bool UsesDefaultContentAlignment => true;

    /// <summary>Gets whether this control owns content rather than copying another owner's presentation.</summary>
    internal virtual bool OwnsLogicalContent => true;

    /// <summary>Gets whether data presentation establishes its own context from content.</summary>
    internal virtual bool UsesContentDataContext => false;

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

    /// <summary>Gets whether a generated content presenter has its built-in presentation available.</summary>
    private bool HasCurrentGeneratedDefaultTemplate =>
        _ownsItemContext && UsesContentDataContext && !_contentDirty && Template is null &&
        ContentTemplate is null && ContentTemplateSelector is null && AppliedContentTemplate is null;

    /// <summary>Checks whether this content pipeline still retains a generated root.</summary>
    /// <param name="root">The generated root.</param>
    /// <returns>Whether the root is the retained content visual.</returns>
    internal bool RetainsContentVisual(FrameworkElement root) =>
        ReferenceEquals(_contentVisual, root) && ReferenceEquals(root.ParentVisual, this);

    /// <summary>Detaches the content visual, as a presenter of a retired template does so that the next template can present the same element.</summary>
    internal void ReleaseContentVisual() => RemoveContentVisual();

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

    /// <summary>Realizes canonical presenter content at the public template application boundary.</summary>
    /// <returns>Whether this call installed a current canonical data-template root.</returns>
    internal override bool ApplyTemplateCore()
    {
        if (_contentFactoryVersion == ContentPresentationVersion)
        {
            return false;
        }

        if (Template is not null || this is not ContentPresenter || !_contentDirty)
        {
            return base.ApplyTemplateCore();
        }

        var version = ContentPresentationVersion;
        var template = SelectContentTemplate(Content);
        if (version != ContentPresentationVersion || template is null || !IsCanonicalDataTemplate(template))
        {
            return false;
        }

        return ApplyCanonicalContentTemplate(template, version);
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
        if (!PrepareItemContentValue(item))
        {
            return;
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
        NotifyContentParity(e);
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

    /// <summary>Checks whether the template tree is independent of the item passed to its factory.</summary>
    /// <param name="template">The data template definition.</param>
    /// <returns>Whether content produces a canonical data template tree.</returns>
    private static bool IsCanonicalDataTemplate(DataTemplate template) => template.Factory is null || template.HasCompiledFactory;

    /// <summary>Publishes generator ownership before content callbacks can prepare another item.</summary>
    /// <param name="item">The represented item.</param>
    /// <returns>Whether this preparation still owns its continuation.</returns>
    private bool PrepareItemContentValue(object? item)
    {
        if ((!_ownsItemContent || !ReferenceEquals(Content, _preparedItem)) && HasLocalValue(ContentProperty))
        {
            return true;
        }

        var previousItem = _preparedItem;
        var owned = _ownsItemContent;
        _preparedItem = item;
        _ownsItemContent = true;
        try
        {
            Content = item;
        }
        catch
        {
            if (ReferenceEquals(_preparedItem, item) && !ReferenceEquals(Content, item))
            {
                _preparedItem = previousItem;
                _ownsItemContent = owned;
            }

            throw;
        }

        return ReferenceEquals(_preparedItem, item);
    }

    /// <summary>Continues the direct adapter after independently refreshing a retained control template.</summary>
    /// <param name="version">The captured presentation revision.</param>
    private void RefreshDirectContentVisual(ulong version)
    {
        if (RefreshRetainedDataTemplate() || RefreshRetainedItemString(version) || RefreshDefaultContentPresenter(version))
        {
            InvalidateMeasure();
            return;
        }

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

    /// <summary>Keeps an explicit or selected canonical template attached across a content write.</summary>
    /// <returns>Whether the current template can be kept until its next selection.</returns>
    private bool RefreshRetainedDataTemplate()
    {
        if (this is not ContentPresenter || !IsCommittedContentProjection || Template is not null ||
            AppliedContentTemplate is not { } applied || !IsCanonicalDataTemplate(applied) ||
            ReferenceEquals(Content, DisconnectedItem))
        {
            return false;
        }

        if (ContentTemplate is null && ContentTemplateSelector is not null)
        {
            _contentDirty = true;
            return true;
        }

        if (!ReferenceEquals(ContentTemplate, applied))
        {
            return false;
        }

        _contentDirty = false;
        DataContext = Content;
        return true;
    }

    /// <summary>Keeps the generated presenter's built-in string template current across string replacements.</summary>
    /// <param name="version">The captured presentation revision.</param>
    /// <returns>Whether the current fallback string visual handled the content update.</returns>
    private bool RefreshRetainedItemString(ulong version)
    {
        if (!HasCurrentGeneratedDefaultTemplate || !IsCommittedContentProjection || _contentState?.Active?.OldContent is not string ||
            Content is not string content || _contentVisual is not TextBlock text)
        {
            return false;
        }

        DataContext = content;
        if (version != ContentPresentationVersion || !ReferenceEquals(_contentVisual, text))
        {
            return true;
        }

        text.Text = GetDefaultContentText(content);
        return true;
    }

    /// <summary>Applies the newly selected template context when the installed template still matches.</summary>
    /// <param name="selection">The selection already resolved during template application, if available.</param>
    /// <param name="version">The captured content request revision.</param>
    /// <returns>Whether the current template was kept or the request was superseded.</returns>
    private bool RefreshSelectedDataTemplate(ref (DataTemplate? Template, bool Resolved) selection, ulong version)
    {
        if (this is not ContentPresenter || ContentTemplateSelector is null ||
            AppliedContentTemplate is not { } applied || !IsCanonicalDataTemplate(applied))
        {
            return false;
        }

        var content = Content;
        if (!selection.Resolved)
        {
            selection = (SelectContentTemplate(content), true);
        }

        if (version != ContentPresentationVersion)
        {
            return true;
        }

        if (!ReferenceEquals(selection.Template, applied))
        {
            return false;
        }

        _contentDirty = false;
        DataContext = content;
        return true;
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

        if (visual.ParentVisual is not null)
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
        if (ReferenceEquals(_contentVisual, visual) && ReferenceEquals(visual.ParentVisual, this))
        {
            InitializeSubtreePreservingFailure(visual, ref failure);
        }

        failure?.Throw();
    }

    /// <summary>Admits a factory result only while its content revision still belongs to the same request.</summary>
    /// <param name="removeExisting">Whether the current measured visual must first be retired.</param>
    /// <param name="selectedTemplate">The canonical template already selected by template application, if any.</param>
    private void CreateAndAttachContentVisual(bool removeExisting, DataTemplate? selectedTemplate = null)
    {
        var version = ContentPresentationVersion;
        if (_contentFactoryVersion == version)
        {
            return;
        }

        var previousFactoryVersion = _contentFactoryVersion;
        _contentFactoryVersion = version;
        try
        {
            CreateContentVisualRequest(removeExisting, selectedTemplate, version);
        }
        finally
        {
            _contentFactoryVersion = previousFactoryVersion;
        }
    }

    /// <summary>Constructs a content request while retaining cleanup authority for provisional roots.</summary>
    /// <param name="removeExisting">Whether to retire the current visual first.</param>
    /// <param name="selectedTemplate">The already selected canonical template, if any.</param>
    /// <param name="version">The captured content request revision.</param>
    private void CreateContentVisualRequest(bool removeExisting, DataTemplate? selectedTemplate, ulong version)
    {
        var selection = (Template: selectedTemplate, Resolved: selectedTemplate is not null);
        if (removeExisting)
        {
            if (RefreshSelectedDataTemplate(ref selection, version))
            {
                return;
            }

            RemoveContentVisual();
        }

        if (version != ContentPresentationVersion)
        {
            return;
        }

        var initializedNodes = new List<FrameworkElement>();
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            CreateAndAttachContentVisualCore(version, initializedNodes, selection);
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            ReleaseContentConstruction(initializedNodes, failure is not null);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Completes ownership cleanup even when retiring a failed root raises a callback exception.</summary>
    /// <param name="initializedNodes">The nodes assigned by the completed construction attempt.</param>
    /// <param name="failed">Whether construction raised an exception before final admission.</param>
    private void ReleaseContentConstruction(List<FrameworkElement> initializedNodes, bool failed)
    {
        try
        {
            if (failed)
            {
                RetireFailedContentTemplateRoot(initializedNodes);
            }
        }
        finally
        {
            ReleaseUnattachedContentTemplateNodes(initializedNodes);
        }
    }

    /// <summary>Retains a newly constructed content tree before publishing attachment callbacks.</summary>
    /// <param name="version">The content request revision.</param>
    /// <param name="initializedNodes">The provisional presenter-owned template nodes.</param>
    /// <param name="selection">The definition already selected by template application, if any.</param>
    private void CreateAndAttachContentVisualCore(
        ulong version,
        List<FrameworkElement> initializedNodes,
        (DataTemplate? Template, bool Resolved) selection)
    {
        var visual = CreateContentVisual(version, initializedNodes, selection, out var appliedTemplate, out var obsolete);
        if (version != ContentPresentationVersion || obsolete)
        {
            return;
        }

        var alreadyAttached = ReferenceEquals(_contentVisual, visual) && ReferenceEquals(visual?.ParentVisual, this);
        if (visual is not null && !alreadyAttached)
        {
            ValidateChildAttachment(visual);
        }

        _contentVisual = visual;
        AssociateContentTemplate(visual, appliedTemplate, initializedNodes);
        _contentDirty = false;
        if (visual is not null && !alreadyAttached)
        {
            AttachInitializedContent(visual);
        }

        ApplyContentTemplateTriggers(version, appliedTemplate);
    }

    /// <summary>Applies the triggers of the data template to the complete tree it created, while the request still owns it.</summary>
    /// <param name="version">The content request revision.</param>
    /// <param name="template">The definition that generated the tree, or null when the content is not a data-template tree.</param>
    private void ApplyContentTemplateTriggers(ulong version, DataTemplate? template)
    {
        if (template is null || version != ContentPresentationVersion || _contentVisual is not FrameworkElement root)
        {
            return;
        }

        DataTemplate.ApplyTriggers(root, template);
    }

    /// <summary>Associates an admitted generated root with the definition that created it.</summary>
    /// <param name="visual">The retained content visual.</param>
    /// <param name="template">The applied definition, if this visual is a data-template root.</param>
    /// <param name="initializedNodes">The nodes whose template ownership was retained.</param>
    private void AssociateContentTemplate(UIElement? visual, DataTemplate? template, List<FrameworkElement> initializedNodes)
    {
        if (visual is not FrameworkElement root || template is null)
        {
            return;
        }

        DataTemplate.AssociateContent(root, this, template, initializedNodes);
    }

    /// <summary>Publishes canonical content-template application only while the new tree remains current.</summary>
    /// <param name="template">The selected canonical data template.</param>
    /// <param name="version">The content request revision.</param>
    /// <returns>Whether the new data-template root remains installed.</returns>
    private bool ApplyCanonicalContentTemplate(DataTemplate template, ulong version)
    {
        var previous = _contentVisual;
        CreateAndAttachContentVisual(true, template);
        var root = _contentVisual;
        if (version != ContentPresentationVersion || _contentDirty || root is null || ReferenceEquals(previous, root))
        {
            return false;
        }

        OnApplyTemplate();
        return version == ContentPresentationVersion && ReferenceEquals(root, _contentVisual);
    }

    /// <summary>Creates the visual representation of content.</summary>
    /// <param name="version">The presentation revision owning this creation attempt.</param>
    /// <param name="initializedNodes">The nodes provisionally assigned to a presenter.</param>
    /// <param name="selection">The definition already selected by template application, if any.</param>
    /// <param name="appliedTemplate">The definition that generated the returned visual.</param>
    /// <param name="obsolete">Whether the definition changed during construction.</param>
    /// <returns>The generated visual.</returns>
    private UIElement? CreateContentVisual(
        ulong version,
        List<FrameworkElement> initializedNodes,
        (DataTemplate? Template, bool Resolved) selection,
        out DataTemplate? appliedTemplate,
        out bool obsolete)
    {
        appliedTemplate = null;
        obsolete = false;
        var content = Content;
        if (ReferenceEquals(content, DisconnectedItem))
        {
            return null;
        }

        var template = selection.Resolved ? selection.Template : SelectContentTemplate(content);
        if (version != ContentPresentationVersion || !ReferenceEquals(content, Content))
        {
            return null;
        }

        if (template is not null)
        {
            return CreateTemplatedContentVisual(content, template, version, initializedNodes, out appliedTemplate, out obsolete);
        }

        // The generated presenter binds its displayed data while choosing fallback content.
        var contextIsCurrent = !_ownsItemContext || content is UIElement || PrepareCanonicalContentContext(content, version, true);
        return contextIsCurrent ? CreateDefaultContentVisual(content) : null;
    }

    /// <summary>Constructs the selected template under the current presentation request.</summary>
    /// <param name="content">The captured content item.</param>
    /// <param name="template">The selected template definition.</param>
    /// <param name="version">The content request revision.</param>
    /// <param name="initializedNodes">The provisionally owned nodes.</param>
    /// <param name="appliedTemplate">The definition that produced the returned root.</param>
    /// <param name="obsolete">Whether the definition changed while constructing its tree.</param>
    /// <returns>The generated visual or implicit presenter.</returns>
    private UIElement? CreateTemplatedContentVisual(
        object? content,
        DataTemplate template,
        ulong version,
        List<FrameworkElement> initializedNodes,
        out DataTemplate? appliedTemplate,
        out bool obsolete)
    {
        appliedTemplate = null;
        obsolete = false;
        var canonical = IsCanonicalDataTemplate(template);
        if (this is not ContentPresenter && canonical)
        {
            return CreateDefaultContentPresenter(content, template, version);
        }

        if (!PrepareCanonicalContentContext(content, version, canonical))
        {
            return null;
        }

        var contentVersion = template.ContentVersion;
        var result = template.CreateContent(content, instance =>
            InitializeContentTemplateNode(instance, version, template, contentVersion, initializedNodes, canonical));
        if (contentVersion != template.ContentVersion)
        {
            obsolete = true;
            return null;
        }

        appliedTemplate = template;
        return result;
    }

    /// <summary>Publishes canonical presenter context before constructing its actual template tree.</summary>
    /// <param name="content">The captured content item.</param>
    /// <param name="version">The captured content request revision.</param>
    /// <param name="canonical">Whether the template uses canonical construction.</param>
    /// <returns>Whether the same content request still owns construction.</returns>
    private bool PrepareCanonicalContentContext(object? content, ulong version, bool canonical)
    {
        if (!UsesContentDataContext || !canonical)
        {
            return true;
        }

        DataContext = content;
        return version == ContentPresentationVersion && ReferenceEquals(content, Content);
    }

    /// <summary>Composes the presenter required by canonical data template ownership.</summary>
    /// <param name="content">The captured content item.</param>
    /// <param name="template">The selected canonical template.</param>
    /// <param name="version">The content request revision.</param>
    /// <returns>The initialized presenter, or null for an abandoned request.</returns>
    private ContentPresenter? CreateDefaultContentPresenter(object? content, DataTemplate template, ulong version)
    {
        var presenter = new ContentPresenter { RawTemplatedParent = this };
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            if (InitializeDefaultContentPresenter(presenter, content, template, version))
            {
                return presenter;
            }
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            RetireDefaultContentPresenter(presenter);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
        return null;
    }

    /// <summary>Initializes an implicit presenter only while the original content request remains current.</summary>
    /// <param name="presenter">The provisional default presenter.</param>
    /// <param name="content">The captured content item.</param>
    /// <param name="template">The selected canonical data template.</param>
    /// <param name="version">The captured content request revision.</param>
    /// <returns>Whether initialization still belongs to the original request.</returns>
    private bool InitializeDefaultContentPresenter(ContentPresenter presenter, object? content, DataTemplate template, ulong version)
    {
        presenter.SetTemplateOwner(this);
        if (version != ContentPresentationVersion)
        {
            return false;
        }

        presenter.SetTemplateValue(ContentProperty, content);
        presenter.SetTemplateValue(ContentTemplateProperty, template);
        presenter.CreateAndAttachContentVisual(true);
        return version == ContentPresentationVersion;
    }

    /// <summary>Refreshes an existing default presenter without replacing its template identity.</summary>
    /// <param name="version">The current content request revision.</param>
    /// <returns>Whether a retained default presenter handled this presentation.</returns>
    private bool RefreshDefaultContentPresenter(ulong version)
    {
        if (Template is not null || UsesComposedContent || _contentVisual is not ContentPresenter presenter || !ReferenceEquals(presenter.RawTemplatedParent, this))
        {
            return false;
        }

        presenter.SetTemplateOwner(this);
        if (version != ContentPresentationVersion || !ReferenceEquals(_contentVisual, presenter))
        {
            return true;
        }

        _contentDirty = false;
        return true;
    }

    /// <summary>Clears generated ownership before releasing an implicit presenter.</summary>
    /// <param name="presenter">The retiring presenter.</param>
    private void RetireDefaultContentPresenter(ContentPresenter presenter)
    {
        try
        {
            presenter.RemoveContentVisual();
        }
        finally
        {
            ClearRetiredPresenterOwner(presenter);
        }
    }

    /// <summary>Clears only template ownership which was not readmitted by a newer content request.</summary>
    /// <param name="presenter">The presenter whose nested content cleanup has completed.</param>
    private void ClearRetiredPresenterOwner(ContentPresenter presenter)
    {
        if (!ReferenceEquals(presenter.RawTemplatedParent, this) || ReferenceEquals(_contentVisual, presenter))
        {
            return;
        }

        presenter.RawTemplatedParent = null;
    }

    /// <summary>Assigns data template ownership before a node's initialization boundary.</summary>
    /// <param name="instance">The freshly constructed template node.</param>
    /// <param name="version">The captured presentation revision.</param>
    /// <param name="template">The captured data template.</param>
    /// <param name="contentVersion">The captured template definition revision.</param>
    /// <param name="initializedNodes">The nodes assigned by this construction attempt.</param>
    /// <param name="canonical">Whether canonical construction requires actual parenting before initialization.</param>
    private void InitializeContentTemplateNode(DependencyObject instance, ulong version, DataTemplate template, ulong contentVersion, List<FrameworkElement> initializedNodes, bool canonical)
    {
        if (this is not ContentPresenter || version != ContentPresentationVersion || contentVersion != template.ContentVersion ||
            instance is not FrameworkElement { RawTemplatedParent: null } element)
        {
            return;
        }

        element.RawTemplatedParent = this;
        initializedNodes.Add(element);
        if (!canonical || initializedNodes.Count != 1)
        {
            return;
        }

        ValidateChildAttachment(element);
        _contentVisual = element;
        DataTemplate.AssociateContent(element, this, template, initializedNodes);
        AttachInitializedContent(element);
    }

    /// <summary>Retires only the failed construction's provisional root.</summary>
    /// <param name="initializedNodes">The nodes assigned by the failed canonical construction.</param>
    private void RetireFailedContentTemplateRoot(List<FrameworkElement> initializedNodes)
    {
        if (initializedNodes.Count == 0 || !ReferenceEquals(_contentVisual, initializedNodes[0]))
        {
            return;
        }

        RemoveContentVisual();
    }

    /// <summary>Clears provisional ownership when construction fails or callbacks replace its request.</summary>
    /// <param name="initializedNodes">The nodes provisionally assigned by a construction attempt.</param>
    private void ReleaseUnattachedContentTemplateNodes(List<FrameworkElement> initializedNodes)
    {
        foreach (var element in initializedNodes)
        {
            if (!ReferenceEquals(element.RawTemplatedParent, this) || IsRetainedContentTemplateNode(element))
            {
                continue;
            }

            element.RawTemplatedParent = null;
        }
    }

    /// <summary>Checks actual visual retention before committing provisional template ownership.</summary>
    /// <param name="element">The provisional template node.</param>
    /// <returns>Whether the node belongs to the currently retained data template tree.</returns>
    private bool IsRetainedContentTemplateNode(FrameworkElement element)
    {
        for (Visual? current = element; current is not null; current = current.ParentVisual)
        {
            if (ReferenceEquals(current, _contentVisual))
            {
                return current is FrameworkElement root && RetainsContentVisual(root) && AppliedContentTemplate is not null;
            }
        }

        return false;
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

        return content is null || ReferenceEquals(content, DisconnectedItem) ? null : new TextBlock { Text = GetDefaultContentText(content) };
    }

    /// <summary>Formats text displayed by the built-in content presenter.</summary>
    /// <param name="content">The displayed content.</param>
    /// <returns>The displayed text.</returns>
    private string GetDefaultContentText(object content) => ContentStringFormat is { } format
        ? string.Format(Globalization.CultureInfo.CurrentCulture, format, content)
        : content.ToString() ?? string.Empty;

    /// <summary>Selects explicit, user-selected, data-key (for the type or a base type) or portable type-key presentation.</summary>
    /// <param name="content">The content captured before application callbacks.</param>
    /// <returns>The selected template, or null for built-in content presentation.</returns>
    private DataTemplate? SelectContentTemplate(object? content)
    {
        var template = ContentTemplate ?? ContentTemplateSelector?.SelectTemplate(content, this);
        return template is not null || content is null || content is UIElement ? template : FindImplicitDataTemplate(this, content);
    }

    /// <summary>Detaches the previous content tree.</summary>
    private void RemoveContentVisual()
    {
        if (_contentVisual is null)
        {
            return;
        }

        var visual = _contentVisual;
        var parentVersion = visual.ParentChangeVersion;
        _contentVisual = null;
        if (visual is FrameworkElement root)
        {
            DataTemplate.ReleaseContent(root);
        }

        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            if (visual is ContentPresenter presenter && ReferenceEquals(presenter.RawTemplatedParent, this))
            {
                RetireDefaultContentPresenter(presenter);
            }
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            RemoveRetiredContentVisual(visual, parentVersion);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Detaches only a visual whose original parent transition still owns retirement.</summary>
    /// <param name="visual">The visual captured before retirement callbacks.</param>
    /// <param name="parentVersion">Its original physical parent revision.</param>
    private void RemoveRetiredContentVisual(UIElement visual, ulong parentVersion)
    {
        if (ReferenceEquals(_contentVisual, visual) || !ReferenceEquals(visual.ParentVisual, this) || visual.ParentChangeVersion != parentVersion)
        {
            return;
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
