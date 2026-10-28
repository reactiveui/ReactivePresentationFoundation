// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Settles pending native-style layout while the temporary text backend remains available.</summary>
internal static class LayoutTestServices
{
    /// <summary>Flushes queued work and always restores the previous backend, preserving callback failures.</summary>
    /// <param name="previous">The backend saved before the test's temporary installation.</param>
    internal static void RestoreMeasurer(ITextMeasurer? previous)
    {
        try
        {
            new UIElement().UpdateLayout();
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }
}
