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

    /// <summary>Stores the shared marker for disconnected item content.</summary>
    internal static readonly object DisconnectedItem = new DisconnectedItemValue();

    /// <summary>Stores the current content visual.</summary>
    private UIElement? _contentVisual;

    /// <summary>Stores whether content needs to be recreated.</summary>
    private bool _contentDirty = true;

    /// <summary>Fences content production against actual property changes during a reentrant factory.</summary>
    private ulong _contentChangeVersion;

    /// <summary>Stores whether item preparation owns the current content.</summary>
    private bool _ownsItemContent;

    /// <summary>Stores the last content assigned by item preparation.</summary>
    private object? _preparedItem;

    /// <summary>Stores the template assigned by item preparation.</summary>
    private DataTemplate? _preparedItemTemplate;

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

    /// <summary>Gets or sets whether a derived control composes its own content presenter.</summary>
    internal bool UsesComposedContent { get; set; }

    /// <summary>Gets whether the default adapter consumes owner content alignment.</summary>
    internal virtual bool UsesDefaultContentAlignment => true;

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
    internal void PrepareItemContent(object? item, DataTemplate? template)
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
        if (!_contentDirty || ContentTemplate is null || Template is not null || UsesComposedContent)
        {
            return;
        }

        CreateAndAttachContentVisual(false);
    }

    /// <summary>Measures the displayed content.</summary>
    /// <param name="availableSize">The available space.</param>
    /// <returns>The required size.</returns>
    protected override Size MeasureCore(Size availableSize)
    {
        if (Template is not null)
        {
            RemoveContentVisual();
            _contentDirty = true;
            return base.MeasureCore(availableSize);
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
    protected override void ArrangeCore(Size finalSize)
    {
        if (Template is not null)
        {
            base.ArrangeCore(finalSize);
        }
        else if (UsesDefaultContentAlignment)
        {
            ArrangeDefaultContent(_contentVisual, new(0, 0, finalSize.Width, finalSize.Height));
        }
        else
        {
            ArrangeContentSlot(_contentVisual, new(0, 0, finalSize.Width, finalSize.Height), HorizontalAlignment.Stretch, VerticalAlignment.Stretch);
        }
    }

    /// <summary>Invalidates content when its data or template changes.</summary>
    /// <param name="args">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
    {
        var contentChanged = args.Property == ContentProperty || args.Property == ContentTemplateProperty || args.Property == TemplateProperty;
        if (contentChanged)
        {
            _contentChangeVersion = unchecked(_contentChangeVersion + 1);
        }

        var version = _contentChangeVersion;
        base.OnPropertyChanged(args);
        InvalidateDefaultContentAlignment(args.Property);
        if (!contentChanged || version != _contentChangeVersion)
        {
            return;
        }

        RemoveContentVisual();
        if (version != _contentChangeVersion)
        {
            return;
        }

        _contentDirty = true;
        if (UsesComposedContent)
        {
            InvalidateVisual();
            return;
        }

        AttachDirectContent();
        InvalidateVisual();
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
        if (Template is not null || ContentTemplate is not null || Content is not UIElement visual)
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
        var version = _contentChangeVersion;
        if (removeExisting)
        {
            RemoveContentVisual();
        }

        if (version != _contentChangeVersion)
        {
            return;
        }

        var visual = CreateContentVisual();
        if (version != _contentChangeVersion)
        {
            return;
        }

        if (visual is not null)
        {
            ValidateChildAttachment(visual);
        }

        _contentVisual = visual;
        _contentDirty = false;
        if (visual is null)
        {
            return;
        }

        AttachInitializedContent(visual);
    }

    /// <summary>Creates the visual representation of content.</summary>
    /// <returns>The generated visual.</returns>
    private UIElement? CreateContentVisual()
    {
        if (ReferenceEquals(Content, DisconnectedItem))
        {
            return null;
        }

        var template = ContentTemplate;
        if (template is null && Content is not null && Content is not UIElement)
        {
            template = TryFindResource(Content.GetType()) as DataTemplate;
        }

        if (template is not null)
        {
            return template.CreateContent(Content);
        }

        if (Content is UIElement visual)
        {
            return visual;
        }

        return Content is null || ReferenceEquals(Content, DisconnectedItem) ? null : new TextBlock { Text = Content.ToString() ?? string.Empty };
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
        RemoveChildVisual(visual);
    }

    /// <summary>Represents item content disconnected from its source.</summary>
    private sealed class DisconnectedItemValue
    {
        /// <inheritdoc/>
        public override string ToString() => "{DisconnectedItem}";
    }
}
