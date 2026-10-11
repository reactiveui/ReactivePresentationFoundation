// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Specifies horizontal paragraph alignment.</summary>
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public enum TextAlignment
{
    /// <summary>Aligns at the left edge.</summary>
    Left,

    /// <summary>Aligns at the right edge.</summary>
    Right,

    /// <summary>Centers each line.</summary>
    Center,

    /// <summary>Distributes text across the line.</summary>
    Justify,
}
