// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using RPF.Presentation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies transient control content through its independent owned raster surface.</summary>
public sealed partial class DesktopControlRenderingTests
{
    /// <summary>A tooltip paints on its owned surface while the target's pixels stay intact.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ToolTipPaintsOwnedContentAndClosesWithItsOwner()
    {
        const int OwnerWidth = 160;
        const int OwnerHeight = 80;
        const int TipWidth = 40;
        const int TipHeight = 20;
        const int CenterX = TipWidth / 2;
        const int CenterY = TipHeight / 2;
        var previous = PresentationRuntime.HostFactory;
        var factory = new PopupHostFactory();
        PresentationRuntime.HostFactory = factory;
        var target = new Border { Background = Brushes.Red };
        var owner = new Window { Width = OwnerWidth, Height = OwnerHeight, Content = target };
        var content = new Border { Width = TipWidth, Height = TipHeight, Background = Brushes.Blue };
        var tip = new ToolTip { Content = content, PlacementTarget = target, Placement = PlacementMode.Bottom };
        try
        {
            owner.Show();
            using var before = Render(owner, OwnerWidth, OwnerHeight);
            tip.IsOpen = true;
            var surface = factory.Windows[^1];
            var presenter = await Assert.That(surface.Content).IsTypeOf<ContentPresenter>() ?? throw new InvalidOperationException("Popup presenter is missing.");
            using var tooltip = Render(surface, TipWidth, TipHeight);
            using var after = Render(owner, OwnerWidth, OwnerHeight);
            var ownsSurface = ReferenceEquals(surface.Owner, owner);
            var ownsPresenter = ReferenceEquals(presenter.VisualParent, surface);
            var ownsTip = ReferenceEquals(tip.VisualParent, presenter);

            // The content sits in the content presenter inside the border of the theme template of the tool tip.
            var ownsContent = ReferenceEquals(content.VisualParent?.VisualParent?.VisualParent, tip);
            var pixel = tooltip.GetPixel(CenterX, CenterY);
            var unchanged = CountDifferentPixels(before, after);
            owner.Close();
            await Assert.That(ownsSurface).IsTrue();
            await Assert.That(ownsPresenter).IsTrue();
            await Assert.That(ownsTip).IsTrue();
            await Assert.That(ownsContent).IsTrue();
            await Assert.That(pixel).IsEqualTo(SKColors.Blue);
            await Assert.That(unchanged).IsEqualTo(0);
            await Assert.That(tip.IsOpen).IsFalse();
            await Assert.That(surface.IsVisible).IsFalse();
            await Assert.That(presenter.VisualParent).IsNull();
            await Assert.That(tip.VisualParent).IsSameReferenceAs(presenter);
        }
        finally
        {
            tip.IsOpen = false;
            owner.Close();
            PresentationRuntime.HostFactory = previous;
        }
    }

    /// <summary>Replacing an open popup child replaces actual pixels and releases the old visual.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PopupChildReplacementPaintsNewContentWithoutRecreatingItsSurface()
    {
        const int OwnerWidth = 160;
        const int OwnerHeight = 80;
        const int ChildWidth = 40;
        const int ChildHeight = 20;
        const int CenterX = ChildWidth / 2;
        const int CenterY = ChildHeight / 2;
        const int ExpectedWindowCount = 2;
        var previous = PresentationRuntime.HostFactory;
        var factory = new PopupHostFactory();
        PresentationRuntime.HostFactory = factory;
        var target = new Border { Background = Brushes.White };
        var owner = new Window { Width = OwnerWidth, Height = OwnerHeight, Content = target };
        var oldContent = new Border { Width = ChildWidth, Height = ChildHeight, Background = Brushes.Red };
        var newContent = new Border { Width = ChildWidth, Height = ChildHeight, Background = Brushes.Blue };
        var popup = new Popup { Child = oldContent, PlacementTarget = target, Placement = PlacementMode.Bottom };
        try
        {
            owner.Show();
            popup.IsOpen = true;
            var surface = factory.Windows[^1];
            var presenter = await Assert.That(surface.Content).IsTypeOf<ContentPresenter>() ?? throw new InvalidOperationException("Popup presenter is missing.");
            using var before = Render(surface, ChildWidth, ChildHeight);
            popup.Child = newContent;
            using var after = Render(surface, ChildWidth, ChildHeight);
            await Assert.That(before.GetPixel(CenterX, CenterY)).IsEqualTo(SKColors.Red);
            await Assert.That(after.GetPixel(CenterX, CenterY)).IsEqualTo(SKColors.Blue);
            await Assert.That(factory.Windows.Count).IsEqualTo(ExpectedWindowCount);
            await Assert.That(surface.Owner).IsSameReferenceAs(owner);
            await Assert.That(oldContent.VisualParent).IsNull();
            await Assert.That(presenter.VisualParent).IsSameReferenceAs(surface);
            await Assert.That(presenter.Content).IsSameReferenceAs(newContent);
            await Assert.That(newContent.VisualParent).IsSameReferenceAs(presenter);
            owner.Close();
            await Assert.That(popup.IsOpen).IsFalse();
            await Assert.That(presenter.VisualParent).IsNull();
            await Assert.That(newContent.VisualParent).IsSameReferenceAs(presenter);
        }
        finally
        {
            popup.IsOpen = false;
            owner.Close();
            PresentationRuntime.HostFactory = previous;
        }
    }

    /// <summary>Creates transient-capable desktop hosts without native windows.</summary>
    private sealed class PopupHostFactory : IPresentationHostFactory
    {
        /// <summary>Gets the created surfaces.</summary>
        public List<Window> Windows { get; } = [];

        /// <summary>Gets the created geometry-capable hosts.</summary>
        public List<PopupHost> Hosts { get; } = [];

        /// <summary>Creates a geometry-capable host.</summary>
        /// <param name="window">The requested surface.</param>
        /// <returns>The host.</returns>
        public IWindowHost Create(Window window)
        {
            Windows.Add(window);
            var host = new PopupHost();
            Hosts.Add(host);
            return host;
        }
    }

    /// <summary>Supplies fixed screen geometry and independent popup positioning.</summary>
    private sealed class PopupHost : IPopupWindowHost
    {
        /// <summary>The desktop work area width.</summary>
        private const int DesktopWidth = 800;

        /// <summary>The desktop work area height.</summary>
        private const int DesktopHeight = 600;

        /// <summary>Gets whether the host is open.</summary>
        public bool IsOpen { get; private set; } = true;

        /// <summary>Gets or sets the requested topmost state.</summary>
        public bool Topmost { get; set; }

        /// <summary>Gets the current screen origin.</summary>
        public Point ClientOrigin { get; private set; }

        /// <summary>Gets the usable screen rectangle.</summary>
        public Rect WorkArea => new(0, 0, DesktopWidth, DesktopHeight);

        /// <summary>Gets the last explicit activation request, if any.</summary>
        public bool? ActivationRequest { get; private set; }

        /// <summary>Applies a transient client origin.</summary>
        /// <param name="bounds">The requested screen rectangle.</param>
        /// <param name="activate">The activation request.</param>
        public void ConfigurePopup(Rect bounds, bool activate)
        {
            ClientOrigin = new(bounds.X, bounds.Y);
            ActivationRequest = activate;
        }

        /// <summary>Closes the host.</summary>
        public void Dispose() => IsOpen = false;

        /// <summary>Accepts presentation invalidation.</summary>
        public void Invalidate()
        {
        }

        /// <summary>Accepts a native pump request.</summary>
        public void Pump()
        {
        }

        /// <summary>Accepts presentation.</summary>
        public void Show()
        {
        }
    }
}
