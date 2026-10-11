// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Specifies how <c>System.Windows.Controls.ToolBar</c> items are placed in the main toolbar panel and in the overflow panel.</summary>
public enum OverflowMode
{
    /// <summary>Item moves between the main panel and overflow panel, depending on the available space.</summary>
    AsNeeded = 0,

    /// <summary>Item is permanently placed in the overflow panel.</summary>
    Always = 1,

    /// <summary>Item is never allowed to overflow.</summary>
    Never = 2,
}
