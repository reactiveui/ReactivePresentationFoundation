// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Presentation.Tests;

/// <summary>Verifies a change of the scale of a window reaches the window, its visuals and its images as DpiChanged.</summary>
[NotInParallel]
public sealed class DpiChangedRaisingTests
{
    /// <summary>The scale a window moves to.</summary>
    private const double NewScale = 2;

    /// <summary>The dots per inch of the test bitmap.</summary>
    private const double BitmapDpi = 96;

    /// <summary>The bytes of a row of the test bitmap.</summary>
    private const int Stride = 4;

    /// <summary>The size of the box the test image is measured in a second time.</summary>
    private const double LargerBox = 2;

    /// <summary>Verifies the window raises <c>DpiChanged</c> with the old and the new scale, and does not raise it for the same scale.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowRaisesDpiChanged()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var window = new Window { Content = new Border { Width = 1, Height = 1 } };
            window.Show();
            var events = new List<DpiChangedEventArgs>();
            window.DpiChanged += (_, e) => events.Add(e);
            VisualTreeHelper.SetRootDpi(window, new(1, 1));
            var afterSame = events.Count;
            VisualTreeHelper.SetRootDpi(window, new(NewScale, NewScale));
            var dpi = VisualTreeHelper.GetDpi(window);
            window.Close();
            return (afterSame, events.ToArray(), dpi);
        });

        await Assert.That(result.afterSame).IsEqualTo(0);
        await Assert.That(result.Item2.Length).IsEqualTo(1);
        await Assert.That(result.Item2[0].OldDpi.DpiScaleX).IsEqualTo(1.0);
        await Assert.That(result.Item2[0].NewDpi.DpiScaleX).IsEqualTo(NewScale);
        await Assert.That(result.dpi.DpiScaleY).IsEqualTo(NewScale);
    }

    /// <summary>Verifies an image in the window raises its own <c>DpiChanged</c>.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImageRaisesDpiChanged()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var image = new Image { Source = BitmapSource.Create(1, 1, BitmapDpi, BitmapDpi, PixelFormats.Pbgra32, null, new byte[Stride], Stride) };
            var window = new Window { Content = image };
            window.Show();
            window.UpdateLayout();
            var events = new List<DpiChangedEventArgs>();
            image.DpiChanged += (_, e) => events.Add(e);
            VisualTreeHelper.SetRootDpi(window, new(NewScale, NewScale));
            window.Close();
            return events.ToArray();
        });

        await Assert.That(result.Length).IsEqualTo(1);
        await Assert.That(result[0].OldDpi.DpiScaleX).IsEqualTo(1.0);
        await Assert.That(result[0].NewDpi.DpiScaleX).IsEqualTo(NewScale);
    }

    /// <summary>Verifies an image reports the scale it starts with when it is first measured.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImageReportsItsStartingScaleOnTheFirstMeasure()
    {
        var count = await PopupTests.OnUiThread(static _ =>
        {
            var image = new Image();
            var events = 0;
            image.DpiChanged += (_, _) => events++;
            image.Measure(new(1, 1));
            image.Measure(new(LargerBox, LargerBox));
            return events;
        });

        await Assert.That(count).IsEqualTo(1);
    }
}
