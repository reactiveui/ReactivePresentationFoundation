// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>The shaped glyphs of a run of text.</summary>
/// <param name="Baseline">The distance from the top of the text to its baseline.</param>
/// <param name="Runs">The runs, one for each font and direction, from the left of the text to its right.</param>
public sealed record ShapedText(double Baseline, IReadOnlyList<ShapedTextRun> Runs);
