// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using RPF.Presentation;

namespace RPF.UIAutomationClient.Tests;

/// <summary>Prepares the services the tests of this assembly share, once, before any window is shown.</summary>
public static class UiaTestSetup
{
    /// <summary>Gets the factory that presents the windows of the tests without operating system windows.</summary>
    internal static UiaWindowHostFactory Hosts { get; } = new();

    /// <summary>Registers a text measurer that needs no fonts and the window hosts of the tests.</summary>
    [Before(Assembly)]
    public static void PrepareSharedServices()
    {
        TextServices.Measurer = new FixedTextMeasurer();
        PresentationRuntime.HostFactory = Hosts;
    }

    /// <summary>Measures text without fonts: every character is as wide and as high as the font size.</summary>
    private sealed class FixedTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
