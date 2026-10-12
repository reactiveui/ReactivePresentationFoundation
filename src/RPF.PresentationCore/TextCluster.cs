// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Describes one shaped cluster of UTF-16 text.</summary>
/// <param name = "Start">The first UTF-16 offset.</param>
/// <param name = "Length">The UTF-16 length.</param>
/// <param name = "X">The visual horizontal position.</param>
/// <param name = "Width">The cluster advance width.</param>
/// <param name = "IsRightToLeft">Whether logical positions run from right to left.</param>
public readonly record struct TextCluster(int Start, int Length, double X, double Width, bool IsRightToLeft);
