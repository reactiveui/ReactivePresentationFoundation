// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Data;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the converter that shows and hides the scroll buttons of a ribbon.</summary>
public sealed class RibbonScrollButtonVisibilityConverterTests
{
    /// <summary>The extent of the scrolled content.</summary>
    private const double Extent = 300;

    /// <summary>The size of the viewport.</summary>
    private const double Viewport = 100;

    /// <summary>The offset at the end of the content.</summary>
    private const double EndOffset = Extent - Viewport;

    /// <summary>An offset in the middle of the content.</summary>
    private const double MiddleOffset = 50;

    /// <summary>The parameter of the button that scrolls on.</summary>
    private const double End = 100;

    /// <summary>Verifies a button shows while the content can be scrolled its way, and hides at its end of the content.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ButtonShowsWhileItCanScroll()
    {
        object[] results =
        [
            Convert(Visibility.Visible, 0, Extent, Viewport, 0.0),
            Convert(Visibility.Visible, 0, Extent, Viewport, End),
            Convert(Visibility.Visible, EndOffset, Extent, Viewport, End),
            Convert(Visibility.Visible, EndOffset, Extent, Viewport, "0"),
            Convert(Visibility.Visible, MiddleOffset, Extent, Viewport, "100"),
            Convert(Visibility.Visible, 0, Viewport, Viewport, End),
            Convert(Visibility.Collapsed, MiddleOffset, Extent, Viewport, End),
            Convert(Visibility.Hidden, MiddleOffset, Extent, Viewport, "not a number"),
        ];

        await Assert.That(results).IsEquivalentTo(
        [
            (object)Visibility.Collapsed,
            Visibility.Visible,
            Visibility.Collapsed,
            Visibility.Visible,
            Visibility.Visible,
            Visibility.Collapsed,
            Visibility.Collapsed,
            Visibility.Collapsed,
        ]);
    }

    /// <summary>Verifies values and parameters of the wrong kinds give no value, text that is no number fails, and nothing is converted back.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task UnexpectedInputGivesNoValue()
    {
        var converter = new RibbonScrollButtonVisibilityConverter();
        object[] results =
        [
            converter.Convert(null, typeof(Visibility), End, CultureInfo.InvariantCulture),
            converter.Convert([Visibility.Visible, 0.0, Extent], typeof(Visibility), End, CultureInfo.InvariantCulture),
            converter.Convert([true, 0.0, Extent, Viewport], typeof(Visibility), End, CultureInfo.InvariantCulture),
            converter.Convert([Visibility.Visible, 0, Extent, Viewport], typeof(Visibility), End, CultureInfo.InvariantCulture),
            Convert(Visibility.Visible, 0, Extent, Viewport, null),
            Convert(Visibility.Visible, 0, Extent, Viewport, 1),
        ];
        var back = converter.ConvertBack(Visibility.Visible, [typeof(double)], End, CultureInfo.InvariantCulture);

        await Assert.That(results).DoesNotContain(static result => !ReferenceEquals(result, DependencyProperty.UnsetValue));
        await Assert.That(static () => Convert(Visibility.Visible, 0, Viewport, Viewport, "not a number")).Throws<FormatException>();
        await Assert.That(back.Length).IsEqualTo(1);
        await Assert.That(back[0]).IsSameReferenceAs(Binding.DoNothing);
    }

    /// <summary>Converts the state of a scroll viewer.</summary>
    /// <param name="scrollBar">The visibility of the scroll bar.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="extent">The extent.</param>
    /// <param name="viewport">The viewport.</param>
    /// <param name="parameter">The parameter.</param>
    /// <returns>The result of the converter.</returns>
    private static object Convert(Visibility scrollBar, double offset, double extent, double viewport, object? parameter) =>
        new RibbonScrollButtonVisibilityConverter().Convert([scrollBar, offset, extent, viewport], typeof(Visibility), parameter, CultureInfo.InvariantCulture);
}
