// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Supplies the portable measurement service; native replay uses WPF's built-in formatter.</summary>
public sealed partial class UIElementStandaloneInvalidationTests
{
    /// <summary>The process-wide text backend restored after each independent oracle.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic metrics without changing any native validity assertion.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new Measurer();
    }

    /// <summary>Restores the original process-wide text backend.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Measures the empty text consumer without requiring a platform text backend.</summary>
    private sealed class Measurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
