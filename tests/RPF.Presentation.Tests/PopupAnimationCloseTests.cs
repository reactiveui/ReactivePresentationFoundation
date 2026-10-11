// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the coercion of <see cref="Popup.PopupAnimation"/> and the closing fade of a transparent popup.</summary>
[NotInParallel]
public sealed class PopupAnimationCloseTests
{
    /// <summary>The number of times that Closed is raised when the popup is closed twice.</summary>
    private const int TwoClosings = 2;

    /// <summary>The extent of the placement target.</summary>
    private const double TargetExtent = 20;

    /// <summary>The width of the popup child.</summary>
    private const double ChildWidth = 40;

    /// <summary>The height of the popup child.</summary>
    private const double ChildHeight = 30;

    /// <summary>The manual time that the tests advance to let the fade end, which is longer than the 150 milliseconds of the fade.</summary>
    private const int FadeWaitMilliseconds = 400;

    /// <summary>The animation of a popup is none while the popup is not transparent and comes back when it becomes transparent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnimationIsNoneWhileThePopupIsNotTransparent()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var popup = new Popup { PopupAnimation = PopupAnimation.Slide };
            var opaque = popup.PopupAnimation;
            popup.AllowsTransparency = true;
            var transparent = popup.PopupAnimation;
            popup.AllowsTransparency = false;
            var opaqueAgain = popup.PopupAnimation;
            popup.PopupAnimation = PopupAnimation.Scroll;
            popup.AllowsTransparency = true;
            return (opaque, transparent, opaqueAgain, popup.PopupAnimation);
        });

        await Assert.That(result.opaque).IsEqualTo(PopupAnimation.None);
        await Assert.That(result.transparent).IsEqualTo(PopupAnimation.Slide);
        await Assert.That(result.opaqueAgain).IsEqualTo(PopupAnimation.None);
        await Assert.That(result.PopupAnimation).IsEqualTo(PopupAnimation.Scroll);
    }

    /// <summary>A fading popup raises Closed when it closes, and its surface stays shown while it fades out and is hidden when the fade ends.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FadingPopupStaysUntilTheFadeEnds()
    {
        var result = await OnManualTime(static advance =>
        {
            var (owner, popup, child) = Create(PopupAnimation.Fade, true);
            var closed = 0;
            popup.Closed += (_, _) => closed++;
            popup.IsOpen = true;
            var root = (UIElement)child.VisualParent!;
            popup.IsOpen = false;
            var during = (popup.IsOpen, owner.OwnedWindows.Count, closed, root.HasAnimatedProperties, root.IsHitTestVisible);
            advance(FadeWaitMilliseconds);
            var after = (popup.IsOpen, owner.OwnedWindows.Count, closed, root.HasAnimatedProperties, root.IsHitTestVisible);
            owner.Close();
            return (during, after);
        });

        await Assert.That(result.during).IsEqualTo((false, 1, 1, true, false));
        await Assert.That(result.after).IsEqualTo((false, 0, 1, false, true));
    }

    /// <summary>A slide, a scroll, no animation and a popup that is not transparent close at once, as in WPF where only the fade runs on close.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OtherAnimationsCloseAtOnce()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var states = new List<(int Windows, int Closed)>();
            foreach (var (animation, transparent) in new[]
            {
                (PopupAnimation.Slide, true),
                (PopupAnimation.Scroll, true),
                (PopupAnimation.None, true),
                (PopupAnimation.Fade, false),
            })
            {
                var (owner, popup, _) = Create(animation, transparent);
                var closed = 0;
                popup.Closed += (_, _) => closed++;
                popup.IsOpen = true;
                popup.IsOpen = false;
                states.Add((owner.OwnedWindows.Count, closed));
                owner.Close();
            }

            return string.Join(';', states);
        });

        await Assert.That(result).IsEqualTo("(0, 1);(0, 1);(0, 1);(0, 1)");
    }

    /// <summary>Opening again while the popup fades out ends the fade first, so only the new surface is shown.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpeningAgainDuringTheFadeEndsTheFade()
    {
        var result = await OnManualTime(static advance =>
        {
            var (owner, popup, _) = Create(PopupAnimation.Fade, true);
            var closed = 0;
            popup.Closed += (_, _) => closed++;
            popup.IsOpen = true;
            popup.IsOpen = false;
            popup.IsOpen = true;
            var state = (popup.IsOpen, owner.OwnedWindows.Count, closed);
            popup.IsOpen = false;
            advance(FadeWaitMilliseconds);
            var end = (owner.OwnedWindows.Count, closed);
            owner.Close();
            return (state, end);
        });

        await Assert.That(result.state).IsEqualTo((true, 1, 1));
        await Assert.That(result.end).IsEqualTo((0, TwoClosings));
    }

    /// <summary>Closing the owner while the popup fades out ends the fade without a second Closed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClosingTheOwnerDuringTheFadeEndsTheFade()
    {
        var closed = await OnManualTime(static _ =>
        {
            var (owner, popup, _) = Create(PopupAnimation.Fade, true);
            var count = 0;
            popup.Closed += (_, _) => count++;
            popup.IsOpen = true;
            popup.IsOpen = false;
            owner.Close();
            return count;
        });

        await Assert.That(closed).IsEqualTo(1);
    }

    /// <summary>Runs a scenario on an isolated dispatcher whose time the scenario advances, and restores the global runtime state.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="scenario">The scenario, which receives the function that advances the time by milliseconds.</param>
    /// <returns>The result of the scenario.</returns>
    internal static Task<T> OnManualTime<T>(Func<Action<int>, T> scenario) => Task.Run(() =>
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var applicationField = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The application publication field is missing.");
        var previousApplication = applicationField.GetValue(null);
        var result = default(T)!;
        try
        {
            ManualDispatcher.Run((time, dispatcher) =>
            {
                applicationField.SetValue(null, null);
                PresentationRuntime.HostFactory = new PopupTests.TestHostFactory();
                result = scenario(milliseconds => ManualDispatcher.Advance(time, dispatcher, milliseconds));
            });
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            applicationField.SetValue(null, previousApplication);
        }

        return result;
    });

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
