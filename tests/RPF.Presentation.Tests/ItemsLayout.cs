// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>
/// Lays an items control out, so that a virtualizing items panel generates the containers of its items as it does in WPF.
/// The layout registers a text measurer when none is registered, because items show text.
/// </summary>
internal static class ItemsLayout
{
    /// <summary>The width and height of the space an items control is laid out in.</summary>
    private const double Space = 400;

    /// <summary>Measures and arranges an element in a fixed space.</summary>
    /// <param name="element">The element.</param>
    internal static void Run(UIElement element)
    {
        TextServices.Measurer ??= new BrowserTestTextMeasurer();
        element.Measure(new(Space, Space));
        element.Arrange(new(0, 0, Space, Space));
    }
}
