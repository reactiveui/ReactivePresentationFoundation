// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Where the trailing white space of a line starts and how much of it there is.</summary>
/// <param name="Segment">The index of the segment where it starts, or the segment count when there is none.</param>
/// <param name="Cluster">The index of the first trailing cluster of that segment.</param>
/// <param name="Length">The number of text source positions.</param>
/// <param name="Width">The width in ideal units.</param>
internal readonly record struct TrailingInfo(int Segment, int Cluster, int Length, int Width);
