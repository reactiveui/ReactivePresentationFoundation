// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>The character and the face traits a font fallback lookup is for.</summary>
/// <param name="CodePoint">The Unicode scalar value.</param>
/// <param name="LanguageTag">The IETF language tag of the text, or null.</param>
/// <param name="Style">The requested style.</param>
/// <param name="Weight">The requested weight.</param>
/// <param name="Stretch">The requested stretch.</param>
internal readonly record struct FallbackQuery(int CodePoint, string? LanguageTag, FontStyle Style, FontWeight Weight, FontStretch Stretch);
