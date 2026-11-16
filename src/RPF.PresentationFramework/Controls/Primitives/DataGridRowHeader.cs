// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using RPF.Presentation;

namespace System.Windows.Controls.Primitives;

/// <summary>Represents the header of a <see cref="DataGridRow"/>.</summary>
public class DataGridRowHeader : ButtonBase
{
    /// <summary>Identifies the <see cref="IsRowSelected"/> property.</summary>
    public static readonly DependencyProperty IsRowSelectedProperty;

    /// <summary>Identifies the <see cref="SeparatorBrush"/> property.</summary>
    public static readonly DependencyProperty SeparatorBrushProperty =
        DependencyProperty.Register(nameof(SeparatorBrush), typeof(Brush), typeof(DataGridRowHeader), new(null));

    /// <summary>Identifies the <see cref="SeparatorVisibility"/> property.</summary>
    public static readonly DependencyProperty SeparatorVisibilityProperty =
        DependencyProperty.Register(nameof(SeparatorVisibility), typeof(Visibility), typeof(DataGridRowHeader), new(Visibility.Visible));

    /// <summary>Stores the key of the <see cref="IsRowSelected"/> property.</summary>
    private static readonly DependencyPropertyKey IsRowSelectedPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsRowSelected), typeof(bool), typeof(DataGridRowHeader), new FrameworkPropertyMetadata(false));

    /// <summary>Stores the header background.</summary>
    private static readonly Brush HeaderBackground = FrozenBrushes.Create(Color.FromRgb(240, 240, 240));

    /// <summary>Stores the separator color.</summary>
    private static readonly Brush DefaultSeparator = FrozenBrushes.Create(Color.FromRgb(204, 204, 204));

    /// <summary>Initializes static members of the <see cref="DataGridRowHeader"/> class.</summary>
    static DataGridRowHeader()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DataGridRowHeader), new FrameworkPropertyMetadata(typeof(DataGridRowHeader)));
        IsRowSelectedProperty = IsRowSelectedPropertyKey.DependencyProperty;
    }

    /// <summary>Gets a value indicating whether the row of the header is selected.</summary>
    public bool IsRowSelected => (bool)GetValue(IsRowSelectedProperty)!;

    /// <summary>Gets or sets the brush of the separator.</summary>
    public Brush? SeparatorBrush { get => (Brush?)GetValue(SeparatorBrushProperty); set => SetValue(SeparatorBrushProperty, value); }

    /// <summary>Gets or sets the visibility of the separator.</summary>
    public Visibility SeparatorVisibility { get => (Visibility)GetValue(SeparatorVisibilityProperty)!; set => SetValue(SeparatorVisibilityProperty, value); }

    /// <summary>Updates the selected state shown by the header.</summary>
    /// <param name="selected">Whether the row is selected.</param>
    internal void SetRowSelected(bool selected)
    {
        SetValue(IsRowSelectedPropertyKey, selected);
        InvalidateVisual();
    }

    /// <inheritdoc/>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.DataGridRowHeaderAutomationPeer(this);

    /// <inheritdoc/>
    protected override void OnClick()
    {
        base.OnClick();
        DataGridRow.GetRowContainingElement(this)?.SelectFromHeader();
    }

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        if (Template is null)
        {
            drawingContext.DrawRectangle(Background ?? HeaderBackground, null, new(0, 0, RenderSize.Width, RenderSize.Height));
            if (SeparatorVisibility == Visibility.Visible)
            {
                drawingContext.DrawRectangle(SeparatorBrush ?? DefaultSeparator, null, new(0, Math.Max(0, RenderSize.Height - 1), RenderSize.Width, 1));
            }
        }

        base.OnRender(drawingContext);
    }
}
