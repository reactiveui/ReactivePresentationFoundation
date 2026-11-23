// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the opening animation of a transparent popup.</summary>
[NotInParallel]
public sealed class PopupAnimationTests
{
    /// <summary>The extent of the placement target.</summary>
    private const double TargetExtent = 20;

    /// <summary>The width of the popup child.</summary>
    private const double ChildWidth = 40;

    /// <summary>The height of the popup child.</summary>
    private const double ChildHeight = 30;

    /// <summary>The time that the test waits for the closing fade to end.</summary>
    private const int FadeWaitMilliseconds = 400;

    /// <summary>Verifies a fade animates the opacity of the root of the surface while the popup opens and releases it when the closing fade has ended.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FadeAnimatesTheOpacityOfTheRoot()
    {
        var result = await PopupAnimationCloseTests.OnManualTime(static advance =>
        {
            var (owner, popup, child) = Create(PopupAnimation.Fade, true);
            popup.IsOpen = true;
            var root = (UIElement)child.VisualParent!;
            var animated = root.HasAnimatedProperties;
            popup.IsOpen = false;
            advance(FadeWaitMilliseconds);
            var released = root.HasAnimatedProperties;
            owner.Close();
            return (animated, released);
        });

        await Assert.That(result.animated).IsTrue();
        await Assert.That(result.released).IsFalse();
    }

    /// <summary>Verifies a popup that is not transparent opens without animation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpaquePopupDoesNotAnimate()
    {
        var animated = await PopupTests.OnUiThread(static _ =>
        {
            var (owner, popup, child) = Create(PopupAnimation.Fade, false);
            popup.IsOpen = true;
            var root = (UIElement)child.VisualParent!;
            var value = root.HasAnimatedProperties;
            popup.IsOpen = false;
            owner.Close();
            return value;
        });

        await Assert.That(animated).IsFalse();
    }

    /// <summary>Verifies a transparent popup without an animation opens without animation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoneDoesNotAnimate()
    {
        var animated = await PopupTests.OnUiThread(static _ =>
        {
            var (owner, popup, child) = Create(PopupAnimation.None, true);
            popup.IsOpen = true;
            var root = (UIElement)child.VisualParent!;
            var value = root.HasAnimatedProperties;
            popup.IsOpen = false;
            owner.Close();
            return value;
        });

        await Assert.That(animated).IsFalse();
    }

    /// <summary>Verifies a slide and a scroll animate a translation of the content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SlideAndScrollTranslateTheContent()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var (slideOwner, slide, slideChild) = Create(PopupAnimation.Slide, true);
            slide.IsOpen = true;
            var slideTransform = ((UIElement)slideChild.VisualParent!).RenderTransform as TranslateTransform;
            var slideAnimated = slideTransform!.HasAnimatedProperties;
            slide.IsOpen = false;
            slideOwner.Close();

            var (scrollOwner, scroll, scrollChild) = Create(PopupAnimation.Scroll, true);
            scroll.IsOpen = true;
            var scrollTransform = ((UIElement)scrollChild.VisualParent!).RenderTransform as TranslateTransform;
            var scrollAnimated = scrollTransform!.HasAnimatedProperties;
            scroll.IsOpen = false;
            scrollOwner.Close();
            return (slideAnimated, scrollAnimated);
        });

        await Assert.That(result.slideAnimated).IsTrue();
        await Assert.That(result.scrollAnimated).IsTrue();
    }

    /// <summary>Creates an owner window with a popup on a target.</summary>
    /// <param name="animation">The animation of the popup.</param>
    /// <param name="transparent">Whether the popup allows transparency.</param>
    /// <returns>The owner, the popup and its child.</returns>
    private static (Window Owner, Popup Popup, Border Child) Create(PopupAnimation animation, bool transparent)
    {
        var target = new Border { Width = TargetExtent, Height = TargetExtent };
        var owner = new Window { Content = target };
        owner.Show();
        var child = new Border { Width = ChildWidth, Height = ChildHeight };
        var popup = new Popup { PlacementTarget = target, Child = child, AllowsTransparency = transparent, PopupAnimation = animation };
        return (owner, popup, child);
    }
}
