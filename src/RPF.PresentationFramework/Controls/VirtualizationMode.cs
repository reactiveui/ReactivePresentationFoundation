// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Specifies the method the <c>System.Windows.Controls.VirtualizingStackPanel</c> uses to manage virtualizing its child items.</summary>
public enum VirtualizationMode
{
    /// <summary>Create and discard the item containers.</summary>
    Standard = 0,

    /// <summary>Reuse the item containers.</summary>
    Recycling = 1,
}
