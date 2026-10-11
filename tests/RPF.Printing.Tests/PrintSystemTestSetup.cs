// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing.Spooling;
using System.Windows;
using System.Windows.Media;

namespace RPF.Printing.Tests;

/// <summary>Prepares the services the tests of this assembly share, once, so that tests that run side by side never see them change.</summary>
public static class PrintSystemTestSetup
{
    /// <summary>
    /// Makes the print system of the test process a spooler inside the process, whatever print system the machine has, and registers a
    /// text measurer that needs no fonts, which the layout of the print dialog window asks for.
    /// </summary>
    [Before(Assembly)]
    public static void PrepareSharedServices()
    {
        PrintSpooler.Current = new MemoryPrintSpooler();
        TextServices.Measurer = new FixedTextMeasurer();
    }

    /// <summary>Measures text without fonts: every character is as wide and as high as the font size.</summary>
    private sealed class FixedTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
