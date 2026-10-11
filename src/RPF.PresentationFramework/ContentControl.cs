// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Displays a visual, a data template, or text content.</summary>
public class ContentControl : Control
{
    /// <summary>Identifies the content property.</summary>
    public static readonly DependencyProperty ContentProperty = DependencyProperty.Register(nameof(Content), typeof(object), typeof(ContentControl));

    /// <summary>Identifies the content template property.</summary>
    public static readonly DependencyProperty ContentTemplateProperty = DependencyProperty.Register(nameof(ContentTemplate), typeof(DataTemplate), typeof(ContentControl));

    /// <summary>Stores the current content visual.</summary>
    private UIElement? _contentVisual;

    /// <summary>Stores whether content needs to be recreated.</summary>
    private bool _contentDirty = true;

    /// <summary>Gets or sets the displayed content.</summary>
    public object? Content { get => GetValue(ContentProperty); set => SetValue(ContentProperty, value); }

    /// <summary>Gets or sets the template used to display data content.</summary>
    public DataTemplate? ContentTemplate { get => (DataTemplate?)GetValue(ContentTemplateProperty); set => SetValue(ContentTemplateProperty, value); }

    /// <summary>Gets or sets whether a derived control composes its own content presenter.</summary>
    internal bool UsesComposedContent { get; set; }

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
            RemoveContentVisual();
            _contentVisual = CreateContentVisual();

            if (_contentVisual is not null)
            {
                AddChildVisual(_contentVisual);
            }

            _contentDirty = false;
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
        else
        {
            _contentVisual?.Arrange(new(
                Padding.Left,
                Padding.Top,
                Math.Max(0, finalSize.Width - Padding.Left - Padding.Right),
                Math.Max(0, finalSize.Height - Padding.Top - Padding.Bottom)));
        }
    }

    /// <summary>Invalidates content when its data or template changes.</summary>
    /// <param name="args">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
    {
        base.OnPropertyChanged(args);
        if (args.Property != ContentProperty && args.Property != ContentTemplateProperty && args.Property != TemplateProperty)
        {
            return;
        }

        RemoveContentVisual();
        _contentDirty = true;
        if (UsesComposedContent)
        {
            InvalidateVisual();
            return;
        }

        AttachDirectContent();
        InvalidateVisual();
    }

    /// <summary>Attaches direct visual content before resource and binding resolution.</summary>
    private void AttachDirectContent()
    {
        if (Template is not null || ContentTemplate is not null || Content is not UIElement visual)
        {
            return;
        }

        _contentVisual = visual;
        AddChildVisual(visual);
        _contentDirty = false;
    }

    /// <summary>Creates the visual representation of content.</summary>
    /// <returns>The generated visual.</returns>
    private UIElement? CreateContentVisual()
    {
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

        return Content is null ? null : new TextBlock { Text = Content.ToString() ?? string.Empty, FontSize = FontSize, Foreground = Foreground };
    }

    /// <summary>Detaches the previous content tree.</summary>
    private void RemoveContentVisual()
    {
        if (_contentVisual is null)
        {
            return;
        }

        RemoveChildVisual(_contentVisual);
        _contentVisual = null;
    }
}
