// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/VisualStateManager.cs.
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace System.Windows;

/// <content>Selects transitions and generates the animations that move a group between two states.</content>
public partial class VisualStateManager
{
    /// <summary>The score a transition earns for naming the state the change ends in.</summary>
    private const int ToStateScore = 2;

    /// <summary>A zero duration, which a generated transition uses to snap.</summary>
    private static readonly Duration DurationZero = new(TimeSpan.Zero);

    /// <summary>Finds the transition that applies to a change between two states.</summary>
    /// <param name="group">The group.</param>
    /// <param name="from">The state the change starts from, or null for the first state of the group.</param>
    /// <param name="to">The state the change ends in.</param>
    /// <returns>The best matching transition, the default transition when none matches, or null.</returns>
    internal static VisualTransition? GetTransition(VisualStateGroup group, VisualState? from, VisualState to)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(to);
        var defaultTransition = FindDefaultTransition(group);
        VisualTransition? best = null;
        var bestScore = -1;
        for (var index = 0; index < group.Transitions.Count; index++)
        {
            if (group.Transitions[index] is VisualTransition transition && !ReferenceEquals(transition, defaultTransition) &&
                ScoreTransition(group, transition, from, to) is var score && score > bestScore)
            {
                bestScore = score;
                best = transition;
            }
        }

        return best ?? defaultTransition;
    }

    /// <summary>Generates the animations that move every animated property from its current value to the value of the new state.</summary>
    /// <param name="root">The element that holds the state groups.</param>
    /// <param name="group">The group that changes state.</param>
    /// <param name="newState">The state the group enters.</param>
    /// <param name="transition">The transition that applies.</param>
    /// <returns>The storyboard that holds the generated animations.</returns>
    private static Storyboard GenerateDynamicTransitionAnimations(FrameworkElement root, VisualStateGroup group, VisualState newState, VisualTransition transition)
    {
        var dynamic = new Storyboard();
        if (transition.GeneratedDuration != DurationZero)
        {
            dynamic.Duration = transition.GeneratedDuration;
        }

        var easingFunction = transition.GeneratedEasingFunction;
        var currentAnimations = FlattenTimelines(group.CurrentStoryboards);
        var transitionAnimations = FlattenTimelines(transition.Storyboard);
        var newStateAnimations = FlattenTimelines(newState.Storyboard);

        // An animation the transition already runs needs no interstitial one.
        foreach (var token in transitionAnimations.Keys)
        {
            _ = currentAnimations.Remove(token);
            _ = newStateAnimations.Remove(token);
        }

        foreach (var (token, timeline) in newStateAnimations)
        {
            if (GenerateToAnimation(root, timeline, easingFunction, true) is { } toAnimation)
            {
                toAnimation.Duration = dynamic.Duration;
                dynamic.Children.Add(toAnimation);
            }

            _ = currentAnimations.Remove(token);
        }

        foreach (var timeline in currentAnimations.Values)
        {
            if (GenerateFromAnimation(root, timeline, easingFunction) is { } fromAnimation)
            {
                fromAnimation.Duration = dynamic.Duration;
                dynamic.Children.Add(fromAnimation);
            }
        }

        return dynamic;
    }

    /// <summary>Finds the first transition that applies to every change of the group.</summary>
    /// <param name="group">The group.</param>
    /// <returns>The first transition that names neither state, or null.</returns>
    private static VisualTransition? FindDefaultTransition(VisualStateGroup group)
    {
        for (var index = 0; index < group.Transitions.Count; index++)
        {
            if (group.Transitions[index] is VisualTransition { IsDefault: true } transition)
            {
                return transition;
            }
        }

        return null;
    }

    /// <summary>Scores how well a transition matches a change between two states.</summary>
    /// <param name="group">The group.</param>
    /// <param name="transition">The transition.</param>
    /// <param name="from">The state the change starts from.</param>
    /// <param name="to">The state the change ends in.</param>
    /// <returns>The score, or the lowest number when the transition names a different state.</returns>
    private static int ScoreTransition(VisualStateGroup group, VisualTransition transition, VisualState? from, VisualState to)
    {
        var transitionFromState = group.GetState(transition.From);
        var transitionToState = group.GetState(transition.To);
        var fromMatches = ReferenceEquals(from, transitionFromState);
        var toMatches = ReferenceEquals(to, transitionToState);
        if ((!fromMatches && transitionFromState is not null) || (!toMatches && transitionToState is not null))
        {
            return int.MinValue;
        }

        return (fromMatches ? 1 : 0) + (toMatches ? ToStateScore : 0) - 1;
    }

    /// <summary>Generates the animation that returns a property that only the old state animates to its base value.</summary>
    /// <param name="root">The element that holds the state groups.</param>
    /// <param name="timeline">The animation of the old state.</param>
    /// <param name="easingFunction">The easing function of the transition.</param>
    /// <returns>The generated animation, or null for an animation type that is not generated.</returns>
    private static Timeline? GenerateFromAnimation(FrameworkElement root, Timeline timeline, IEasingFunction? easingFunction)
    {
        Timeline? result = timeline switch
        {
            ColorAnimation or ColorAnimationUsingKeyFrames => new ColorAnimation { EasingFunction = easingFunction },
            DoubleAnimation or DoubleAnimationUsingKeyFrames => new DoubleAnimation { EasingFunction = easingFunction },
            PointAnimation or PointAnimationUsingKeyFrames => new PointAnimation { EasingFunction = easingFunction },
            _ => null,
        };

        if (result is not null)
        {
            CopyStoryboardTargetProperties(root, timeline, result);
        }

        return result;
    }

    /// <summary>Generates the animation that moves a property to the value the new state gives it.</summary>
    /// <param name="root">The element that holds the state groups.</param>
    /// <param name="timeline">The animation of the new state.</param>
    /// <param name="easingFunction">The easing function of the transition.</param>
    /// <param name="isEntering">Whether the state is being entered, which selects the first key frame.</param>
    /// <returns>The generated animation, or null for an animation type that is not generated.</returns>
    private static Timeline? GenerateToAnimation(FrameworkElement root, Timeline timeline, IEasingFunction? easingFunction, bool isEntering)
    {
        Timeline? result = null;
        if (GetTargetColor(timeline, isEntering) is { } targetColor)
        {
            result = new ColorAnimation { To = targetColor, EasingFunction = easingFunction };
        }
        else if (GetTargetDouble(timeline, isEntering) is { } targetDouble)
        {
            result = new DoubleAnimation { To = targetDouble, EasingFunction = easingFunction };
        }
        else if (GetTargetPoint(timeline, isEntering) is { } targetPoint)
        {
            result = new PointAnimation { To = targetPoint, EasingFunction = easingFunction };
        }

        if (result is not null)
        {
            CopyStoryboardTargetProperties(root, timeline, result);
        }

        return result;
    }

    /// <summary>Copies the target, target name and target property of an animation to a generated animation.</summary>
    /// <param name="root">The element whose names resolve the target name.</param>
    /// <param name="source">The animation of a state.</param>
    /// <param name="destination">The generated animation.</param>
    private static void CopyStoryboardTargetProperties(FrameworkElement root, Timeline source, Timeline destination)
    {
        // The target takes priority over the target name.
        var targetName = Storyboard.GetTargetName(source);
        var target = Storyboard.GetTarget(source);
        var path = Storyboard.GetTargetProperty(source);
        if (target is null && !string.IsNullOrEmpty(targetName))
        {
            target = root.FindName(targetName) as DependencyObject;
        }

        if (targetName is not null)
        {
            Storyboard.SetTargetName(destination, targetName);
        }

        if (target is not null)
        {
            Storyboard.SetTarget(destination, target);
        }

        if (path is null)
        {
            return;
        }

        Storyboard.SetTargetProperty(destination, path);
    }

    /// <summary>Gets the colour a generated animation moves to.</summary>
    /// <param name="timeline">The animation of the new state.</param>
    /// <param name="isEntering">Whether the first key frame applies.</param>
    /// <returns>The colour, or null when the animation does not animate a colour.</returns>
    private static Color? GetTargetColor(Timeline timeline, bool isEntering) => timeline switch
    {
        ColorAnimation animation => animation.From ?? animation.To,
        ColorAnimationUsingKeyFrames { KeyFrames.Count: > 0 } frames => frames.KeyFrames[isEntering ? 0 : frames.KeyFrames.Count - 1].Value,
        _ => null,
    };

    /// <summary>Gets the number a generated animation moves to.</summary>
    /// <param name="timeline">The animation of the new state.</param>
    /// <param name="isEntering">Whether the first key frame applies.</param>
    /// <returns>The number, or null when the animation does not animate a number.</returns>
    private static double? GetTargetDouble(Timeline timeline, bool isEntering) => timeline switch
    {
        DoubleAnimation animation => animation.From ?? animation.To,
        DoubleAnimationUsingKeyFrames { KeyFrames.Count: > 0 } frames => frames.KeyFrames[isEntering ? 0 : frames.KeyFrames.Count - 1].Value,
        _ => null,
    };

    /// <summary>Gets the point a generated animation moves to.</summary>
    /// <param name="timeline">The animation of the new state.</param>
    /// <param name="isEntering">Whether the first key frame applies.</param>
    /// <returns>The point, or null when the animation does not animate a point.</returns>
    private static Point? GetTargetPoint(Timeline timeline, bool isEntering) => timeline switch
    {
        PointAnimation animation => animation.From ?? animation.To,
        PointAnimationUsingKeyFrames { KeyFrames.Count: > 0 } frames => frames.KeyFrames[isEntering ? 0 : frames.KeyFrames.Count - 1].Value,
        _ => null,
    };

    /// <summary>Collects the animations of the storyboards of the running state change, keyed by what they animate.</summary>
    /// <param name="storyboards">The storyboards.</param>
    /// <returns>The animations.</returns>
    private static Dictionary<VisualStateTimelineToken, Timeline> FlattenTimelines(IReadOnlyList<Storyboard> storyboards)
    {
        Dictionary<VisualStateTimelineToken, Timeline> result = [];
        for (var index = 0; index < storyboards.Count; index++)
        {
            FlattenTimelines(storyboards[index], result);
        }

        return result;
    }

    /// <summary>Collects the animations of a storyboard, keyed by what they animate.</summary>
    /// <param name="storyboard">The storyboard, or null.</param>
    /// <returns>The animations.</returns>
    private static Dictionary<VisualStateTimelineToken, Timeline> FlattenTimelines(Storyboard? storyboard)
    {
        Dictionary<VisualStateTimelineToken, Timeline> result = [];
        FlattenTimelines(storyboard, result);
        return result;
    }

    /// <summary>Adds the animations of a storyboard and of the storyboards it contains.</summary>
    /// <param name="storyboard">The storyboard, or null.</param>
    /// <param name="result">The animations collected so far.</param>
    private static void FlattenTimelines(Storyboard? storyboard, Dictionary<VisualStateTimelineToken, Timeline> result)
    {
        if (storyboard is null)
        {
            return;
        }

        for (var index = 0; index < storyboard.Children.Count; index++)
        {
            var child = storyboard.Children[index];
            if (child is Storyboard childStoryboard)
            {
                FlattenTimelines(childStoryboard, result);
            }
            else
            {
                result[new(child)] = child;
            }
        }
    }
}
