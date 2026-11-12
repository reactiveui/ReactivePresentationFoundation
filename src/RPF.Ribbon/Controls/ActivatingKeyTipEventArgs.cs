// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Represents the activating key tip event args.</summary>
public class ActivatingKeyTipEventArgs : RoutedEventArgs
{
    /// <summary>Gets or sets the key tip horizontal offset.</summary>
    public double KeyTipHorizontalOffset { get; set; }

    /// <summary>Gets or sets the key tip horizontal placement.</summary>
    public KeyTipHorizontalPlacement KeyTipHorizontalPlacement { get; set; }

    /// <summary>Gets or sets the key tip vertical offset.</summary>
    public double KeyTipVerticalOffset { get; set; }

    /// <summary>Gets or sets the key tip vertical placement.</summary>
    public KeyTipVerticalPlacement KeyTipVerticalPlacement { get; set; }

    /// <summary>Gets or sets the key tip visibility.</summary>
    public Visibility KeyTipVisibility { get; set; }

    /// <summary>Gets or sets the placement target.</summary>
    public UIElement PlacementTarget { get; set; }
}
