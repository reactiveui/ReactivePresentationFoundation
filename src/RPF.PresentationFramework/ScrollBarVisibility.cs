// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Specifies scrolling and scrollbar visibility.</summary>
public enum ScrollBarVisibility
{
    /// <summary>Disables scrolling in the corresponding direction.</summary>
    Disabled,
    /// <summary>Displays a scrollbar when content exceeds the viewport.</summary>
    Auto,
    /// <summary>Allows scrolling without displaying a scrollbar.</summary>
    Hidden,
    /// <summary>Always displays a scrollbar.</summary>
    Visible,
}
