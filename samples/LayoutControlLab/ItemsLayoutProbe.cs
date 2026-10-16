// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace RPF.Samples.LayoutControlLab;

/// <summary>Shows inherited item overrides with replacement drawing or actual retained-container layout.</summary>
public class ItemsLayoutProbe : ItemsControl, IContentLayoutProbe
{
    /// <summary>The retained own item in the base-forwarding scene.</summary>
    private readonly Border? _child;

    /// <summary>The requested content size independent of the allocated slot.</summary>
    private Size _extent = new(LayoutSceneGeometry.SmallWidth, LayoutSceneGeometry.SmallHeight);

    /// <summary>Initializes a new instance of the <see cref="ItemsLayoutProbe"/> class with replacement drawing.</summary>
    public ItemsLayoutProbe()
        : this(false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ItemsLayoutProbe"/> class.</summary>
    /// <param name="forwardToBase">Whether the canonical callbacks request default item layout.</param>
    public ItemsLayoutProbe(bool forwardToBase)
    {
        ForwardToBase = forwardToBase;
        if (!forwardToBase)
        {
            return;
        }

        _child = new()
        {
            Width = _extent.Width,
            Height = _extent.Height,
            HorizontalAlignment = HorizontalAlignment.Left,
            Background = Brushes.Blue,
        };
        _ = Items.Add(_child);
    }

    /// <summary>Gets the actual scene control.</summary>
    public Control Element => this;

    /// <summary>Gets or sets the requested size and invalidates actual owner-thread layout.</summary>
    public Size Extent
    {
        get => _extent;
        set
        {
            VerifyAccess();
            if (_extent.Equals(value))
            {
                return;
            }

            _extent = value;
            if (_child is not null)
            {
                _child.Width = value.Width;
                _child.Height = value.Height;
            }

            InvalidateMeasure();
        }
    }

    /// <summary>Gets whether callbacks forward to the real item host.</summary>
    public bool ForwardToBase { get; }

    /// <summary>Gets actual canonical measurement entries.</summary>
    public int MeasureCalls { get; private set; }

    /// <summary>Gets actual canonical arrangement entries.</summary>
    public int ArrangeCalls { get; private set; }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the canonical inherited Control parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the canonical inherited Control parameter name.")]
    protected override Size MeasureOverride(Size constraint)
    {
        MeasureCalls++;
        return ForwardToBase ? base.MeasureOverride(constraint) : _extent;
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the canonical inherited Control parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the canonical inherited Control parameter name.")]
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        ArrangeCalls++;
        return ForwardToBase ? base.ArrangeOverride(arrangeBounds) : _extent;
    }

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        if (ForwardToBase)
        {
            base.OnRender(drawingContext);
            return;
        }

        drawingContext.DrawRectangle(Brushes.Red, null, new(0, 0, RenderSize.Width, RenderSize.Height));
    }
}
