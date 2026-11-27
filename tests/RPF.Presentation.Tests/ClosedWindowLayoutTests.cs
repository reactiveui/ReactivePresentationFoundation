// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
namespace RPF.Presentation.Tests;

/// <summary>Verifies that layout work a closed window left behind is not done by the next window the thread shows.</summary>
public sealed class ClosedWindowLayoutTests
{
    /// <summary>The extent of the elements.</summary>
    private const double Extent = 20;

    /// <summary>Verifies a measure request of a closed window is dropped, and a window shown again is laid out.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClosedWindowDoesNotLayOutWhileAnotherWindowIsShown()
    {
        var counts = await PopupTests.OnUiThread(static factory =>
        {
            _ = factory;
            var probe = new MeasureProbe { Width = Extent, Height = Extent };
            var first = new Window { Content = probe };
            first.Show();
            probe.InvalidateMeasure();
            first.Close();
            var afterClose = probe.Measures;
            var second = new Window { Content = new Border { Width = Extent, Height = Extent } };
            second.Show();
            var afterOther = probe.Measures;
            second.Close();

            var again = new MeasureProbe { Width = Extent, Height = Extent };
            var shown = new Window { Content = again };
            shown.Show();
            var measuredWhenShown = again.Measures > 0;
            shown.Close();
            return (afterClose, afterOther, measuredWhenShown);
        });

        await Assert.That(counts.afterOther).IsEqualTo(counts.afterClose);
        await Assert.That(counts.measuredWhenShown).IsTrue();
    }

    /// <summary>An element that counts how often it was measured.</summary>
    private sealed class MeasureProbe : FrameworkElement
    {
        /// <summary>Gets the number of measurements.</summary>
        internal int Measures { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            Measures++;
            return new(Extent, Extent);
        }
    }
}
#endif
