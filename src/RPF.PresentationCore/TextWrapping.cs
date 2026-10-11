// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Specifies whether text wraps at the available width.</summary>
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public enum TextWrapping
{
    /// <summary>Wraps words and permits an unbreakable word to overflow.</summary>
    WrapWithOverflow,

    /// <summary>Preserves explicit line breaks only.</summary>
    NoWrap,

    /// <summary>Wraps words and breaks oversized words at text element boundaries.</summary>
    Wrap,
}
