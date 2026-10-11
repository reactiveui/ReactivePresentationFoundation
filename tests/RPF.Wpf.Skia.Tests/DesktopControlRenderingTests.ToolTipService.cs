// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using RPF.Presentation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks default explanatory text contrast on an automatically created tooltip surface.</summary>
public sealed partial class DesktopControlRenderingTests
{
    /// <summary>A plain attached string paints black glyphs against the default light tooltip face.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ToolTipServicePaintsLegiblePlainStringWithoutActivatingItsSurface()
    {
        const int OwnerWidth = 160;
        const int OwnerHeight = 80;
        const int PointerCoordinate = 5;
        const int BackgroundCoordinate = 3;
        const int InteriorInset = 5;
        const int MinimumGlyphPixels = 10;
        var previousFactory = PresentationRuntime.HostFactory;
        var previousMeasurer = TextServices.Measurer;
        var factory = new PopupHostFactory();
        PresentationRuntime.HostFactory = factory;
        TextServices.Measurer = new SkiaTextMeasurer();
        var target = new Border { Background = Brushes.Red, ToolTip = "Helpful explanation" };
        var owner = new Window { Width = OwnerWidth, Height = OwnerHeight, Content = target };
        try
        {
            owner.Show();
            ToolTipService.SetPlacement(target, PlacementMode.Bottom);
            ToolTipService.SetInitialShowDelay(target, 0);
            PopupPresentationRuntime.NotifyPointerMoved(owner, new(PointerCoordinate, PointerCoordinate));
            var surface = factory.Windows[^1];
            var presenter = await Assert.That(surface.Content).IsTypeOf<ContentPresenter>() ?? throw new InvalidOperationException("Tooltip presenter is missing.");
            var tooltip = await Assert.That(presenter.Content).IsTypeOf<ToolTip>() ?? throw new InvalidOperationException("Tooltip is missing.");
            using var image = Render(surface, (int)Math.Ceiling(surface.Width), (int)Math.Ceiling(surface.Height));
            await Assert.That(presenter.VisualParent).IsSameReferenceAs(surface);
            await Assert.That(tooltip.VisualParent).IsSameReferenceAs(presenter);
            var background = image.GetPixel(BackgroundCoordinate, BackgroundCoordinate);
            var glyphPixels = CountDarkPixels(image, InteriorInset);
            var ownsSurface = ReferenceEquals(surface.Owner, owner);
            var open = ToolTipService.GetIsOpen(target);
            var activation = factory.Hosts[^1].ActivationRequest;
            owner.Close();
            await Assert.That(ownsSurface).IsTrue();
            await Assert.That(open).IsTrue();
            await Assert.That(tooltip.IsOpen).IsFalse();
            await Assert.That(presenter.VisualParent).IsNull();
            await Assert.That(background).IsEqualTo(SKColor.Parse("#F1F2F7"));
            await Assert.That(glyphPixels).IsGreaterThan(MinimumGlyphPixels);
            await Assert.That(activation).IsFalse();
        }
        finally
        {
            try
            {
                owner.Close();
                owner.UpdateLayout();
            }
            finally
            {
                PresentationRuntime.HostFactory = previousFactory;
                TextServices.Measurer = previousMeasurer;
            }
        }
    }
}
