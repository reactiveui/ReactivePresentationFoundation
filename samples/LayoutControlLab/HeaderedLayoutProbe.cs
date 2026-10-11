// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace RPF.Samples.LayoutControlLab;

/// <summary>Shows canonical replacement drawing or actual retained header and item layout.</summary>
public class HeaderedLayoutProbe : HeaderedItemsControl, IContentLayoutProbe
{
    /// <summary>The independent fixed header height in the base-forwarding scene.</summary>
    internal const int HeaderHeight = 4;

    /// <summary>The retained header, present even when application code replaces default layout.</summary>
    private readonly Border _header = new()
    {
        Width = LayoutSceneGeometry.SmallWidth,
        Height = HeaderHeight,
        HorizontalAlignment = HorizontalAlignment.Left,
        Background = Brushes.Green,
    };

    /// <summary>The retained own item in the base-forwarding scene.</summary>
    private readonly Border? _child;

    /// <summary>The requested content size independent of the allocated slot.</summary>
    private Size _extent = new(LayoutSceneGeometry.SmallWidth, LayoutSceneGeometry.SmallHeight);

    /// <summary>Initializes a new instance of the <see cref="HeaderedLayoutProbe"/> class with replacement drawing.</summary>
    public HeaderedLayoutProbe()
        : this(false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="HeaderedLayoutProbe"/> class.</summary>
    /// <param name="forwardToBase">Whether the canonical callbacks request default header layout.</param>
    public HeaderedLayoutProbe(bool forwardToBase)
    {
        ForwardToBase = forwardToBase;

        // A plain headered items control takes the theme style of an items control, which shows no header, as in WPF; the probe keeps
        // RPF's presentation of the header and the items without a template.
        OverridesDefaultStyle = true;
        Header = _header;
        if (!forwardToBase)
        {
            return;
        }

        _child = new()
        {
            Width = _extent.Width,
            Height = _extent.Height - HeaderHeight,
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
            _header.Width = value.Width;
            if (_child is not null)
            {
                _child.Width = value.Width;
                _child.Height = value.Height - HeaderHeight;
            }

            InvalidateMeasure();
        }
    }

    /// <summary>Gets whether callbacks forward to the real header and item hosts.</summary>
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
