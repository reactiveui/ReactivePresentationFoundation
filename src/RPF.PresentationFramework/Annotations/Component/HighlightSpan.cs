// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Annotations.Component;

/// <summary>A run of characters that a highlight covers, in the offsets of the text that a text box displays.</summary>
/// <param name="Start">The offset of the first character.</param>
/// <param name="End">The offset after the last character.</param>
/// <param name="Brush">The brush that fills the characters.</param>
internal readonly record struct HighlightSpan(int Start, int End, Brush Brush);
