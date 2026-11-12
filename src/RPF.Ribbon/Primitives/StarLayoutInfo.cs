// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>Represents the star layout info.</summary>
public class StarLayoutInfo : DependencyObject
{
    /// <summary>Identifies the allocated star width dependency property.</summary>
    public static readonly DependencyProperty AllocatedStarWidthProperty = DependencyProperty.Register(nameof(AllocatedStarWidth), typeof(double), typeof(StarLayoutInfo));

    /// <summary>Identifies the requested star max width dependency property.</summary>
    public static readonly DependencyProperty RequestedStarMaxWidthProperty = DependencyProperty.Register(nameof(RequestedStarMaxWidth), typeof(double), typeof(StarLayoutInfo));

    /// <summary>Identifies the requested star min width dependency property.</summary>
    public static readonly DependencyProperty RequestedStarMinWidthProperty = DependencyProperty.Register(nameof(RequestedStarMinWidth), typeof(double), typeof(StarLayoutInfo));

    /// <summary>Identifies the requested star weight dependency property.</summary>
    public static readonly DependencyProperty RequestedStarWeightProperty = DependencyProperty.Register(nameof(RequestedStarWeight), typeof(double), typeof(StarLayoutInfo));

    /// <summary>Gets or sets the allocated star width.</summary>
    public double AllocatedStarWidth
    {
        get => (double)GetValue(AllocatedStarWidthProperty);
        set => SetValue(AllocatedStarWidthProperty, value);
    }

    /// <summary>Gets or sets the requested star max width.</summary>
    public double RequestedStarMaxWidth
    {
        get => (double)GetValue(RequestedStarMaxWidthProperty);
        set => SetValue(RequestedStarMaxWidthProperty, value);
    }

    /// <summary>Gets or sets the requested star min width.</summary>
    public double RequestedStarMinWidth
    {
        get => (double)GetValue(RequestedStarMinWidthProperty);
        set => SetValue(RequestedStarMinWidthProperty, value);
    }

    /// <summary>Gets or sets the requested star weight.</summary>
    public double RequestedStarWeight
    {
        get => (double)GetValue(RequestedStarWeightProperty);
        set => SetValue(RequestedStarWeightProperty, value);
    }
}
