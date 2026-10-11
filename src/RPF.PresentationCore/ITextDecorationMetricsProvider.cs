// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Media;

/// <summary>Supplies resolved font decoration metrics for portable text rendering.</summary>
public interface ITextDecorationMetricsProvider
{
    /// <summary>Measures the requested font's underline and strikethrough strokes.</summary>
    /// <param name="fontSize">The font size in device-independent units.</param>
    /// <param name="typeface">The requested font face.</param>
    /// <returns>Resolved font metrics in device-independent units.</returns>
    TextDecorationMetrics MeasureDecorationMetrics(double fontSize, Typeface typeface);
}
