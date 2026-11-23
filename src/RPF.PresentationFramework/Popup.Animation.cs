// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/Popup.cs and PopupRoot.cs.
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace System.Windows.Controls.Primitives;

/// <summary>The opening animation of <see cref="Popup"/>.</summary>
public partial class Popup
{
    /// <summary>The length of the opening animation in milliseconds.</summary>
    private const int AnimationDelay = 150;

    /// <summary>The distance in logical units by which the popup may lie off the edge of the target and still count as on its far side.</summary>
    private const double SideTolerance = 1;

    /// <summary>The length of the opening animation.</summary>
    private static readonly Duration AnimationDuration = new(TimeSpan.FromMilliseconds(AnimationDelay));

    /// <summary>Ends the closing fade, which is when the surface is hidden.</summary>
    private DispatcherTimer? _closingTimer;

    /// <summary>Stores the surface that fades out after the popup was closed.</summary>
    private Window? _fadingWindow;

    /// <summary>Stores whether the surface is closed at once, because the host closed it.</summary>
    private bool _closeAtOnce;

    /// <summary>Gets whether closing the popup fades the surface out, which only a fade does, and only when the popup is transparent.</summary>
    private bool CanFadeOut => !_closeAtOnce && _popupRoot is not null && PopupAnimation == PopupAnimation.Fade && AllowsTransparency;

    /// <summary>Stops the animations on the root of the surface, so that a surface that is shown again starts from rest.</summary>
    /// <param name="root">The root of the surface.</param>
    private static void StopAnimations(ContentPresenter root)
    {
        root.BeginAnimation(OpacityProperty, null);
        if (root.RenderTransform is not TranslateTransform transform)
        {
            return;
        }

        transform.BeginAnimation(TranslateTransform.XProperty, null);
        transform.BeginAnimation(TranslateTransform.YProperty, null);
    }

    /// <summary>Starts the animation that <see cref="PopupAnimation"/> asks for, if the popup is transparent, on the root of the surface that is about to be shown.</summary>
    /// <param name="geometry">The desktop geometry of the owner, which tells where the target of the popup is.</param>
    private void StartOpeningAnimation(RPF.Presentation.IPopupWindowHost geometry)
    {
        if (_popupRoot is not { } root)
        {
            return;
        }

        StopAnimations(root);
        var animation = PopupAnimation;
        if (animation == PopupAnimation.None || !AllowsTransparency)
        {
            return;
        }

        if (animation == PopupAnimation.Fade)
        {
            root.BeginAnimation(OpacityProperty, new DoubleAnimation(0.0, 1.0, AnimationDuration, FillBehavior.HoldEnd));
            return;
        }

        var target = GetTargetRectangle(geometry);
        var animateFromRight = PresentationBounds.Right <= target.Left + SideTolerance;
        var animateFromBottom = PresentationBounds.Bottom <= target.Top + SideTolerance;
        StartTranslateAnimations(root, animation, animateFromRight, animateFromBottom);
    }

    /// <summary>Starts the fade that closes a transparent popup: the surface stays until the fade ends, then it is hidden.</summary>
    /// <param name="window">The surface.</param>
    private void BeginClosingFade(Window window)
    {
        if (_popupRoot is not { } root)
        {
            return;
        }

        StopAnimations(root);
        root.IsHitTestVisible = false;
        root.BeginAnimation(OpacityProperty, new DoubleAnimation(1.0, 0.0, AnimationDuration, FillBehavior.HoldEnd));
        _fadingWindow = window;
        window.Closed += HandleFadingWindowClosed;
        var timer = new DispatcherTimer(DispatcherPriority.Input) { Interval = AnimationDuration.TimeSpan };
        timer.Tick += (_, _) => FinishClosingFade();
        _closingTimer = timer;
        timer.Start();
    }

    /// <summary>Ends a closing fade at once: the surface is hidden.</summary>
    private void FinishClosingFade()
    {
        if (_closingTimer is { } timer)
        {
            timer.Stop();
            _closingTimer = null;
        }

        if (_fadingWindow is not { } window)
        {
            return;
        }

        _fadingWindow = null;
        window.Closed -= HandleFadingWindowClosed;
        DestroySurface(window);
    }

    /// <summary>Ends the closing fade of a surface that the host closed.</summary>
    /// <param name="sender">The surface.</param>
    /// <param name="args">The close event.</param>
    private void HandleFadingWindowClosed(object? sender, EventArgs args) => FinishClosingFade();

    /// <summary>Releases the root of the surface and closes the host.</summary>
    /// <param name="window">The surface.</param>
    private void DestroySurface(Window window)
    {
        if (_popupRoot is { } root)
        {
            StopAnimations(root);
            root.ClearValue(IsHitTestVisibleProperty);
        }

        try
        {
            window.Content = null;
        }
        finally
        {
            window.CloseForShutdown();
        }
    }

    /// <summary>Slides the content of the popup in from the side of the target: from above or below for a slide, also from the left or right for a scroll.</summary>
    /// <param name="root">The root of the surface.</param>
    /// <param name="animation">The kind of animation, a slide or a scroll.</param>
    /// <param name="animateFromRight">Whether the popup lies on the left of its target, so it enters from the right.</param>
    /// <param name="animateFromBottom">Whether the popup lies above its target, so it enters from the bottom.</param>
    private void StartTranslateAnimations(ContentPresenter root, PopupAnimation animation, bool animateFromRight, bool animateFromBottom)
    {
        if (Child is not { } child)
        {
            return;
        }

        if (root.RenderTransform is not TranslateTransform transform)
        {
            transform = new();
            root.RenderTransform = transform;
        }

        if (animation == PopupAnimation.Scroll)
        {
            // A child that flows the other way than the popup enters from the other side.
            var fromRight = (FlowDirection)child.GetValue(FlowDirectionProperty) == FlowDirection ? animateFromRight : !animateFromRight;
            var width = PresentationBounds.Width;
            transform.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(fromRight ? width : -width, 0.0, AnimationDuration, FillBehavior.Stop));
        }

        var height = PresentationBounds.Height;
        transform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(animateFromBottom ? height : -height, 0.0, AnimationDuration, FillBehavior.Stop));
    }
}
