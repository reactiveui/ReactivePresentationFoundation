// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace RPF.Samples.LayoutControlLab;

/// <summary>Forwards canonical hooks to a real, automatically created portable control template.</summary>
public class TemplateProbeControl : Control
{
    /// <summary>Initializes a new instance of the <see cref="TemplateProbeControl"/> class.</summary>
    public TemplateProbeControl()
    {
        Child = new()
        {
            Width = LayoutSceneGeometry.SmallWidth,
            Height = LayoutSceneGeometry.SmallHeight,
            Background = Brushes.Blue,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        Template = new()
        {
            Factory = _ =>
            {
                FactoryCalls++;
                return Child;
            },
        };
    }

    /// <summary>Gets the exact child returned by the retained template factory.</summary>
    public Border Child { get; }

    /// <summary>Gets the actual canonical measurement count.</summary>
    public int MeasureCalls { get; private set; }

    /// <summary>Gets the actual canonical arrangement count.</summary>
    public int ArrangeCalls { get; private set; }

    /// <summary>Gets the actual template-factory invocation count.</summary>
    public int FactoryCalls { get; private set; }

    /// <summary>Gets the actual template-application notification count.</summary>
    public int ApplicationCalls { get; private set; }

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        ApplicationCalls++;
        base.OnApplyTemplate();
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the WPF Control parameter name against the older inherited RPF slot.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the WPF Control parameter name against the older inherited RPF slot.")]
    protected override Size MeasureOverride(Size constraint)
    {
        MeasureCalls++;
        return base.MeasureOverride(constraint);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the WPF Control parameter name against the older inherited RPF slot.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the WPF Control parameter name against the older inherited RPF slot.")]
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        ArrangeCalls++;
        return base.ArrangeOverride(arrangeBounds);
    }
}
