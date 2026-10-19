// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls.Primitives;

/// <summary>Places a bullet element beside the child content of the decorator.</summary>
public class BulletDecorator : Decorator
{
    /// <summary>Identifies the Background dependency property.</summary>
    public static readonly DependencyProperty BackgroundProperty = DependencyProperty.Register(
        nameof(Background),
        typeof(Brush),
        typeof(BulletDecorator),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>The number of children the decorator can hold: the bullet and the child.</summary>
    private const int MaxChildCount = 2;

    /// <summary>Stores the bullet element that is laid out before the child.</summary>
    private UIElement? _bullet;

    /// <summary>Gets or sets the brush painted behind the bullet and child.</summary>
    public Brush? Background { get => (Brush?)GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }

    /// <summary>Gets or sets the bullet element laid out at the leading edge.</summary>
    public UIElement? Bullet
    {
        get => _bullet;
        set
        {
            if (ReferenceEquals(_bullet, value))
            {
                return;
            }

            if (_bullet is not null)
            {
                RemoveVisualChild(_bullet);
            }

            _bullet = value;
            if (_bullet is not null)
            {
                AddVisualChild(_bullet);
            }

            InvalidateMeasure();
        }
    }

    /// <summary>Gets the bullet and child as logical children.</summary>
    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            var items = new List<object>(MaxChildCount);
            if (_bullet is not null)
            {
                items.Add(_bullet);
            }

            if (RetainedChild is not null)
            {
                items.Add(RetainedChild);
            }

            return items.GetEnumerator();
        }
    }

    /// <summary>Gets the declared visual child count, including the bullet when present.</summary>
    protected override int VisualChildrenCount => (_bullet is null ? 0 : 1) + (RetainedChild is null ? 0 : 1);

    /// <summary>Gets the bullet at index zero and then the child.</summary>
    /// <param name="index">The visual child index.</param>
    /// <returns>The requested visual child.</returns>
    protected override Visual GetVisualChild(int index)
    {
        if (_bullet is not null && index == 0)
        {
            return _bullet;
        }

        var child = RetainedChild;
        if (child is not null && index == (_bullet is null ? 0 : 1))
        {
            return child;
        }

        throw new ArgumentOutOfRangeException(nameof(index));
    }

    /// <summary>Measures the bullet at its desired size and the child in the remaining width.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The combined desired size.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Decorator override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Decorator override parameter name.")]
    protected override Size MeasureOverride(Size constraint)
    {
        var bulletSize = default(Size);
        if (_bullet is not null)
        {
            _bullet.Measure(constraint);
            bulletSize = _bullet.DesiredSize;
        }

        var child = RetainedChild;
        child?.Measure(new(Math.Max(0, constraint.Width - bulletSize.Width), constraint.Height));
        var childSize = child?.DesiredSize ?? default;
        return new(bulletSize.Width + childSize.Width, Math.Max(bulletSize.Height, childSize.Height));
    }

    /// <summary>Places the bullet at the leading edge and gives the child the remaining width.</summary>
    /// <param name="arrangeSize">The allocated size.</param>
    /// <returns>The arranged size.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Decorator override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Decorator override parameter name.")]
    protected override Size ArrangeOverride(Size arrangeSize)
    {
        double bulletWidth = 0;
        if (_bullet is not null)
        {
            bulletWidth = _bullet.DesiredSize.Width;
            _bullet.Arrange(new(0, 0, bulletWidth, _bullet.DesiredSize.Height));
        }

        RetainedChild?.Arrange(new(bulletWidth, 0, Math.Max(0, arrangeSize.Width - bulletWidth), arrangeSize.Height));
        return arrangeSize;
    }

    /// <summary>Paints the background behind the bullet and child.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (Background is null)
        {
            return;
        }

        drawingContext.DrawRectangle(Background, null, new(0, 0, RenderSize.Width, RenderSize.Height));
    }
}
