// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/ActivatingKeyTipEventArgs.cs.
using System.Windows.Controls.Ribbon;

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Provides the data of the event that lets an element place or hide its key tip before the key tip is shown.</summary>
public class ActivatingKeyTipEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="ActivatingKeyTipEventArgs"/> class: a visible key tip centered on its element.</summary>
    public ActivatingKeyTipEventArgs()
    {
        RoutedEvent = KeyTipService.ActivatingKeyTipEvent;
        KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter;
        KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipCenterAtTargetCenter;
        KeyTipVisibility = Visibility.Visible;
    }

    /// <summary>Gets or sets how the key tip is placed horizontally against the placement target.</summary>
    public KeyTipHorizontalPlacement KeyTipHorizontalPlacement { get; set; }

    /// <summary>Gets or sets how the key tip is placed vertically against the placement target.</summary>
    public KeyTipVerticalPlacement KeyTipVerticalPlacement { get; set; }

    /// <summary>Gets or sets the element the key tip is placed against; null for the element that has the key tip.</summary>
    public UIElement PlacementTarget { get; set; }

    /// <summary>Gets or sets the horizontal distance of the key tip from its placement.</summary>
    /// <exception cref="ArgumentException">The value is infinite or not a number.</exception>
    public double KeyTipHorizontalOffset
    {
        get;
        set => field = double.IsFinite(value) ? value : throw new ArgumentException(RibbonStrings.InvalidKeyTipOffset);
    }

    /// <summary>Gets or sets the vertical distance of the key tip from its placement.</summary>
    /// <exception cref="ArgumentException">The value is infinite or not a number.</exception>
    public double KeyTipVerticalOffset
    {
        get;
        set => field = double.IsFinite(value) ? value : throw new ArgumentException(RibbonStrings.InvalidKeyTipOffset);
    }

    /// <summary>Gets or sets whether the key tip is shown, hidden with its place kept, or left out.</summary>
    public Visibility KeyTipVisibility { get; set; }

    /// <summary>Gets or sets the ribbon group that owns the element, which a collapsed group uses to place the key tip.</summary>
    internal RibbonGroup OwnerRibbonGroup { get; set; }

    /// <inheritdoc/>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget) => ((ActivatingKeyTipEventHandler)genericHandler)(genericTarget, this);
}
