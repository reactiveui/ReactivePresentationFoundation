// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ContentPresenter.cs.
namespace System.Windows.Controls;

/// <summary>Displays the content of a <see cref="ContentControl"/>, or content supplied directly, through a chosen data template.</summary>
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public partial class ContentPresenter : FrameworkElement
{
    /// <summary>Identifies the <see cref="Content"/> property.</summary>
    public static readonly DependencyProperty ContentProperty = ContentControl.ContentProperty.AddOwner(
        typeof(ContentPresenter),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Identifies the <see cref="ContentTemplate"/> property.</summary>
    public static readonly DependencyProperty ContentTemplateProperty = ContentControl.ContentTemplateProperty.AddOwner(
        typeof(ContentPresenter),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure, OnContentTemplateChanged));

    /// <summary>Identifies the <see cref="ContentTemplateSelector"/> property.</summary>
    public static readonly DependencyProperty ContentTemplateSelectorProperty = ContentControl.ContentTemplateSelectorProperty.AddOwner(
        typeof(ContentPresenter),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure, OnContentTemplateSelectorChanged));

    /// <summary>Identifies the <see cref="ContentStringFormat"/> property.</summary>
    public static readonly DependencyProperty ContentStringFormatProperty = DependencyProperty.Register(
        nameof(ContentStringFormat),
        typeof(string),
        typeof(ContentPresenter),
        new FrameworkPropertyMetadata(null, OnContentStringFormatChanged));

    /// <summary>Stores the content presentation, created when the presenter first presents content.</summary>
    private ContentPresentation? _presentation;

    /// <summary>Stores whether the content follows its template owner.</summary>
    private bool _usesOwnerContent;

    /// <summary>Stores whether owner selection has been initialized.</summary>
    private bool _ownerInitialized;

    /// <summary>Fences content copies across genuine owner callbacks.</summary>
    private ulong _templateOwnerVersion;

    /// <summary>Initializes a new instance of the <see cref="ContentPresenter"/> class with a local data context, as every WPF presenter has one.</summary>
    public ContentPresenter() => DataContext = null;

    /// <summary>Gets or sets the content.</summary>
#nullable disable annotations
    public object Content
#nullable restore annotations
    {
        get => GetValue(ContentControl.ContentProperty);
        set => SetValue(ContentControl.ContentProperty, value);
    }

    /// <summary>Gets or sets the template that presents the content.</summary>
#nullable disable annotations
    public DataTemplate ContentTemplate
#nullable restore annotations
    {
        get => (DataTemplate)GetValue(ContentControl.ContentTemplateProperty);
        set => SetValue(ContentControl.ContentTemplateProperty, value);
    }

    /// <summary>Gets or sets the selector of the template that presents the content.</summary>
#nullable disable annotations
    public DataTemplateSelector ContentTemplateSelector
#nullable restore annotations
    {
        get => (DataTemplateSelector)GetValue(ContentControl.ContentTemplateSelectorProperty);
        set => SetValue(ContentControl.ContentTemplateSelectorProperty, value);
    }

    /// <summary>Gets or sets the composite format of the content when it is shown as text.</summary>
    [Bindable(true)]
#nullable disable annotations
    public string ContentStringFormat
#nullable restore annotations
    {
        get => (string)GetValue(ContentStringFormatProperty);
        set => SetValue(ContentStringFormatProperty, value);
    }

    /// <summary>Gets the content presentation, created on first use.</summary>
    internal ContentPresentation Presentation => _presentation ??= new(this);

    /// <summary>Gets the content presentation when it exists.</summary>
    internal ContentPresentation? ExistingPresentation => _presentation;

    /// <summary>Gets whether this presenter shows the content of the control it presents for, which belongs to whoever supplied it to that control.</summary>
    internal bool PresentsOwnerContent => _usesOwnerContent;

    /// <summary>Gets the template that actually generated the current retained data visual.</summary>
    internal DataTemplate? AppliedContentTemplate => _presentation?.AppliedContentTemplate;

    /// <summary>Gets the current presentation authority.</summary>
    internal ulong ContentPresentationVersion => _presentation?.PresentationVersion ?? 0;

    /// <summary>Gets whether projection is continuing a certified content write after its public hook.</summary>
    internal bool IsCommittedContentProjection => _presentation?.IsCommittedContentProjection == true;

    /// <summary>Checks whether this presenter still retains a generated root.</summary>
    /// <param name="root">The generated root.</param>
    /// <returns>Whether the root is the retained content visual.</returns>
    internal bool RetainsContentVisual(FrameworkElement root) => _presentation?.RetainsContentVisual(root) == true;

    /// <summary>Removes a visual child that the presentation retires.</summary>
    /// <param name="child">The child.</param>
    internal void DetachPresentationChild(Visual child) => RemoveChildVisual(child);

    /// <summary>Detaches the content visual, as a presenter of a retired template does so that the next template can present the same element.</summary>
    internal void ReleaseContentVisual() => _presentation?.RemoveContentVisual();

    /// <summary>Finds a name only in the currently retained visual generated by a data template.</summary>
    /// <param name="template">The data template definition.</param>
    /// <param name="name">The instance name.</param>
    /// <param name="associated">Whether the retained presentation uses this definition.</param>
    /// <returns>The named instance, or null.</returns>
    internal object? FindDataTemplateName(DataTemplate template, string name, out bool associated)
    {
        associated = false;
        return _presentation?.FindDataTemplateName(template, name, out associated);
    }

    /// <summary>Assigns context owned by the item generator.</summary>
    /// <param name="item">The represented item.</param>
    internal void PrepareItemContext(object? item) => Presentation.PrepareItemContext(item);

    /// <summary>Releases context owned by the item generator.</summary>
    internal void ClearItemContext() => Presentation.ClearItemContext();

    /// <summary>Assigns item content while preserving independent local values.</summary>
    /// <param name="item">The item.</param>
    /// <param name="template">The presentation template.</param>
    /// <param name="templateSelector">The presentation template selector.</param>
    internal void PrepareItemContent(object? item, DataTemplate? template, DataTemplateSelector? templateSelector) =>
        Presentation.PrepareItemContent(item, template, templateSelector);

    /// <summary>Disconnects content assigned by item preparation.</summary>
    internal void ClearItemContent() => _presentation?.ClearItemContent();

    /// <summary>Creates explicit item template content before replacing committed containers.</summary>
    internal void StageItemVisual() => Presentation.StageItemVisual();

    /// <summary>Continues presentation only while this request still owns its visual production.</summary>
    /// <param name="version">The captured presentation revision.</param>
    internal virtual void RefreshContentVisual(ulong version) => Presentation.RefreshContentVisual(version);

    /// <summary>Realizes the canonical or built-in template of the content at the public template application boundary.</summary>
    /// <returns>Whether this call installed a current template root.</returns>
    internal override bool ApplyTemplateCore() => Presentation.ApplyPresenterTemplate();

    /// <summary>Applies content from the template owner.</summary>
    /// <param name="owner">The template owner.</param>
    internal void SetTemplateOwner(Control owner)
    {
        _templateOwnerVersion = unchecked(_templateOwnerVersion + 1);
        var version = _templateOwnerVersion;
        if (!_ownerInitialized)
        {
            _usesOwnerContent = !HasLocalValue(ContentControl.ContentProperty) && !HasTemplateValue(ContentControl.ContentProperty);
            _ownerInitialized = true;
        }

        if (!_usesOwnerContent || ReadOwnerContent(owner, ContentSource) is not { } ownerContent)
        {
            return;
        }

        ApplyOwnerContent(ownerContent, owner, version);
    }

    /// <summary>Measures the content, creating its visual from the chosen template first when the template is not current.</summary>
    /// <param name="availableSize">The available space.</param>
    /// <returns>The desired size of the content.</returns>
    internal virtual Size MeasureControlContent(Size availableSize)
    {
        var presentation = Presentation;
        presentation.EnsurePresenterVisual();
        var child = presentation.ContentVisual;
        if (child is null)
        {
            return default;
        }

        child.Measure(availableSize);
        return child.DesiredSize;
    }

    /// <summary>Arranges the content in the whole space of the presenter.</summary>
    /// <param name="finalSize">The final size.</param>
    /// <returns>The same size.</returns>
    internal virtual Size ArrangeControlContent(Size finalSize)
    {
        _presentation?.ContentVisual?.Arrange(new(0, 0, finalSize.Width, finalSize.Height));
        return finalSize;
    }

    /// <summary>Reserves cleanup and request authority for a content write.</summary>
    /// <param name="args">The attempted effective property transition.</param>
    /// <returns>The retained content scope, or null for another property.</returns>
    internal sealed override object? PreparePropertyPublication(DependencyPropertyChangedEventArgs args) =>
        ReferenceEquals(args.Property, ContentControl.ContentProperty) ? Presentation.PreparePublication(args) : null;

    /// <summary>Establishes the authority of a content write.</summary>
    /// <param name="args">The pending effective content transition.</param>
    /// <param name="token">The exact prepared attempt.</param>
    internal sealed override void EnterPropertyCommit(DependencyPropertyChangedEventArgs args, object token) => Presentation.EnterCommit(token);

    /// <summary>Continues presentation after a content write.</summary>
    /// <param name="args">The attempted effective property transition.</param>
    /// <param name="token">The exact prepared scope.</param>
    /// <param name="committed">Whether this invocation actually wrote effective storage.</param>
    internal sealed override void ReleasePropertyPublication(DependencyPropertyChangedEventArgs args, object token, bool committed) =>
        Presentation.ReleasePublication(args, token, committed);

    /// <summary>Measures the single child of the presenter, as WPF measures an element with a single child.</summary>
    /// <param name="availableSize">The available space.</param>
    /// <returns>The desired size of the child.</returns>
    protected override Size MeasureOverride(Size availableSize) => MeasureControlContent(availableSize);

    /// <summary>Arranges the single child of the presenter in the whole space, as WPF arranges an element with a single child.</summary>
    /// <param name="finalSize">The final size.</param>
    /// <returns>The same size.</returns>
    protected override Size ArrangeOverride(Size finalSize) => ArrangeControlContent(finalSize);

    /// <summary>Presents the content again when its template, selector or string format changes.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        var property = e.Property;
        var presentationChanged = property == ContentControl.ContentTemplateProperty || property == ContentControl.ContentTemplateSelectorProperty ||
            property == ContentStringFormatProperty || (property == ContentControl.ContentProperty && ReferenceEquals(e.OldValue, e.NewValue));
        if (!presentationChanged)
        {
            base.OnPropertyChanged(e);
            return;
        }

        var presentation = Presentation;
        var version = presentation.AdvancePresentation();
        base.OnPropertyChanged(e);
        if (version != presentation.PresentationVersion)
        {
            return;
        }

        RefreshContentVisual(version);
    }

    /// <summary>Copies the content contract while the owner request remains current.</summary>
    /// <param name="content">The content the owner supplies for the content source of this presenter.</param>
    /// <param name="owner">The template owner.</param>
    /// <param name="version">The captured owner revision.</param>
    private void ApplyOwnerContent(OwnerContent content, Control owner, ulong version)
    {
        SetTemplateValue(ContentControl.ContentProperty, content.Content);
        if (!IsCurrentOwner(owner, version))
        {
            return;
        }

        SetTemplateValue(ContentControl.ContentTemplateProperty, content.Template);
        if (!IsCurrentOwner(owner, version))
        {
            return;
        }

        SetTemplateValue(ContentControl.ContentTemplateSelectorProperty, content.TemplateSelector);
        if (!IsCurrentOwner(owner, version))
        {
            return;
        }

        SetTemplateValue(ContentStringFormatProperty, content.StringFormat);
    }

    /// <summary>Checks the actual templated parent and the latest copy revision.</summary>
    /// <param name="owner">The captured template owner.</param>
    /// <param name="version">The captured copy revision.</param>
    /// <returns>Whether this copy still owns its continuation.</returns>
    private bool IsCurrentOwner(Control owner, ulong version) =>
        version == _templateOwnerVersion && ReferenceEquals(RawTemplatedParent, owner);
}
