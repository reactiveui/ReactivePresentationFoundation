// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Documents;

/// <summary>The part of one glyph run element or one image that an annotation highlights, with the brush that fills it.</summary>
/// <param name="Highlight">The highlighted rectangle.</param>
/// <param name="Fill">The brush.</param>
internal sealed record FixedAnnotationHighlight(FixedHighlight Highlight, Brush Fill);
