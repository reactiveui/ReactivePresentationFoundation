// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/KeyTipAdorner.cs.
using System.Windows.Controls.Ribbon;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal;

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>The adorner that shows the key tip of an element over the element, at the place the element asked for.</summary>
internal sealed class KeyTipAdorner : Adorner
{
    /// <summary>The number of placements along one axis: three anchors of the key tip at three anchors of the target.</summary>
    private const int PlacementCount = 9;

    /// <summary>The number of anchors of the target along one axis: near edge, center and far edge.</summary>
    private const int TargetAnchorCount = 3;

    /// <summary>The remainder of a placement whose target anchor is the center.</summary>
    private const int TargetCenterAnchor = 1;

    /// <summary>The remainder of a placement whose target anchor is the far edge.</summary>
    private const int TargetFarAnchor = 2;

    /// <summary>The first placement that anchors the center of the key tip.</summary>
    private const int FirstKeyTipCenterPlacement = 3;

    /// <summary>The first placement that anchors the far edge of the key tip.</summary>
    private const int FirstKeyTipFarPlacement = 6;

    /// <summary>The part of an extent that reaches its center.</summary>
    private const double Half = 0.5;

    /// <summary>The distance from the top or the bottom of a ribbon group within which a key tip is moved onto the axis of that edge.</summary>
    private const double RibbonGroupKeyTipAxisNudgeSpace = 15;

    /// <summary>The distance between an edge of a ribbon group and the axis the key tips near it are centered on.</summary>
    private const double RibbonGroupKeyTipAxisOffset = 5;

    /// <summary>The transform that moves the key tip control to its place.</summary>
    private readonly TranslateTransform _keyTipTransform = new(0, 0);

    /// <summary>The placement along the horizontal axis.</summary>
    private readonly KeyTipHorizontalPlacement _horizontalPlacement;

    /// <summary>The placement along the vertical axis.</summary>
    private readonly KeyTipVerticalPlacement _verticalPlacement;

    /// <summary>The distance the key tip is moved to the right of its placement.</summary>
    private readonly double _horizontalOffset;

    /// <summary>The distance the key tip is moved below its placement.</summary>
    private readonly double _verticalOffset;

    /// <summary>The element the key tip is placed at.</summary>
    private readonly UIElement _placementTarget;

    /// <summary>The ribbon group whose top and bottom axes attract the key tip; null when there is none.</summary>
    private readonly RibbonGroup _ownerRibbonGroup;

    /// <summary>The key tip control this adorner shows; null while none is linked.</summary>
    private KeyTipControl _keyTipControl;

    /// <summary>Initializes a new instance of the <see cref="KeyTipAdorner"/> class.</summary>
    /// <param name="adornedElement">The element the adorner belongs to.</param>
    /// <param name="placementTarget">The element the key tip is placed at; null for the adorned element.</param>
    /// <param name="horizontalPlacement">The placement along the horizontal axis.</param>
    /// <param name="verticalPlacement">The placement along the vertical axis.</param>
    /// <param name="horizontalOffset">The distance to move the key tip to the right.</param>
    /// <param name="verticalOffset">The distance to move the key tip down.</param>
    /// <param name="ownerRibbonGroup">The ribbon group whose axes attract the key tip; null for none.</param>
    internal KeyTipAdorner(
        UIElement adornedElement,
        UIElement placementTarget,
        KeyTipHorizontalPlacement horizontalPlacement,
        KeyTipVerticalPlacement verticalPlacement,
        double horizontalOffset,
        double verticalOffset,
        RibbonGroup ownerRibbonGroup)
        : base(adornedElement)
    {
        _placementTarget = placementTarget ?? adornedElement;
        _horizontalPlacement = horizontalPlacement;
        _verticalPlacement = verticalPlacement;
        _horizontalOffset = horizontalOffset;
        _verticalOffset = verticalOffset;
        _ownerRibbonGroup = ownerRibbonGroup;
    }

    /// <summary>Gets the key tip control this adorner shows; null while none is linked.</summary>
    internal KeyTipControl KeyTipControl => _keyTipControl;

    /// <inheritdoc/>
    protected override int VisualChildrenCount => _keyTipControl is null ? 0 : 1;

    /// <summary>Makes a key tip control the visual child of this adorner and gives it the text, the state and the style of an element.</summary>
    /// <param name="keyTipElement">The element the key tip belongs to.</param>
    /// <param name="keyTipControl">The control, which is linked to no adorner.</param>
    internal void LinkKeyTipControl(DependencyObject keyTipElement, KeyTipControl keyTipControl)
    {
        _keyTipControl = keyTipControl;
        keyTipControl.KeyTipAdorner = this;
        keyTipControl.Text = KeyTipService.GetKeyTip(keyTipElement).ToUpper(KeyTipService.GetCultureForElement(keyTipElement));
        keyTipControl.IsEnabled = (bool)keyTipElement.GetValue(IsEnabledProperty);
        var keyTipStyle = KeyTipService.GetKeyTipStyle(keyTipElement);
        keyTipControl.Style = keyTipStyle;
        keyTipControl.RenderTransform = _keyTipTransform;
        if (keyTipStyle is not null || !ApplyRibbonAppearance(keyTipControl))
        {
            keyTipControl.ClearValue(Control.BackgroundProperty);
            keyTipControl.ClearValue(Control.BorderBrushProperty);
            keyTipControl.ClearValue(Control.ForegroundProperty);
        }

        AddVisualChild(keyTipControl);
        EnsureTransformX();
        EnsureTransformY();
    }

    /// <summary>Takes the linked key tip control out of the visual tree again.</summary>
    internal void UnlinkKeyTipControl()
    {
        if (_keyTipControl is null)
        {
            return;
        }

        _keyTipControl.KeyTipAdorner = null;
        RemoveVisualChild(_keyTipControl);
        _keyTipControl = null;
    }

    /// <summary>Places the key tip again along the axes its control changed its size on.</summary>
    /// <param name="e">The change of size.</param>
    internal void OnKeyTipControlSizeChanged(SizeChangedEventArgs e)
    {
        if (e.WidthChanged)
        {
            EnsureTransformX();
        }

        if (!e.HeightChanged)
        {
            return;
        }

        EnsureTransformY();
    }

    /// <summary>Moves a key tip that reaches over an edge of the adorner layer back inside the layer.</summary>
    /// <param name="adornerLayer">The adorner layer this adorner is in.</param>
    internal void NudgeIntoAdornerLayerBoundary(AdornerLayer adornerLayer)
    {
        if (_keyTipControl is not { IsLoaded: true })
        {
            return;
        }

        var adornerOrigin = TranslatePoint(default, adornerLayer);
        var layerRect = new Rect(0, 0, adornerLayer.ActualWidth, adornerLayer.ActualHeight);
        var keyTipRect = new Rect(adornerOrigin.X + _keyTipTransform.X, adornerOrigin.Y + _keyTipTransform.Y, _keyTipControl.ActualWidth, _keyTipControl.ActualHeight);
        if (!layerRect.IntersectsWith(keyTipRect) || layerRect.Contains(keyTipRect))
        {
            return;
        }

        _keyTipTransform.X += GetNudge(keyTipRect.Left, keyTipRect.Right, layerRect.Left, layerRect.Right);
        _keyTipTransform.Y += GetNudge(keyTipRect.Top, keyTipRect.Bottom, layerRect.Top, layerRect.Bottom);
    }

    /// <inheritdoc/>
    protected override Visual GetVisualChild(int index) =>
        index == 0 && _keyTipControl is not null ? _keyTipControl : throw new ArgumentOutOfRangeException(nameof(index));

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size constraint)
    {
        _keyTipControl?.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        return default;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        _keyTipControl?.Arrange(new(_keyTipControl.DesiredSize));
        return finalSize;
    }

    /// <summary>Gets the distance that brings a span that reaches over one end of a range back inside the range.</summary>
    /// <param name="near">The near end of the span.</param>
    /// <param name="far">The far end of the span.</param>
    /// <param name="rangeNear">The near end of the range.</param>
    /// <param name="rangeFar">The far end of the range.</param>
    /// <returns>The distance; zero for a span inside the range.</returns>
    private static double GetNudge(double near, double far, double rangeNear, double rangeFar)
    {
        if (DoubleUtil.LessThan(near, rangeNear))
        {
            return rangeNear - near;
        }

        return DoubleUtil.GreaterThan(far, rangeFar) ? rangeFar - far : 0;
    }

    /// <summary>Gets where a placement puts the near edge of the key tip along one axis, from the near edge of the target.</summary>
    /// <param name="placement">The placement: the anchor of the key tip times three plus the anchor of the target.</param>
    /// <param name="targetExtent">The extent of the target along the axis.</param>
    /// <param name="keyTipExtent">The extent of the key tip along the axis.</param>
    /// <returns>The position; zero for a value that is no placement.</returns>
    private static double GetPlacementPosition(int placement, double targetExtent, double keyTipExtent)
    {
        if (placement is < 0 or >= PlacementCount)
        {
            return 0;
        }

        var position = (placement % TargetAnchorCount) switch
        {
            TargetCenterAnchor => targetExtent * Half,
            TargetFarAnchor => targetExtent,
            _ => 0,
        };
        if (placement >= FirstKeyTipFarPlacement)
        {
            return position - keyTipExtent;
        }

        return placement >= FirstKeyTipCenterPlacement ? position - (keyTipExtent * Half) : position;
    }

    /// <summary>Gives a key tip control the colors of the ribbon of the placement target, or the key tip style of that ribbon.</summary>
    /// <param name="keyTipControl">The control.</param>
    /// <returns>True when the control took the colors of the ribbon, which then stay set.</returns>
    private bool ApplyRibbonAppearance(KeyTipControl keyTipControl)
    {
        if (RibbonControlService.GetRibbon(_placementTarget) is not { } ribbon)
        {
            return false;
        }

        if (KeyTipService.GetKeyTipStyle(ribbon) is { } ribbonStyle)
        {
            keyTipControl.Style = ribbonStyle;
            return false;
        }

        keyTipControl.Background = ribbon.Background;
        keyTipControl.BorderBrush = ribbon.BorderBrush;
        keyTipControl.Foreground = ribbon.Foreground;
        return true;
    }

    /// <summary>Updates the horizontal position of the key tip.</summary>
    private void EnsureTransformX() =>
        _keyTipTransform.X =
            GetPlacementPosition((int)_horizontalPlacement, _placementTarget.RenderSize.Width, _keyTipControl?.ActualWidth ?? 0) + _horizontalOffset;

    /// <summary>Updates the vertical position of the key tip.</summary>
    private void EnsureTransformY()
    {
        var position = GetPlacementPosition((int)_verticalPlacement, _placementTarget.RenderSize.Height, _keyTipControl?.ActualHeight ?? 0) + _verticalOffset;
        _keyTipTransform.Y = NudgeToRibbonGroupAxis(position);
    }

    /// <summary>Moves a key tip that is near the top or the bottom of its ribbon group onto the axis of that edge, where the key tips of a group line up.</summary>
    /// <param name="verticalPosition">The vertical position of the key tip from the top of the placement target.</param>
    /// <returns>The position on the axis, or the same position for a key tip that is near neither edge or has no group.</returns>
    private double NudgeToRibbonGroupAxis(double verticalPosition)
    {
        if (_ownerRibbonGroup?.ItemsPresenter is not { } itemsPresenter)
        {
            return verticalPosition;
        }

        var targetOrigin = _placementTarget.TransformToAncestor(itemsPresenter).Transform(default);
        var keyTipHeight = _keyTipControl?.ActualHeight ?? 0;
        var keyTipTopY = verticalPosition + targetOrigin.Y;
        var keyTipCenterY = keyTipTopY + (keyTipHeight * Half);
        var keyTipBottomY = keyTipTopY + keyTipHeight;
        if (DoubleUtil.LessThan(Math.Abs(keyTipTopY), RibbonGroupKeyTipAxisNudgeSpace))
        {
            return verticalPosition - (keyTipCenterY - RibbonGroupKeyTipAxisOffset);
        }

        return DoubleUtil.LessThan(Math.Abs(itemsPresenter.ActualHeight - keyTipBottomY), RibbonGroupKeyTipAxisNudgeSpace)
            ? verticalPosition - (keyTipCenterY - itemsPresenter.ActualHeight + RibbonGroupKeyTipAxisOffset)
            : verticalPosition;
    }
}
