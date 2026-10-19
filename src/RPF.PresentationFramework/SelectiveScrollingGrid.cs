// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Lays out a grid whose content can scroll selectively along one or both axes.</summary>
public class SelectiveScrollingGrid : Grid
{
    /// <summary>Identifies the SelectiveScrollingOrientation dependency property.</summary>
    public static readonly DependencyProperty SelectiveScrollingOrientationProperty = DependencyProperty.Register(
        nameof(SelectiveScrollingOrientation),
        typeof(SelectiveScrollingOrientation),
        typeof(SelectiveScrollingGrid),
        new FrameworkPropertyMetadata(SelectiveScrollingOrientation.Both));
}
