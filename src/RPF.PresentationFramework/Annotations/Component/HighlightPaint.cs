// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Annotations.Component;

/// <summary>A highlight of the highlight layer with the colour it is drawn in now.</summary>
/// <param name="Owner">The highlight.</param>
/// <param name="Color">The colour that fills its text.</param>
internal readonly record struct HighlightPaint(IHighlightRange Owner, Color Color);
