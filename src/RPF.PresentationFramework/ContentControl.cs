// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides content control behavior.</summary>
public class ContentControl : Control
{
    /// <summary>Stores the content visual.</summary>
    private UIElement? _contentVisual;

    /// <summary>Gets or sets the content.</summary>
    public object? Content
    {
        get => field;
        set
        {
            if (_contentVisual is not null)
            {
                RemoveChildVisual(_contentVisual);
            }

            field = value;
            _contentVisual = value as UIElement;
            if (_contentVisual is not null)
            {
                AddChildVisual(_contentVisual);
            }

            InvalidateVisual();
        }
    }

    /// <summary>Performs the measure core operation.</summary>
    /// <param name = "availableSize">The availableSize value.</param>
    /// <returns>The operation result.</returns>
    protected override Size MeasureCore(Size availableSize)
    {
        if (Template is not null)
        {
            return base.MeasureCore(availableSize);
        }

        if (_contentVisual is null && Content is not null)
        {
            _contentVisual = new TextBlock
            {
                Text = Content.ToString() ?? string.Empty,
                FontSize = FontSize,
                Foreground = Foreground
            };
            AddChildVisual(_contentVisual);
        }

        _contentVisual?.Measure(availableSize);
        return _contentVisual?.DesiredSize ?? new();
    }

    /// <summary>Performs the arrange core operation.</summary>
    /// <param name = "finalSize">The finalSize value.</param>
    protected override void ArrangeCore(Size finalSize)
    {
        if (Template is not null)
        {
            base.ArrangeCore(finalSize);
        }
        else
        {
            _contentVisual?.Arrange(new(0, 0, finalSize.Width, finalSize.Height));
        }
    }
}
