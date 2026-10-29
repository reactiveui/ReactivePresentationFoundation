// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides the inherited direction of framework content.</summary>
public partial class FrameworkElement
{
    /// <summary>Identifies the inherited flow direction attached property.</summary>
#nullable disable annotations
    public static readonly DependencyProperty FlowDirectionProperty =
#nullable restore annotations
        DependencyProperty.RegisterAttached(
            nameof(FlowDirection),
            typeof(FlowDirection),
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(
                FlowDirection.LeftToRight,
                FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsParentArrange,
                OnFlowDirectionChanged,
                CoerceFlowDirection),
            IsValidFlowDirection);

    /// <summary>Gets or sets the content flow direction.</summary>
    [Localizability(LocalizationCategory.None)]
    public FlowDirection FlowDirection { get => (FlowDirection)GetValue(FlowDirectionProperty)!; set => SetValue(FlowDirectionProperty, value); }

    /// <summary>Reads the inherited direction from an object.</summary>
    /// <param name="element">The object to query.</param>
    /// <returns>The effective flow direction.</returns>
#nullable disable annotations
    public static FlowDirection GetFlowDirection(DependencyObject element)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(element);
        return (FlowDirection)element.GetValue(FlowDirectionProperty)!;
    }

    /// <summary>Sets the direction on an object.</summary>
    /// <param name="element">The object to update.</param>
    /// <param name="value">The requested direction.</param>
#nullable disable annotations
    public static void SetFlowDirection(DependencyObject element, FlowDirection value)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(FlowDirectionProperty, value);
    }

    /// <summary>Invalidates presentation when the effective direction changes.</summary>
    /// <param name="owner">The property owner.</param>
    /// <param name="args">The effective value change.</param>
    private static void OnFlowDirectionChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        if (owner is not FrameworkElement element)
        {
            return;
        }

        element.InvalidateVisual();
    }

    /// <summary>Invalidates layout when the inherited direction is reevaluated.</summary>
    /// <param name="owner">The property owner.</param>
    /// <param name="value">The requested value.</param>
    /// <returns>The unchanged direction.</returns>
    private static object CoerceFlowDirection(DependencyObject owner, object value)
    {
        if (owner is FrameworkElement element)
        {
            element.InvalidateArrange();
            element.InvalidateVisual();
        }

        return value;
    }

    /// <summary>Checks the two defined native directions.</summary>
    /// <param name="value">The requested direction.</param>
    /// <returns>Whether the direction is supported.</returns>
    private static bool IsValidFlowDirection(object value) => value is FlowDirection.LeftToRight or FlowDirection.RightToLeft;
}
