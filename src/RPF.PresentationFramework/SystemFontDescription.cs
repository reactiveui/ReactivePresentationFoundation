// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation;

/// <summary>Describes a font of the desktop.</summary>
/// <param name="Family">The name of the font family.</param>
/// <param name="Size">The size in device-independent units, which is the height of the em square in 1/96 inch.</param>
/// <param name="Weight">The weight.</param>
/// <param name="Style">The style.</param>
/// <param name="IsUnderlined">Whether the text is underlined.</param>
/// <param name="IsStrikethrough">Whether the text is struck through.</param>
public readonly record struct SystemFontDescription(
    string Family,
    double Size,
    FontWeight Weight,
    FontStyle Style,
    bool IsUnderlined = false,
    bool IsStrikethrough = false);
