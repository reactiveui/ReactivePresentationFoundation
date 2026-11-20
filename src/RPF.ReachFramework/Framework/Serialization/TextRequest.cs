// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using RPF.Media;

namespace System.Windows.Xps.Serialization;

/// <summary>A run of text a drawing command draws.</summary>
/// <param name="Text">The text.</param>
/// <param name="Foreground">The brush of the text.</param>
/// <param name="FontSize">The font size.</param>
/// <param name="Typeface">The font face, or null for plain text drawn without a face.</param>
/// <param name="Options">The direction and features the text is shaped with.</param>
/// <param name="Origin">The top left of the text.</param>
internal readonly record struct TextRequest(string Text, Brush Foreground, double FontSize, Typeface? Typeface, TextShapingOptions Options, Point Origin);
