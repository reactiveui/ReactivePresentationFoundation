// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace RPF.Samples.LayoutControlLab;

/// <summary>Draws real control content using the ordinary WPF layout override contract.</summary>
public class LayoutProbeControl : Control
{
    /// <summary>Stores the content size independently of its allocated layout slot.</summary>
    private Size _extent = new(LayoutSceneGeometry.SmallWidth, LayoutSceneGeometry.SmallHeight);

    /// <summary>Gets or sets the requested content size and invalidates owner-thread layout.</summary>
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
            InvalidateMeasure();
        }
    }

    /// <summary>Gets the actual canonical measurement count.</summary>
    public int MeasureCalls { get; private set; }

    /// <summary>Gets the actual canonical arrangement count.</summary>
    public int ArrangeCalls { get; private set; }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the WPF Control parameter name against the older inherited RPF slot.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the WPF Control parameter name against the older inherited RPF slot.")]
    protected override Size MeasureOverride(Size constraint)
    {
        MeasureCalls++;
        return _extent;
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the WPF Control parameter name against the older inherited RPF slot.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the WPF Control parameter name against the older inherited RPF slot.")]
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        ArrangeCalls++;
        return _extent;
    }

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext) =>
        drawingContext.DrawRectangle(Brushes.Red, null, new(0, 0, RenderSize.Width, RenderSize.Height));
}
