// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Defines the TextTrimming values.</summary>
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public enum TextTrimming
{
    /// <summary>Identifies None.</summary>
    None = 0,

    /// <summary>Identifies CharacterEllipsis.</summary>
    CharacterEllipsis = 1,

    /// <summary>Identifies WordEllipsis.</summary>
    WordEllipsis = 2,
}
