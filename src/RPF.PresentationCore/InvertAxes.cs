// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.TextFormatting;

/// <summary>Defines the InvertAxes text and font values.</summary>
[Flags]
public enum InvertAxes
{
    /// <summary>Identifies None.</summary>
    None = 0,

    /// <summary>Identifies Horizontal.</summary>
    Horizontal = 1,

    /// <summary>Identifies Vertical.</summary>
    Vertical = 2,

    /// <summary>Identifies Both.</summary>
    Both = Horizontal | Vertical,
}
