// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Provides deterministic text layout for browser container tests.</summary>
internal sealed class BrowserTestTextMeasurer : ITextMeasurer
{
    /// <inheritdoc/>
    public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
}
