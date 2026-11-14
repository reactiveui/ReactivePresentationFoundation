// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows;
using System.Windows.Media;
using TUnit.Core;
using TUnit.Core.Interfaces;

namespace RPF.Presentation.Tests;

/// <summary>Scopes deterministic portable text measurement to calendar presentation tests.</summary>
public sealed class CalendarPresentationTestExecutor : ITestExecutor
{
    /// <inheritdoc/>
    public async ValueTask ExecuteTest(TestContext context, Func<ValueTask> action)
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new CalendarTextMeasurer();
        try
        {
            await action();
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Measures a deterministic average-width glyph without a native font backend.</summary>
    private sealed class CalendarTextMeasurer : ITextMeasurer
    {
        /// <summary>The average glyph width relative to its em size.</summary>
        private const double GlyphWidth = 0.5;

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize * GlyphWidth, fontSize);
    }
}
#endif
