// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using static RPF.Presentation.Tests.ManualDispatcher;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the transitions that the visual state manager generates between states, and the events and custom managers around them.</summary>
public sealed class VisualStateGeneratedTransitionTests
{
    /// <summary>The path of the animated property.</summary>
    private const string OpacityPath = "Opacity";

    /// <summary>The first state.</summary>
    private const string StateA = "A";

    /// <summary>The second state.</summary>
    private const string StateB = "B";

    /// <summary>A state no transition under test starts from.</summary>
    private const string StateC = "C";

    /// <summary>The name a part of the template is registered under.</summary>
    private const string PartName = "Part";

    /// <summary>The tolerance used when comparing animated values.</summary>
    private const double Tolerance = 0.06D;

    /// <summary>The opacity the second state holds.</summary>
    private const double LowOpacity = 0.2D;

    /// <summary>The opacity halfway between the default opacity and the low opacity.</summary>
    private const double HalfwayOpacity = 0.6D;

    /// <summary>The opacity the first state holds in the tests that leave a state.</summary>
    private const double MiddleOpacity = 0.5D;

    /// <summary>The opacity halfway between the middle opacity and the default opacity.</summary>
    private const double MiddleToBaseOpacity = 0.75D;

    /// <summary>The opacity after a quadratic ease-in reaches halfway.</summary>
    private const double EasedOpacity = 0.8D;

    /// <summary>The opacity of a fully opaque element.</summary>
    private const double FullOpacity = 1D;

    /// <summary>The duration of the animations that hold a state, in milliseconds.</summary>
    private const int HoldMilliseconds = 10;

    /// <summary>A short wait that lets a state storyboard reach its end value, in milliseconds.</summary>
    private const int SettleMilliseconds = 100;

    /// <summary>One timing tick, in milliseconds.</summary>
    private const int TickMilliseconds = 20;

    /// <summary>Half a second, in milliseconds.</summary>
    private const int HalfSecond = 500;

    /// <summary>One second, in milliseconds.</summary>
    private const int OneSecond = 1000;

    /// <summary>A little more than one second, in milliseconds.</summary>
    private const int LongerThanOneSecond = 1500;

    /// <summary>Two seconds, in milliseconds.</summary>
    private const int TwoSeconds = 2000;

    /// <summary>Three seconds, in milliseconds.</summary>
    private const int ThreeSeconds = 3000;

    /// <summary>Five seconds, in milliseconds.</summary>
    private const int FiveSeconds = 5000;

    /// <summary>Seven seconds, in milliseconds.</summary>
    private const int SevenSeconds = 7000;

    /// <summary>The longest wait of the ranking tests, in milliseconds.</summary>
    private const int LongestWait = 10_000;

    /// <summary>The red channel halfway between red and blue, as colours blend in linear space.</summary>
    private const int HalfChannel = 188;

    /// <summary>The tolerance of a colour channel.</summary>
    private const int ChannelTolerance = 25;

    /// <summary>The coordinate of the far point of the point animation.</summary>
    private const double FarCoordinate = 100D;

    /// <summary>The coordinate halfway to the far point.</summary>
    private const double HalfCoordinate = 50D;

    /// <summary>The width the explicit transition storyboard animates to.</summary>
    private const double WidthTarget = 100D;

    /// <summary>The width halfway to the target width.</summary>
    private const double HalfWidth = 50D;

    /// <summary>The tolerance of a width.</summary>
    private const double WidthTolerance = 15D;

    /// <summary>The tolerance of a coordinate.</summary>
    private const double CoordinateTolerance = 6D;

    /// <summary>A generated duration animates the opacity from its current value to the value of the new state.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedDurationAnimatesFromTheCurrentValue()
    {
        var halfway = 0D;
        var final = 0D;
        Run((time, dispatcher) =>
        {
            var (root, group) = CreateRoot(OpacityStates(FullOpacity, LowOpacity));
            _ = group.Transitions.Add(new VisualTransition { To = StateB, GeneratedDuration = Seconds(OneSecond) });
            _ = VisualStateManager.GoToState(root, StateA, false);
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, SettleMilliseconds);

            _ = VisualStateManager.GoToState(root, StateB, true);
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, HalfSecond);
            halfway = root.Opacity;
            Advance(time, dispatcher, TwoSeconds);
            final = root.Opacity;
        });

        await Assert.That(Math.Abs(halfway - HalfwayOpacity) < Tolerance).IsTrue();
        await Assert.That(Math.Abs(final - LowOpacity) < Tolerance).IsTrue();
    }

    /// <summary>The generated easing function shapes the generated animation.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedEasingFunctionShapesTheTransition()
    {
        var halfway = 0D;
        Run((time, dispatcher) =>
        {
            var (root, group) = CreateRoot(OpacityStates(FullOpacity, LowOpacity));
            _ = group.Transitions.Add(new VisualTransition
            {
                To = StateB,
                GeneratedDuration = Seconds(OneSecond),
                GeneratedEasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn },
            });
            _ = VisualStateManager.GoToState(root, StateA, false);
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, SettleMilliseconds);

            _ = VisualStateManager.GoToState(root, StateB, true);
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, HalfSecond);
            halfway = root.Opacity;
        });

        await Assert.That(Math.Abs(halfway - EasedOpacity) < Tolerance).IsTrue();
    }

    /// <summary>Passing false for the transitions flag skips the generated transition and raises both events at once.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task UseTransitionsFalseSkipsGeneratedTransitions()
    {
        var opacity = 0D;
        var changed = 0;
        Run((time, dispatcher) =>
        {
            var (root, group) = CreateRoot(OpacityStates(FullOpacity, LowOpacity));
            _ = group.Transitions.Add(new VisualTransition { To = StateB, GeneratedDuration = Seconds(OneSecond) });
            _ = VisualStateManager.GoToState(root, StateA, false);
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, SettleMilliseconds);
            group.CurrentStateChanged += (_, _) => changed++;

            _ = VisualStateManager.GoToState(root, StateB, false);
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, SettleMilliseconds);
            opacity = root.Opacity;
        });

        await Assert.That(changed).IsEqualTo(1);
        await Assert.That(Math.Abs(opacity - LowOpacity) < Tolerance).IsTrue();
    }

    /// <summary>The changing event and the current state follow the call at once, and the changed event waits for the generated animations.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ChangedEventWaitsForTheGeneratedTransition()
    {
        var changingAtCall = 0;
        var changedAtCall = 0;
        var changedHalfway = 0;
        var changedAfter = 0;
        string? currentAtCall = null;
        var changing = 0;
        var changed = 0;
        Run((time, dispatcher) =>
        {
            var (root, group) = CreateRoot(OpacityStates(FullOpacity, LowOpacity));
            _ = group.Transitions.Add(new VisualTransition { To = StateB, GeneratedDuration = Seconds(OneSecond) });
            _ = VisualStateManager.GoToState(root, StateA, false);
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, SettleMilliseconds);
            group.CurrentStateChanging += (_, _) => changing++;
            group.CurrentStateChanged += (_, _) => changed++;

            _ = VisualStateManager.GoToState(root, StateB, true);
            changingAtCall = changing;
            changedAtCall = changed;
            currentAtCall = group.CurrentState?.Name;
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, HalfSecond);
            changedHalfway = changed;
            Advance(time, dispatcher, TwoSeconds);
            changedAfter = changed;
        });

        await Assert.That(changingAtCall).IsEqualTo(1);
        await Assert.That(changedAtCall).IsEqualTo(0);
        await Assert.That(currentAtCall).IsEqualTo(StateB);
        await Assert.That(changedHalfway).IsEqualTo(0);
        await Assert.That(changedAfter).IsEqualTo(1);
    }

    /// <summary>A transition with a zero generated duration and no storyboard raises both events during the call.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ZeroDurationTransitionRaisesBothEventsAtOnce()
    {
        var changing = 0;
        var changed = 0;
        Run((time, dispatcher) =>
        {
            var (root, group) = CreateRoot(OpacityStates(FullOpacity, LowOpacity));
            _ = group.Transitions.Add(new VisualTransition { To = StateB });
            _ = VisualStateManager.GoToState(root, StateA, false);
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, SettleMilliseconds);
            group.CurrentStateChanging += (_, _) => changing++;
            group.CurrentStateChanged += (_, _) => changed++;

            _ = VisualStateManager.GoToState(root, StateB, true);
        });

        await Assert.That(changing).IsEqualTo(1);
        await Assert.That(changed).IsEqualTo(1);
    }

    /// <summary>A property the old state animated and the new state does not animate returns to its base value over the generated duration.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PropertiesOfTheOldStateAnimateBackToTheirBaseValue()
    {
        var halfway = 0D;
        var final = 0D;
        Run((time, dispatcher) =>
        {
            var (root, group) = CreateRoot(OpacityStates(MiddleOpacity, null));
            _ = group.Transitions.Add(new VisualTransition { To = StateB, GeneratedDuration = Seconds(OneSecond) });
            _ = VisualStateManager.GoToState(root, StateA, false);
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, SettleMilliseconds);

            _ = VisualStateManager.GoToState(root, StateB, true);
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, HalfSecond);
            halfway = root.Opacity;
            Advance(time, dispatcher, TwoSeconds);
            final = root.Opacity;
        });

        await Assert.That(Math.Abs(halfway - MiddleToBaseOpacity) < Tolerance).IsTrue();
        await Assert.That(Math.Abs(final - FullOpacity) < Tolerance).IsTrue();
    }

    /// <summary>The transition that names both states beats every less specific one.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TransitionNamingBothStatesIsRankedFirst()
    {
        var finishedAt = ChangedAtMilliseconds(
            (StateA, StateB, OneSecond),
            (null, StateB, ThreeSeconds),
            (StateA, null, FiveSeconds),
            (null, null, SevenSeconds),
            (StateC, StateB, TwoSeconds));

        await Assert.That(finishedAt is >= OneSecond and < TwoSeconds).IsTrue();
    }

    /// <summary>A transition that names the new state is ranked above one that names only the old state.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TransitionNamingTheNewStateIsRankedAboveTheOldState()
    {
        var finishedAt = ChangedAtMilliseconds(
            (null, StateB, ThreeSeconds),
            (StateA, null, FiveSeconds),
            (null, null, SevenSeconds));

        await Assert.That(finishedAt is >= ThreeSeconds and < FiveSeconds).IsTrue();
    }

    /// <summary>A transition that names only the old state is ranked above the default transition.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TransitionNamingTheOldStateIsRankedAboveTheDefault()
    {
        var finishedAt = ChangedAtMilliseconds(
            (StateA, null, FiveSeconds),
            (null, null, SevenSeconds));

        await Assert.That(finishedAt is >= FiveSeconds and < SevenSeconds).IsTrue();
    }

    /// <summary>The default transition applies when no other transition matches, and transitions from other states are ignored.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DefaultTransitionApplies()
    {
        var finishedAt = ChangedAtMilliseconds(
            (StateC, StateB, OneSecond),
            (null, null, SevenSeconds));

        await Assert.That(finishedAt >= SevenSeconds).IsTrue();
    }

    /// <summary>An explicit transition storyboard delays the state storyboard and the changed event until it completes.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitTransitionStoryboardDelaysTheChangedEvent()
    {
        var changedHalfway = 0;
        var changedAfter = 0;
        var widthHalfway = 0D;
        var opacityAfter = 0D;
        Run((time, dispatcher) =>
        {
            var (root, group) = CreateRoot(OpacityStates(FullOpacity, LowOpacity));
            root.Width = 0D;
            var widthAnimation = new DoubleAnimation(WidthTarget, Seconds(OneSecond));
            Storyboard.SetTargetProperty(widthAnimation, new("Width"));
            var explicitStoryboard = new Storyboard { Duration = Seconds(OneSecond) };
            explicitStoryboard.Children.Add(widthAnimation);
            _ = group.Transitions.Add(new VisualTransition { To = StateB, Storyboard = explicitStoryboard });
            var changed = 0;
            group.CurrentStateChanged += (_, _) => changed++;
            _ = VisualStateManager.GoToState(root, StateA, false);
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, SettleMilliseconds);
            changed = 0;

            _ = VisualStateManager.GoToState(root, StateB, true);
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, HalfSecond);
            changedHalfway = changed;
            widthHalfway = root.Width;
            Advance(time, dispatcher, TwoSeconds);
            changedAfter = changed;
            opacityAfter = root.Opacity;
        });

        await Assert.That(changedHalfway).IsEqualTo(0);
        await Assert.That(Math.Abs(widthHalfway - HalfWidth) < WidthTolerance).IsTrue();
        await Assert.That(changedAfter).IsEqualTo(1);
        await Assert.That(Math.Abs(opacityAfter - LowOpacity) < Tolerance).IsTrue();
    }

    /// <summary>Colour animations of the new state are generated as colour transitions.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ColorAnimationsAreGenerated()
    {
        var halfway = 0;
        var final = 0;
        Run((time, dispatcher) =>
        {
            var brush = new SolidColorBrush(Colors.Red);
            ColorAnimation Hold(Color color)
            {
                var animation = new ColorAnimation(color, Seconds(HoldMilliseconds));
                Storyboard.SetTarget(animation, brush);
                Storyboard.SetTargetProperty(animation, new("Color"));
                return animation;
            }

            var (root, group) = CreateRoot(StateWith(StateA, Hold(Colors.Red)), StateWith(StateB, Hold(Colors.Blue)));
            root.Background = brush;
            _ = group.Transitions.Add(new VisualTransition { To = StateB, GeneratedDuration = Seconds(OneSecond) });
            _ = VisualStateManager.GoToState(root, StateA, false);
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, SettleMilliseconds);

            _ = VisualStateManager.GoToState(root, StateB, true);
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, HalfSecond);
            halfway = brush.Color.R;
            Advance(time, dispatcher, TwoSeconds);
            final = brush.Color.R;
        });

        await Assert.That(Math.Abs(halfway - HalfChannel) < ChannelTolerance).IsTrue();
        await Assert.That(final).IsEqualTo(0);
    }

    /// <summary>Point animations of the new state are generated as point transitions.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PointAnimationsAreGenerated()
    {
        var halfway = 0D;
        var final = 0D;
        Run((time, dispatcher) =>
        {
            var line = new LineGeometry(default, default);
            PointAnimation Hold(Point point)
            {
                var animation = new PointAnimation(point, Seconds(HoldMilliseconds));
                Storyboard.SetTarget(animation, line);
                Storyboard.SetTargetProperty(animation, new("EndPoint"));
                return animation;
            }

            var (root, group) = CreateRoot(StateWith(StateA, Hold(default)), StateWith(StateB, Hold(new(FarCoordinate, FarCoordinate))));
            _ = group.Transitions.Add(new VisualTransition { To = StateB, GeneratedDuration = Seconds(OneSecond) });
            _ = VisualStateManager.GoToState(root, StateA, false);
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, SettleMilliseconds);

            _ = VisualStateManager.GoToState(root, StateB, true);
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, HalfSecond);
            halfway = line.EndPoint.X;
            Advance(time, dispatcher, TwoSeconds);
            final = line.EndPoint.X;
        });

        await Assert.That(Math.Abs(halfway - HalfCoordinate) < CoordinateTolerance).IsTrue();
        await Assert.That(Math.Abs(final - FarCoordinate) < CoordinateTolerance).IsTrue();
    }

    /// <summary>Key-frame animations of the new state are generated from their first key frame.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task KeyFrameAnimationsAreGeneratedFromTheirFirstFrame()
    {
        var halfway = 0D;
        Run((time, dispatcher) =>
        {
            static DoubleAnimationUsingKeyFrames KeyFrames(double first, double last)
            {
                var animation = new DoubleAnimationUsingKeyFrames();
                _ = animation.KeyFrames.Add(new LinearDoubleKeyFrame(first, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                _ = animation.KeyFrames.Add(new LinearDoubleKeyFrame(last, KeyTime.FromTimeSpan(Seconds(HoldMilliseconds).TimeSpan)));
                Storyboard.SetTargetProperty(animation, new(OpacityPath));
                return animation;
            }

            var (root, group) = CreateRoot(StateWith(StateA, KeyFrames(FullOpacity, FullOpacity)), StateWith(StateB, KeyFrames(LowOpacity, FullOpacity)));
            _ = group.Transitions.Add(new VisualTransition { To = StateB, GeneratedDuration = Seconds(OneSecond) });
            _ = VisualStateManager.GoToState(root, StateA, false);
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, SettleMilliseconds);

            _ = VisualStateManager.GoToState(root, StateB, true);
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, HalfSecond);
            halfway = root.Opacity;
        });

        await Assert.That(Math.Abs(halfway - HalfwayOpacity) < Tolerance).IsTrue();
    }

    /// <summary>Animations that name their target by name keep the name in the generated transition.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task NamedTargetsAreCopiedToTheGeneratedAnimations()
    {
        var halfway = 0D;
        var rootOpacity = 0D;
        Run((time, dispatcher) =>
        {
            Border part = new();
            static DoubleAnimation Hold(double value)
            {
                var animation = new DoubleAnimation(value, Seconds(HoldMilliseconds));
                Storyboard.SetTargetName(animation, PartName);
                Storyboard.SetTargetProperty(animation, new(OpacityPath));
                return animation;
            }

            var (root, group) = CreateRoot(StateWith(StateA, Hold(FullOpacity)), StateWith(StateB, Hold(LowOpacity)));
            NameScope.SetNameScope(root, new NameScope());
            root.RegisterName(PartName, part);
            _ = group.Transitions.Add(new VisualTransition { To = StateB, GeneratedDuration = Seconds(OneSecond) });
            _ = VisualStateManager.GoToState(root, StateA, false);
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, SettleMilliseconds);

            _ = VisualStateManager.GoToState(root, StateB, true);
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, HalfSecond);
            halfway = part.Opacity;
            rootOpacity = root.Opacity;
        });

        await Assert.That(Math.Abs(halfway - HalfwayOpacity) < Tolerance).IsTrue();
        await Assert.That(rootOpacity).IsEqualTo(FullOpacity);
    }

    /// <summary>A custom visual state manager receives the group and the state, and the base implementation runs the transition.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task CustomVisualStateManagerReceivesTheGroupAndState()
    {
        RecordingManager recorder = null!;
        VisualStateGroup? group = null;
        string? current = null;
        Run((time, dispatcher) =>
        {
            recorder = new();
            var (root, created) = CreateRoot(OpacityStates(FullOpacity, LowOpacity));
            group = created;
            VisualStateManager.SetCustomVisualStateManager(root, recorder);

            _ = VisualStateManager.GoToState(root, StateB, false);
            current = group.CurrentState?.Name;
            Advance(time, dispatcher, TickMilliseconds);
        });

        await Assert.That(recorder.Calls).IsEqualTo(1);
        await Assert.That(recorder.Group).IsSameReferenceAs(group);
        await Assert.That(recorder.State?.Name).IsEqualTo(StateB);
        await Assert.That(recorder.StateName).IsEqualTo(StateB);
        await Assert.That(current).IsEqualTo(StateB);
    }

    /// <summary>A custom visual state manager is called even when no state has the name, and its result is returned.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task CustomVisualStateManagerSeesUnknownStates()
    {
        RecordingManager recorder = null!;
        var moved = false;
        Run((_, _) =>
        {
            recorder = new() { Result = true, CallBase = false };
            var (root, _) = CreateRoot(OpacityStates(FullOpacity, LowOpacity));
            VisualStateManager.SetCustomVisualStateManager(root, recorder);

            moved = VisualStateManager.GoToState(root, StateC, false);
        });

        await Assert.That(recorder.Calls).IsEqualTo(1);
        await Assert.That(recorder.Group).IsNull();
        await Assert.That(recorder.State).IsNull();
        await Assert.That(moved).IsTrue();
    }

    /// <summary>Moving an element directly honours the custom manager of that element and reports no control.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task GoToElementStateUsesTheCustomManagerAndReportsNoControl()
    {
        RecordingManager recorder = null!;
        FrameworkElement? reportedControl = new Border();
        FrameworkElement? reportedRoot = null;
        Run((time, dispatcher) =>
        {
            recorder = new();
            var (root, group) = CreateRoot(OpacityStates(FullOpacity, LowOpacity));
            VisualStateManager.SetCustomVisualStateManager(root, recorder);
            group.CurrentStateChanged += (_, args) =>
            {
                reportedControl = args.Control;
                reportedRoot = args.StateGroupsRoot;
            };

            _ = VisualStateManager.GoToElementState(root, StateB, false);
            Advance(time, dispatcher, TickMilliseconds);
        });

        await Assert.That(recorder.Calls).IsEqualTo(1);
        await Assert.That(recorder.Control).IsNull();
        await Assert.That(reportedControl).IsNull();
        await Assert.That(reportedRoot).IsNotNull();
    }

    /// <summary>The state events report the element that holds the state groups as their sender.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task StateEventsUseTheStateGroupsRootAsSender()
    {
        object? sender = null;
        FrameworkElement? root = null;
        Run((_, _) =>
        {
            var (created, group) = CreateRoot(OpacityStates(FullOpacity, LowOpacity));
            root = created;
            group.CurrentStateChanged += (source, _) => sender = source;

            _ = VisualStateManager.GoToState(created, StateB, false);
        });

        await Assert.That(sender).IsSameReferenceAs(root);
    }

    /// <summary>Creates the states of the opacity tests: each holds an opacity, or has no animation when the opacity is null.</summary>
    /// <param name="first">The opacity the first state holds, or null for no animation.</param>
    /// <param name="second">The opacity the second state holds, or null for no animation.</param>
    /// <returns>The two states.</returns>
    private static VisualState[] OpacityStates(double? first, double? second) =>
    [
        StateWith(StateA, first is { } a ? OpacityHold(a) : null),
        StateWith(StateB, second is { } b ? OpacityHold(b) : null),
    ];

    /// <summary>Creates an animation that moves the opacity of the state groups root to a value and holds it.</summary>
    /// <param name="value">The opacity.</param>
    /// <returns>The animation.</returns>
    private static DoubleAnimation OpacityHold(double value)
    {
        var animation = new DoubleAnimation(value, Seconds(HoldMilliseconds));
        Storyboard.SetTargetProperty(animation, new(OpacityPath));
        return animation;
    }

    /// <summary>Creates a state with a storyboard that holds the given animation.</summary>
    /// <param name="name">The state name.</param>
    /// <param name="animation">The animation, or null for a state without storyboard content.</param>
    /// <returns>The state.</returns>
    private static VisualState StateWith(string name, Timeline? animation)
    {
        var storyboard = new Storyboard();
        if (animation is not null)
        {
            storyboard.Children.Add(animation);
        }

        return new VisualState { Name = name, Storyboard = storyboard };
    }

    /// <summary>Creates an element that holds one group with the given states.</summary>
    /// <param name="states">The states of the group.</param>
    /// <returns>The element and the group.</returns>
    private static (Border Root, VisualStateGroup Group) CreateRoot(params VisualState[] states)
    {
        Border root = new();
        VisualStateGroup group = new() { Name = "Common" };
        foreach (var state in states)
        {
            _ = group.States.Add(state);
        }

        _ = VisualStateManager.GetVisualStateGroups(root).Add(group);
        return (root, group);
    }

    /// <summary>Creates a duration from milliseconds.</summary>
    /// <param name="milliseconds">The milliseconds.</param>
    /// <returns>The duration.</returns>
    private static Duration Seconds(int milliseconds) => new(TimeSpan.FromMilliseconds(milliseconds));

    /// <summary>Moves from the first to the second state through a set of transitions and finds when the changed event is raised.</summary>
    /// <param name="transitions">The from state, to state and generated duration in milliseconds of each transition.</param>
    /// <returns>The elapsed milliseconds when the changed event was observed, or the longest wait when it never was.</returns>
    private static int ChangedAtMilliseconds(params (string? From, string? To, int Milliseconds)[] transitions)
    {
        var observedAt = LongestWait;
        Run((time, dispatcher) =>
        {
            var (root, group) = CreateRoot(OpacityStates(FullOpacity, LowOpacity));
            _ = group.States.Add(new VisualState { Name = StateC });
            foreach (var (from, to, milliseconds) in transitions)
            {
                _ = group.Transitions.Add(new VisualTransition { From = from, To = to, GeneratedDuration = Seconds(milliseconds) });
            }

            _ = VisualStateManager.GoToState(root, StateA, false);
            Advance(time, dispatcher, TickMilliseconds);
            Advance(time, dispatcher, SettleMilliseconds);
            var changed = false;
            group.CurrentStateChanged += (_, _) => changed = true;

            _ = VisualStateManager.GoToState(root, StateB, true);
            for (var elapsed = HalfSecond; elapsed <= LongestWait && !changed; elapsed += HalfSecond)
            {
                Advance(time, dispatcher, HalfSecond);
                if (changed)
                {
                    observedAt = elapsed;
                }
            }
        });

        return observedAt;
    }

    /// <summary>A visual state manager that records what it is asked to do and then optionally defers to the base implementation.</summary>
    private sealed class RecordingManager : VisualStateManager
    {
        /// <summary>Gets the number of calls received.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets or sets a value indicating whether the base implementation runs.</summary>
        public bool CallBase { get; set; } = true;

        /// <summary>Gets the control of the last call.</summary>
        public FrameworkElement? Control { get; private set; }

        /// <summary>Gets the group of the last call.</summary>
        public VisualStateGroup? Group { get; private set; }

        /// <summary>Gets or sets the result returned when the base implementation does not run.</summary>
        public bool Result { get; set; }

        /// <summary>Gets the state of the last call.</summary>
        public VisualState? State { get; private set; }

        /// <summary>Gets the state name of the last call.</summary>
        public string? StateName { get; private set; }

        /// <summary>Records the call.</summary>
        /// <param name="control">The control.</param>
        /// <param name="stateGroupsRoot">The element that holds the state groups.</param>
        /// <param name="stateName">The state name.</param>
        /// <param name="group">The group.</param>
        /// <param name="state">The state.</param>
        /// <param name="useTransitions">Whether transitions play.</param>
        /// <returns>The result of the base call or the configured result.</returns>
        protected override bool GoToStateCore(
            FrameworkElement? control,
            FrameworkElement stateGroupsRoot,
            string stateName,
            VisualStateGroup? group,
            VisualState? state,
            bool useTransitions)
        {
            Calls++;
            Control = control;
            Group = group;
            State = state;
            StateName = stateName;
            return CallBase ? base.GoToStateCore(control, stateGroupsRoot, stateName, group, state, useTransitions) : Result;
        }
    }
}
