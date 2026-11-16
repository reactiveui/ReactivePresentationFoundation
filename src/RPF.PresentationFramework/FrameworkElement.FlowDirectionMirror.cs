// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/FrameworkElement.cs.
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows;

/// <content>The mirror transform that applies where the flow direction differs from the one of the visual parent.</content>
public partial class FrameworkElement
{
    /// <summary>Stores whether the last arrange mirrored this element because its flow direction differs from the one of its visual parent.</summary>
    private bool _isMirrored;

    /// <summary>Gets whether the last arrange mirrored this element because its flow direction differs from the one of its visual parent.</summary>
    internal bool IsMirrored => _isMirrored;

    /// <summary>Gets whether glyphs are drawn mirrored: every right-to-left element is, by its own mirror or an ancestor's, since the root flows left to right.</summary>
    internal override bool IsMirroredForText => FlowDirection == FlowDirection.RightToLeft;

    /// <summary>Gets whether the mirror transform applies between a parent and an element with the given flow directions.</summary>
    /// <param name="parentFlowDirection">The flow direction above where the transform goes.</param>
    /// <param name="flowDirection">The flow direction below where the transform goes.</param>
    /// <returns>Whether the directions differ.</returns>
    internal static bool ApplyMirrorTransform(FlowDirection parentFlowDirection, FlowDirection flowDirection) =>
        (parentFlowDirection == FlowDirection.LeftToRight && flowDirection == FlowDirection.RightToLeft) ||
        (parentFlowDirection == FlowDirection.RightToLeft && flowDirection == FlowDirection.LeftToRight);

    /// <summary>Gets whether an element is mirrored because its flow direction differs from the one of its visual parent.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether the mirror transform applies.</returns>
    internal static bool ShouldApplyMirrorTransform(FrameworkElement element)
    {
        var parentFlowDirection = FlowDirection.LeftToRight;
        if (VisualTreeHelper.GetParent(element) is { } parentVisual)
        {
            parentFlowDirection = GetFlowDirectionFromVisual(parentVisual);
        }
        else if (element.Parent is FrameworkContentElement parentContent)
        {
            parentFlowDirection = (FlowDirection)parentContent.GetValue(FlowDirectionProperty)!;
        }
        else if (element.Parent is FrameworkElement parentElement && parentElement is IContentHost)
        {
            parentFlowDirection = parentElement.FlowDirection;
        }

        return ApplyMirrorTransform(parentFlowDirection, element.FlowDirection);
    }

    /// <summary>Swaps the left and right arrow keys of an element that flows right to left, as the key handlers of WPF do.</summary>
    /// <param name="key">The physical key.</param>
    /// <param name="flowDirection">The flow direction of the element that handles the key.</param>
    /// <returns>The key as seen along the flow direction.</returns>
    internal static Key ToLogicalHorizontalKey(Key key, FlowDirection flowDirection) => flowDirection != FlowDirection.RightToLeft
        ? key
        : key switch
        {
            Key.Left => Key.Right,
            Key.Right => Key.Left,
            _ => key,
        };

    /// <summary>Gets the flow direction of the nearest framework element at or above a visual.</summary>
    /// <param name="visual">The visual to start at.</param>
    /// <returns>The flow direction.</returns>
    private static FlowDirection GetFlowDirectionFromVisual(DependencyObject visual)
    {
        for (DependencyObject? current = visual; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (current is FrameworkElement element)
            {
                return element.FlowDirection;
            }

            // A visual that hosts content elements can carry a local value of its own.
            if (current.ReadLocalValue(FlowDirectionProperty) is FlowDirection local)
            {
                return local;
            }
        }

        return FlowDirection.LeftToRight;
    }

    /// <summary>Gets the matrix that mirrors this element about its vertical center line, as of the last arrange.</summary>
    /// <returns>The mirror matrix, or null when the element is not mirrored.</returns>
    private Matrix? GetMirrorMatrix() => _isMirrored ? new Matrix(-1, 0, 0, 1, RenderSize.Width, 0) : null;

    /// <summary>Determines whether the arrange mirrors this element and returns the mirror matrix.</summary>
    /// <returns>The mirror matrix, or null when the element is not mirrored.</returns>
    private Matrix? UpdateMirrorState()
    {
        _isMirrored = ShouldApplyMirrorTransform(this);
        return GetMirrorMatrix();
    }
}
