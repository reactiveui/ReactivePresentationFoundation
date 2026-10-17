// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary> Specifies the type of unit that is used by the <c>System.Windows.Controls.VirtualizingPanel.CacheLength</c> attached property. </summary>
public enum VirtualizationCacheLengthUnit
{
    /// <summary> The <c>System.Windows.Controls.VirtualizingPanel.CacheLength</c> is measured in terms of device-independent units (1/96th inch per unit). </summary>
    Pixel = 0,

    /// <summary> The <c>System.Windows.Controls.VirtualizingPanel.CacheLength</c> is measured in terms of the items that are displayed in the panel. </summary>
    Item = 1,

    /// <summary> The <c>System.Windows.Controls.VirtualizingPanel.CacheLength</c> is measured in terms of a page, which is equal to the size of the panel's viewport. </summary>
    Page = 2,
}
