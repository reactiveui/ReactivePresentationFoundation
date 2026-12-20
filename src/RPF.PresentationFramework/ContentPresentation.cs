// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>
/// Presents the content of a <see cref="ContentControl"/> without a control template or of a <see cref="ContentPresenter"/>: it chooses the
/// template, creates and retains the visual of the content, and fences that work against content writes from callbacks. Both hosts own one
/// instance, so they share the presentation by composition.
/// </summary>
internal sealed partial class ContentPresentation
{
    /// <summary>The host element.</summary>
    private readonly FrameworkElement _element;

    /// <summary>The host when it is a content control, which presents its content itself only without a control template.</summary>
    private readonly ContentControl? _control;

    /// <summary>The host when it is a presenter, which presents canonical templates itself and owns the context of its content.</summary>
    private readonly ContentPresenter? _presenter;

    /// <summary>Stores the current content visual.</summary>
    private UIElement? _contentVisual;

    /// <summary>Stores whether content needs to be recreated.</summary>
    private bool _contentDirty = true;

    /// <summary>Rejects recursive construction of the same content presentation request.</summary>
    private ulong? _contentFactoryVersion;

    /// <summary>Stores the visual factory revision.</summary>
    private ulong _presentationVersion;

    /// <summary>Stores the monotonic request reservation counter.</summary>
    private ulong _nextRequest;

    /// <summary>Stores the request authority, restored only for an unsuperseded failed prewrite attempt.</summary>
    private ulong _currentRequest;

    /// <summary>Stores the current synchronous publication frame.</summary>
    private ContentPublication? _active;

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

    /// <summary>Initializes a new instance of the <see cref="ContentPresentation"/> class.</summary>
    /// <param name="element">The host element.</param>
    internal ContentPresentation(FrameworkElement element)
    {
        _element = element;
        _presenter = element as ContentPresenter;
        _control = element as ContentControl;
    }

    /// <summary>Gets the host element.</summary>
    internal FrameworkElement Element => _element;

    /// <summary>Gets the current content visual.</summary>
    internal UIElement? ContentVisual => _contentVisual;

    /// <summary>Gets or sets whether the content visual must be created again.</summary>
    internal bool IsDirty
    {
        get => _contentDirty;
        set => _contentDirty = value;
    }

    /// <summary>Gets whether the current presentation request is constructing its visual.</summary>
    internal bool IsConstructing => _contentFactoryVersion == PresentationVersion;

    /// <summary>Gets the current presentation authority without allocating unused content state.</summary>
    internal ulong PresentationVersion => _presentationVersion;

    /// <summary>Gets whether the current callback still owns the latest actual content write.</summary>
    internal bool IsCurrentContentHook => _active is { HookActive: true } frame && _currentRequest == frame.Request;

    /// <summary>Gets whether projection is continuing a certified content write after its public hook.</summary>
    internal bool IsCommittedContentProjection => _active is { ProjectionActive: true } frame && _currentRequest == frame.Request;

    /// <summary>Gets the content the current certified write replaced, or null outside a write.</summary>
    internal object? ProjectedOldContent => _active?.OldContent;

    /// <summary>Gets the template that actually generated the current retained data visual.</summary>
    internal DataTemplate? AppliedContentTemplate => _contentVisual is FrameworkElement root ? DataTemplate.GetContentTemplate(root) : null;

    /// <summary>Gets whether the item generator owns the data context of the host.</summary>
    internal bool OwnsItemContext => _ownsItemContext;

    /// <summary>Gets whether a control template presents the content of the host instead of this presentation.</summary>
    private bool HasControlTemplate => _control?.Template is not null;

    /// <summary>Gets whether the host is a control that composes its own content presenter.</summary>
    private bool UsesComposedContent => _control?.UsesComposedContent == true;

    /// <summary>Checks whether the template tree is independent of the item passed to its factory.</summary>
    /// <param name="template">The data template definition.</param>
    /// <returns>Whether content produces a canonical data template tree.</returns>
    internal static bool IsCanonicalDataTemplate(DataTemplate template) => template.Factory is null || template.HasCompiledFactory;

    /// <summary>Gets the presentation a content control or presenter has already created.</summary>
    /// <param name="visual">The possible host.</param>
    /// <returns>The presentation, or null when the visual presents no content.</returns>
    internal static ContentPresentation? Of(Visual visual) => visual switch
    {
        ContentPresenter presenter => presenter.ExistingPresentation,
        ContentControl control => control.ExistingPresentation,
        _ => null,
    };

    /// <summary>Checks whether this content pipeline still retains a generated root.</summary>
    /// <param name="root">The generated root.</param>
    /// <returns>Whether the root is the retained content visual.</returns>
    internal bool RetainsContentVisual(FrameworkElement root) =>
        ReferenceEquals(_contentVisual, root) && ReferenceEquals(root.ParentVisual, _element);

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

    /// <summary>Realizes the canonical or built-in template of a presenter at the public template application boundary.</summary>
    /// <returns>Whether this call installed a current template root.</returns>
    internal bool ApplyPresenterTemplate()
    {
        if (IsConstructing || !_contentDirty)
        {
            return false;
        }

        var version = PresentationVersion;
        var template = SelectContentTemplate(ReadContent());
        if (version != PresentationVersion || template is null || !IsCanonicalDataTemplate(template))
        {
            return false;
        }

        return ApplyCanonicalContentTemplate(template, version);
    }

    /// <summary>Creates the content visual of a dirty presentation, as a measure pass needs it.</summary>
    internal void EnsureContentVisual()
    {
        if (!_contentDirty)
        {
            return;
        }

        CreateAndAttachContentVisual(true);
    }

    /// <summary>Creates the visual of a presenter from its chosen template when the template is not current, as a measure pass needs it.</summary>
    internal void EnsurePresenterVisual()
    {
        if (!_contentDirty || IsConstructing)
        {
            return;
        }

        var version = PresentationVersion;
        var template = SelectContentTemplate(ReadContent());
        if (version != PresentationVersion)
        {
            return;
        }

        if (template is not null && IsCanonicalDataTemplate(template))
        {
            _ = ApplyCanonicalContentTemplate(template, version);
            return;
        }

        CreateAndAttachContentVisual(true, (template, true));
    }

    /// <summary>Retires the content visual and requests a new one, as a control template takes over the presentation.</summary>
    /// <returns>Whether the presentation request survived the retirement callbacks.</returns>
    internal bool YieldToControlTemplate()
    {
        var version = PresentationVersion;
        RemoveContentVisual();
        if (version != PresentationVersion)
        {
            return false;
        }

        _contentDirty = true;
        return true;
    }

    /// <summary>Continues presentation only while this request still owns its visual production.</summary>
    /// <param name="version">The captured presentation revision.</param>
    internal void RefreshContentVisual(ulong version)
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            if (IsCommittedContentProjection)
            {
                _control?.RefreshCurrentTemplateOwner();
            }
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        if (version == PresentationVersion)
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
        _element.DataContext = item;
    }

    /// <summary>Releases context owned by the item generator.</summary>
    internal void ClearItemContext()
    {
        if (!ReferenceEquals(_element.DataContext, ContentControl.DisconnectedItem))
        {
            _element.DataContext = ContentControl.DisconnectedItem;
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
            _element.SetValue(ContentControl.ContentTemplateProperty, template);
            _preparedItemTemplate = template;
        }
        else if (_preparedItemTemplate is not null && ReferenceEquals(ReadContentTemplate(), _preparedItemTemplate))
        {
            _element.SetValue(ContentControl.ContentTemplateProperty, null);
            _preparedItemTemplate = null;
        }

        if (templateSelector is not null)
        {
            _element.SetValue(ContentControl.ContentTemplateSelectorProperty, templateSelector);
            _preparedItemTemplateSelector = templateSelector;
        }
        else if (_preparedItemTemplateSelector is not null && ReferenceEquals(ReadContentTemplateSelector(), _preparedItemTemplateSelector))
        {
            _element.SetValue(ContentControl.ContentTemplateSelectorProperty, null);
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

        if (!_ownsItemContent || !ReferenceEquals(ReadContent(), _preparedItem))
        {
            return;
        }

        _element.SetValue(ContentControl.ContentProperty, ContentControl.DisconnectedItem);
        _preparedItem = ContentControl.DisconnectedItem;
    }

    /// <summary>Creates explicit item template content before replacing committed containers.</summary>
    internal void StageItemVisual()
    {
        if (!_contentDirty || (ReadContentTemplate() is null && ReadContentTemplateSelector() is null) || HasControlTemplate || UsesComposedContent)
        {
            return;
        }

        CreateAndAttachContentVisual(false);
    }

    /// <summary>Advances visual production independently of logical request identity.</summary>
    /// <returns>The new presentation revision.</returns>
    internal ulong AdvancePresentation()
    {
        _presentationVersion = unchecked(_presentationVersion + 1);
        return _presentationVersion;
    }

    /// <summary>Detaches the previous content tree.</summary>
    internal void RemoveContentVisual()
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
            if (visual is ContentPresenter presenter && ReferenceEquals(presenter.RawTemplatedParent, _element))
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

    /// <summary>Formats text displayed by the built-in content presentation of a content control.</summary>
    /// <param name="content">The displayed content.</param>
    /// <returns>The displayed text.</returns>
    internal string GetDefaultContentText(object content)
    {
        var culture = Globalization.CultureInfo.CurrentCulture;
        var format = _presenter is not null ? _presenter.ContentStringFormat : _control!.ContentStringFormat;
        return ContentPresenter.TryFormat(content, format, culture) ?? ContentPresenter.ConvertToText(content, culture);
    }

    /// <summary>Admits a factory result only while its content revision still belongs to the same request.</summary>
    /// <param name="removeExisting">Whether the current measured visual must first be retired.</param>
    /// <param name="selectedTemplate">The canonical template already selected by template application, if any.</param>
    internal void CreateAndAttachContentVisual(bool removeExisting, DataTemplate? selectedTemplate = null) =>
        CreateAndAttachContentVisual(removeExisting, (selectedTemplate, selectedTemplate is not null));

    /// <summary>Admits a factory result for a selection that may already be resolved.</summary>
    /// <param name="removeExisting">Whether the current measured visual must first be retired.</param>
    /// <param name="selection">The template already selected, and whether it was.</param>
    private void CreateAndAttachContentVisual(bool removeExisting, (DataTemplate? Template, bool Resolved) selection)
    {
        var version = PresentationVersion;
        if (_contentFactoryVersion == version)
        {
            return;
        }

        var previousFactoryVersion = _contentFactoryVersion;
        _contentFactoryVersion = version;
        try
        {
            CreateContentVisualRequest(removeExisting, selection, version);
        }
        finally
        {
            _contentFactoryVersion = previousFactoryVersion;
        }
    }

    /// <summary>Reads the content of the host.</summary>
    /// <returns>The content.</returns>
    private object? ReadContent() => _element.GetValue(ContentControl.ContentProperty);

    /// <summary>Reads the content template of the host.</summary>
    /// <returns>The template.</returns>
    private DataTemplate? ReadContentTemplate() => (DataTemplate?)_element.GetValue(ContentControl.ContentTemplateProperty);

    /// <summary>Reads the content template selector of the host.</summary>
    /// <returns>The selector.</returns>
    private DataTemplateSelector? ReadContentTemplateSelector() => (DataTemplateSelector?)_element.GetValue(ContentControl.ContentTemplateSelectorProperty);

    /// <summary>Selects the template of the content through the host.</summary>
    /// <param name="content">The content captured before application callbacks.</param>
    /// <returns>The selected template, or null for built-in content presentation.</returns>
    private DataTemplate? SelectContentTemplate(object? content) => _presenter is not null ? _presenter.ChooseTemplateForPresentation() : _control!.SelectPresentationTemplate(content);

    /// <summary>Removes a retired visual child of the host.</summary>
    /// <param name="child">The child.</param>
    private void DetachChild(Visual child)
    {
        if (_presenter is not null)
        {
            _presenter.DetachPresentationChild(child);
            return;
        }

        _control!.DetachPresentationChild(child);
    }

    /// <summary>Continues presentation after a content write, through any derived override of the host.</summary>
    /// <param name="version">The captured presentation revision.</param>
    private void RefreshHost(ulong version)
    {
        if (_presenter is not null)
        {
            _presenter.RefreshContentVisual(version);
            return;
        }

        _control!.RefreshContentVisual(version);
    }

    /// <summary>Publishes generator ownership before content callbacks can prepare another item.</summary>
    /// <param name="item">The represented item.</param>
    /// <returns>Whether this preparation still owns its continuation.</returns>
    private bool PrepareItemContentValue(object? item)
    {
        if ((!_ownsItemContent || !ReferenceEquals(ReadContent(), _preparedItem)) && _element.HasLocalValue(ContentControl.ContentProperty))
        {
            return true;
        }

        var previousItem = _preparedItem;
        var owned = _ownsItemContent;
        _preparedItem = item;
        _ownsItemContent = true;
        try
        {
            _element.SetValue(ContentControl.ContentProperty, item);
        }
        catch
        {
            if (ReferenceEquals(_preparedItem, item) && !ReferenceEquals(ReadContent(), item))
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
        if (RefreshRetainedDataTemplate() || RefreshPresenterTemplate(version) || RefreshDefaultContentPresenter(version))
        {
            _element.InvalidateMeasure();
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

        if (version == PresentationVersion)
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
            _element.InvalidateMeasure();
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
        if (_presenter is null || !IsCommittedContentProjection || HasControlTemplate ||
            AppliedContentTemplate is not { } applied || !IsCanonicalDataTemplate(applied) ||
            ReferenceEquals(ReadContent(), ContentControl.DisconnectedItem))
        {
            return false;
        }

        var contentTemplate = ReadContentTemplate();
        if (contentTemplate is null && ReadContentTemplateSelector() is not null)
        {
            _contentDirty = true;
            return true;
        }

        if (!ReferenceEquals(contentTemplate, applied))
        {
            return false;
        }

        _contentDirty = false;
        _element.DataContext = ReadContent();
        return true;
    }

    /// <summary>
    /// Keeps the template a presenter chose across a content write when WPF keeps it: the new content has the data type of the old one, so the
    /// same template presents it. The tree stays and takes the new content as its context.
    /// </summary>
    /// <param name="version">The captured presentation revision.</param>
    /// <returns>Whether the presenter kept its tree.</returns>
    private bool RefreshPresenterTemplate(ulong version)
    {
        if (!KeepsPresenterTree(out var content, out var kind))
        {
            return false;
        }

        _element.DataContext = content;
        if (version == PresentationVersion)
        {
            UpdateBuiltInText(kind, content);
        }

        return true;
    }

    /// <summary>Tells whether the tree of a presenter stays for the content of a certified write.</summary>
    /// <param name="content">The new content.</param>
    /// <param name="kind">The kind of the chosen built-in template, or none for a data template.</param>
    /// <returns>Whether the tree stays.</returns>
    private bool KeepsPresenterTree(out object? content, out BuiltInContentKind kind)
    {
        content = null;
        kind = BuiltInContentKind.None;
        if (_presenter is null || !IsCommittedContentProjection || _contentDirty || _contentVisual is null)
        {
            return false;
        }

        content = ReadContent();
        if (ReferenceEquals(content, ContentControl.DisconnectedItem) || !_presenter.KeepsTemplateFor(ProjectedOldContent, content))
        {
            return false;
        }

        kind = _presenter.ChosenTemplateKind;
        return kind != BuiltInContentKind.None || (AppliedContentTemplate is { } applied && IsCanonicalDataTemplate(applied));
    }

    /// <summary>Shows new string content in the text of a kept built-in string presentation.</summary>
    /// <param name="kind">The kind of the built-in template.</param>
    /// <param name="content">The new content.</param>
    private void UpdateBuiltInText(BuiltInContentKind kind, object? content)
    {
        var text = content is string value ? _presenter!.FormatString(value) : null;
        if (text is null)
        {
            return;
        }

        if (kind == BuiltInContentKind.String && _contentVisual is TextBlock block)
        {
            block.Text = text;
        }
        else if (kind == BuiltInContentKind.AccessText && _contentVisual is AccessText access)
        {
            access.Text = text;
        }
    }

    /// <summary>Attaches direct visual content before resource and binding resolution.</summary>
    private void AttachDirectContent()
    {
        if (HasControlTemplate || ReadContentTemplate() is not null || ReadContentTemplateSelector() is not null || ReadContent() is not UIElement visual)
        {
            return;
        }

        if (_presenter is not null && !ReferenceEquals(_presenter.ChooseTemplateForPresentation(), ContentPresenter.UIElementContentTemplate))
        {
            return;
        }

        if (visual.ParentVisual is not null)
        {
            return;
        }

        _element.ValidateChildAttachment(visual);
        _contentVisual = visual;
        _contentDirty = false;
        _presenter?.ClearDirectContentContext();
        AttachInitializedContent(visual);
        _presenter?.CommitChosenTemplate(ContentPresenter.UIElementContentTemplate);
    }

    /// <summary>Completes attachment only after the content owner fields are committed.</summary>
    /// <param name="visual">The committed content visual.</param>
    private void AttachInitializedContent(UIElement visual)
    {
        var notification = _element.CommitChildAttachment(visual, _element.VisualChildren.Count);
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        FrameworkElement.CaptureInitializationFailure(notification, ref failure);
        if (ReferenceEquals(_contentVisual, visual) && ReferenceEquals(visual.ParentVisual, _element))
        {
            FrameworkElement.InitializeSubtreePreservingFailure(visual, ref failure);
        }

        failure?.Throw();
    }

    /// <summary>Constructs a content request while retaining cleanup authority for provisional roots.</summary>
    /// <param name="removeExisting">Whether to retire the current visual first.</param>
    /// <param name="selection">The template already selected, and whether it was.</param>
    /// <param name="version">The captured content request revision.</param>
    private void CreateContentVisualRequest(bool removeExisting, (DataTemplate? Template, bool Resolved) selection, ulong version)
    {
        if (removeExisting)
        {
            if (RefreshSelectedDataTemplate(ref selection, version))
            {
                return;
            }

            RemoveContentVisual();
        }

        if (version != PresentationVersion)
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

    /// <summary>Applies the newly selected template context when the installed template still matches.</summary>
    /// <param name="selection">The selection already resolved during template application, if available.</param>
    /// <param name="version">The captured content request revision.</param>
    /// <returns>Whether the current template was kept or the request was superseded.</returns>
    private bool RefreshSelectedDataTemplate(ref (DataTemplate? Template, bool Resolved) selection, ulong version)
    {
        if (_presenter is null || ReadContentTemplateSelector() is null ||
            AppliedContentTemplate is not { } applied || !IsCanonicalDataTemplate(applied))
        {
            return false;
        }

        var content = ReadContent();
        if (!selection.Resolved)
        {
            selection = (SelectContentTemplate(content), true);
        }

        if (version != PresentationVersion)
        {
            return true;
        }

        if (!ReferenceEquals(selection.Template, applied))
        {
            return false;
        }

        _contentDirty = false;
        _element.DataContext = content;
        return true;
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
        var visual = CreateContentVisual(version, initializedNodes, selection, out var appliedTemplate, out var chosenTemplate, out var obsolete);
        if (version != PresentationVersion || obsolete)
        {
            return;
        }

        AdmitContentVisual(visual, appliedTemplate, initializedNodes);
        ApplyContentTemplateTriggers(version, appliedTemplate);
        if (version == PresentationVersion)
        {
            _presenter?.CommitChosenTemplate(chosenTemplate);
        }
    }

    /// <summary>Retains a constructed visual, associates it with its template, and attaches it unless it already is the attached child.</summary>
    /// <param name="visual">The constructed visual, or null.</param>
    /// <param name="appliedTemplate">The data template that created it, or null.</param>
    /// <param name="initializedNodes">The provisional presenter-owned template nodes.</param>
    private void AdmitContentVisual(UIElement? visual, DataTemplate? appliedTemplate, List<FrameworkElement> initializedNodes)
    {
        var attach = visual is not null && !(ReferenceEquals(_contentVisual, visual) && ReferenceEquals(visual.ParentVisual, _element));
        if (attach)
        {
            _element.ValidateChildAttachment(visual!);
        }

        _contentVisual = visual;
        AssociateContentTemplate(visual, appliedTemplate, initializedNodes);
        _contentDirty = false;
        if (attach)
        {
            AttachInitializedContent(visual!);
        }
    }

    /// <summary>Applies the triggers of the data template to the complete tree it created, while the request still owns it.</summary>
    /// <param name="version">The content request revision.</param>
    /// <param name="template">The definition that generated the tree, or null when the content is not a data-template tree.</param>
    private void ApplyContentTemplateTriggers(ulong version, DataTemplate? template)
    {
        if (template is null || version != PresentationVersion || _contentVisual is not FrameworkElement root)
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
        if (version != PresentationVersion || _contentDirty || root is null || ReferenceEquals(previous, root))
        {
            return false;
        }

        _element.OnApplyTemplate();
        return version == PresentationVersion && ReferenceEquals(root, _contentVisual);
    }

    /// <summary>Creates the visual representation of content.</summary>
    /// <param name="version">The presentation revision owning this creation attempt.</param>
    /// <param name="initializedNodes">The nodes provisionally assigned to a presenter.</param>
    /// <param name="selection">The definition already selected by template application, if any.</param>
    /// <param name="appliedTemplate">The definition that generated the returned visual.</param>
    /// <param name="chosenTemplate">The template that was chosen for the content, built-in templates included.</param>
    /// <param name="obsolete">Whether the definition changed during construction.</param>
    /// <returns>The generated visual.</returns>
    private UIElement? CreateContentVisual(
        ulong version,
        List<FrameworkElement> initializedNodes,
        (DataTemplate? Template, bool Resolved) selection,
        out DataTemplate? appliedTemplate,
        out DataTemplate? chosenTemplate,
        out bool obsolete)
    {
        appliedTemplate = null;
        chosenTemplate = null;
        obsolete = false;
        var content = ReadContent();
        if (ReferenceEquals(content, ContentControl.DisconnectedItem))
        {
            return null;
        }

        var template = selection.Resolved ? selection.Template : SelectContentTemplate(content);
        if (version != PresentationVersion || !ReferenceEquals(content, ReadContent()))
        {
            return null;
        }

        chosenTemplate = template;
        if (template is BuiltInContentTemplate builtIn)
        {
            return CreateBuiltInContentVisual(content, builtIn.Kind, version);
        }

        return template is not null
            ? CreateTemplatedContentVisual(content, template, version, initializedNodes, out appliedTemplate, out obsolete)
            : CreateUntemplatedContentVisual(content, version);
    }

    /// <summary>Creates the visual of content without a template: nothing for a presenter, or the built-in presentation of a content control.</summary>
    /// <param name="content">The captured content.</param>
    /// <param name="version">The content request revision.</param>
    /// <returns>The visual, or null.</returns>
    private UIElement? CreateUntemplatedContentVisual(object? content, ulong version)
    {
        if (_presenter is not null)
        {
            // A presenter whose choice gives no template shows nothing, as in WPF, with the content as its context.
            _ = PreparePresenterContentContext(content, version);
            return null;
        }

        // The generated presenter binds its displayed data while choosing fallback content.
        var contextIsCurrent = !_ownsItemContext || content is UIElement || PreparePresenterContentContext(content, version);
        return contextIsCurrent ? CreateDefaultContentVisual(content) : null;
    }

    /// <summary>Creates the visual of a built-in presenter template, with the content as the context of the presenter as WPF gives it.</summary>
    /// <param name="content">The captured content.</param>
    /// <param name="kind">The kind of the built-in template.</param>
    /// <param name="version">The content request revision.</param>
    /// <returns>The visual, or null for absent content or an abandoned request.</returns>
    private UIElement? CreateBuiltInContentVisual(object? content, BuiltInContentKind kind, ulong version)
    {
        var presenter = _presenter!;
        if (kind == BuiltInContentKind.Element)
        {
            if (!_ownsItemContext)
            {
                presenter.ClearDirectContentContext();
            }

            return version == PresentationVersion ? content as UIElement : null;
        }

        return PreparePresenterContentContext(content, version) ? presenter.CreateBuiltInVisual(kind, content) : null;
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
        if (_presenter is null && canonical)
        {
            return CreateDefaultContentPresenter(content, template, version);
        }

        if (!PreparePresenterContentContext(content, version))
        {
            return null;
        }

        var contentVersion = template.ContentVersion;
        var result = template.CreateContent(content!, instance =>
            InitializeContentTemplateNode(instance, version, template, contentVersion, initializedNodes, canonical));
        if (contentVersion != template.ContentVersion)
        {
            obsolete = true;
            return null;
        }

        appliedTemplate = template;
        return result;
    }

    /// <summary>
    /// Makes the content the data context of a presenter before its template tree is built, as WPF does for every template but the one that
    /// presents an element directly.
    /// </summary>
    /// <param name="content">The captured content item.</param>
    /// <param name="version">The captured content request revision.</param>
    /// <returns>Whether the same content request still owns construction.</returns>
    private bool PreparePresenterContentContext(object? content, ulong version)
    {
        if (_presenter is null)
        {
            return true;
        }

        _element.DataContext = content;
        return version == PresentationVersion && ReferenceEquals(content, ReadContent());
    }

    /// <summary>Composes the presenter required by canonical data template ownership.</summary>
    /// <param name="content">The captured content item.</param>
    /// <param name="template">The selected canonical template.</param>
    /// <param name="version">The content request revision.</param>
    /// <returns>The initialized presenter, or null for an abandoned request.</returns>
    private ContentPresenter? CreateDefaultContentPresenter(object? content, DataTemplate template, ulong version)
    {
        var owner = (ContentControl)_element;
        var presenter = new ContentPresenter { RawTemplatedParent = owner };
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            if (InitializeDefaultContentPresenter(owner, presenter, content, template, version))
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
    /// <param name="owner">The content control that composes the presenter.</param>
    /// <param name="presenter">The provisional default presenter.</param>
    /// <param name="content">The captured content item.</param>
    /// <param name="template">The selected canonical data template.</param>
    /// <param name="version">The captured content request revision.</param>
    /// <returns>Whether initialization still belongs to the original request.</returns>
    private bool InitializeDefaultContentPresenter(ContentControl owner, ContentPresenter presenter, object? content, DataTemplate template, ulong version)
    {
        presenter.SetTemplateOwner(owner);
        if (version != PresentationVersion)
        {
            return false;
        }

        presenter.SetTemplateValue(ContentControl.ContentProperty, content);
        presenter.SetTemplateValue(ContentControl.ContentTemplateProperty, template);
        presenter.Presentation.CreateAndAttachContentVisual(true);
        return version == PresentationVersion;
    }

    /// <summary>Refreshes an existing default presenter without replacing its template identity.</summary>
    /// <param name="version">The current content request revision.</param>
    /// <returns>Whether a retained default presenter handled this presentation.</returns>
    private bool RefreshDefaultContentPresenter(ulong version)
    {
        if (_presenter is not null || HasControlTemplate || UsesComposedContent || _contentVisual is not ContentPresenter presenter ||
            !ReferenceEquals(presenter.RawTemplatedParent, _element))
        {
            return false;
        }

        presenter.SetTemplateOwner((ContentControl)_element);
        if (version != PresentationVersion || !ReferenceEquals(_contentVisual, presenter))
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
            presenter.Presentation.RemoveContentVisual();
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
        if (!ReferenceEquals(presenter.RawTemplatedParent, _element) || ReferenceEquals(_contentVisual, presenter))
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
        if (_presenter is null || version != PresentationVersion || contentVersion != template.ContentVersion ||
            instance is not FrameworkElement { RawTemplatedParent: null } element)
        {
            return;
        }

        element.RawTemplatedParent = _element;
        initializedNodes.Add(element);
        if (!canonical || initializedNodes.Count != 1)
        {
            return;
        }

        _element.ValidateChildAttachment(element);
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
        for (var index = 0; index < initializedNodes.Count; index++)
        {
            var element = initializedNodes[index];
            if (!ReferenceEquals(element.RawTemplatedParent, _element) || IsRetainedContentTemplateNode(element))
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

        return content is null || ReferenceEquals(content, ContentControl.DisconnectedItem) ? null : new TextBlock { Text = GetDefaultContentText(content) };
    }

    /// <summary>Detaches only a visual whose original parent transition still owns retirement.</summary>
    /// <param name="visual">The visual captured before retirement callbacks.</param>
    /// <param name="parentVersion">Its original physical parent revision.</param>
    private void RemoveRetiredContentVisual(UIElement visual, ulong parentVersion)
    {
        if (ReferenceEquals(_contentVisual, visual) || !ReferenceEquals(visual.ParentVisual, _element) || visual.ParentChangeVersion != parentVersion)
        {
            return;
        }

        DetachChild(visual);
    }
}
