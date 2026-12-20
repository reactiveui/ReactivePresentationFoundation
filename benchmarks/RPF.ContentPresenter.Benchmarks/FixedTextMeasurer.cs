// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace RPF.ContentPresenter.Benchmarks;

/// <summary>Measures text with fixed metrics, so that the benchmark measures layout rather than a font engine.</summary>
internal sealed class FixedTextMeasurer : ITextMeasurer
{
    /// <inheritdoc/>
    public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
}
