// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Ribbon.Tests;

/// <summary>Prepares the services the tests of this assembly share, once, so that tests that run side by side never see them change.</summary>
public static class RibbonTestSetup
{
    /// <summary>The width of a character and the height of a line for the text of every test.</summary>
    internal const double CharacterSize = 10;

    /// <summary>Registers a text measurer that needs no fonts, which the layout of labels asks for.</summary>
    [Before(Assembly)]
    public static void PrepareSharedServices() => TextServices.Measurer = new FixedTextMeasurer();

    /// <summary>Measures text without fonts: every character is as wide and as high as the font size.</summary>
    private sealed class FixedTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
