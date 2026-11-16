// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace RetainedDrawingParitySample;

/// <summary>Composes deterministic WPF animation-clock compatibility into the shared gradient card.</summary>
public partial class GradientParityCard
{
    /// <summary>The compiled XAML animation resource key.</summary>
    private const string GradientOpacityAnimationKey = "GradientOpacityAnimation";

    /// <summary>The compiled XAML additive animation resource key.</summary>
    private const string GradientAdditiveAnimationKey = "GradientAdditiveAnimation";

    /// <summary>The receipt value used before a clock scenario runs.</summary>
    private const string NotRun = "not-run";

    /// <summary>The base opacity under the animation layer.</summary>
    private const double AnimationBaseOpacity = 0.8;

    /// <summary>The WPF oracle value one second into the forward interval.</summary>
    private const double ForwardQuarterOpacity = 0.65;

    /// <summary>The WPF oracle value five seconds into the reversing interval.</summary>
    private const double ReverseQuarterOpacity = 0.35;

    /// <summary>The additive handoff applied above the first clock.</summary>
    private const double AdditiveOpacity = 0.1;

    /// <summary>The replacement clock's constant output.</summary>
    private const double ReplacementOpacity = 0.55;

    /// <summary>The compiled animation's simple-duration length.</summary>
    private const int AnimationDurationSeconds = 4;

    /// <summary>The animation destination.</summary>
    private const double AnimationDestinationOpacity = 0.2;

    /// <summary>The quarter progress value.</summary>
    private const double QuarterProgress = 0.25;

    /// <summary>The reverse-quarter progress value.</summary>
    private const double ReverseQuarterProgress = 0.75;

    /// <summary>The reversed local clock time at the reverse-quarter seek.</summary>
    private const int ReverseClockSeconds = 3;

    /// <summary>The repeated active-period count.</summary>
    private const int RepeatIterations = 2;

    /// <summary>The first reverse-quarter seek position.</summary>
    private const int ReverseQuarterSeekSeconds = 5;

    /// <summary>The start of the second forward iteration.</summary>
    private const int SecondIterationSeekSeconds = 8;

    /// <summary>The end of the second forward interval.</summary>
    private const int SecondForwardEndSeekSeconds = 12;

    /// <summary>The end of the second reverse interval.</summary>
    private const int FillSeekSeconds = 16;

    /// <summary>The bounded dispatcher interval used to publish native WPF controller state.</summary>
    private const int AnimationTickMilliseconds = 40;

    /// <summary>The final clock retained for side-by-side visual comparison.</summary>
    private AnimationClock? _animationClock;

    /// <summary>Remembers that the complete deterministic animation scenario passed.</summary>
    private bool _animationClockPassed;

    /// <summary>Identifies each deterministic clock checkpoint in the compatibility receipt.</summary>
    private string _animationClockDetails = NotRun;

    /// <summary>Identifies first-iteration clock checkpoints.</summary>
    private string _firstIterationDetails = NotRun;

    /// <summary>Identifies clock handoff checkpoints.</summary>
    private string _handoffDetails = NotRun;

    /// <summary>Exercises seek, pause/resume, repeat reversal, clone, handoff, removal, and freeze semantics.</summary>
    /// <returns>Whether every native-WPF oracle checkpoint passed.</returns>
    public bool UseAnimationClock()
    {
        ResetGradient();
        _brush.Opacity = AnimationBaseOpacity;
        var template = ((DoubleAnimation)Resources[GradientOpacityAnimationKey]).Clone();
        _animationClockPassed = RunAnimationClockScenario(template);
        _animationClock = AttachDisplayClock(template);
        var display = VerifyDisplayClock();
        _animationClockDetails = $"{_animationClockDetails},display={display}";
        _animationClockPassed = All(_animationClockPassed, display);
        Report("Controllable AutoReverse, repeat, clone, and handoff clocks", _animationClockPassed);
        return _animationClockPassed;
    }

    /// <summary>Verifies the retained deterministic clock remains attached to both paint paths.</summary>
    /// <returns>Whether the final paused reverse value and ownership state match WPF.</returns>
    public bool VerifyAnimationClock() => _animationClockPassed &&
        VerifyDisplayClock();

    /// <summary>Checks that every supplied compatibility condition passed.</summary>
    /// <param name="conditions">The conditions to aggregate.</param>
    /// <returns><see langword="true"/> when every condition passed.</returns>
    private static bool All(params bool[] conditions) => Array.TrueForAll(conditions, static condition => condition);

    /// <summary>Lets WPF and RPF publish one tick-latched controller transition.</summary>
    private static void PumpAnimationTick()
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(AnimationTickMilliseconds),
        };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            frame.Continue = false;
        };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    /// <summary>Seeks one paused controllable clock from its begin time.</summary>
    /// <param name="clock">The clock to move.</param>
    /// <param name="seconds">The deterministic active-time offset.</param>
    private static void Seek(AnimationClock clock, double seconds) =>
        clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);

    /// <summary>Verifies the retained deterministic clock is attached to both paint paths.</summary>
    /// <returns>Whether the final paused reverse value and ownership state match WPF.</returns>
    private bool VerifyDisplayClock() =>
        _animationClock is { CurrentState: ClockState.Active, CurrentIteration: 1 } &&
        VerifySharedIdentity() &&
        _brush.HasAnimatedProperties &&
        !_brush.CanFreeze &&
        Close(_brush.Opacity, ReverseQuarterOpacity) &&
        Close(_animationClock.CurrentProgress ?? double.NaN, ReverseQuarterProgress);

    /// <summary>Runs the destructive clock checks before the retained display clock is attached.</summary>
    /// <param name="template">The compiled XAML animation description.</param>
    /// <returns>Whether every deterministic checkpoint matched WPF.</returns>
    private bool RunAnimationClockScenario(DoubleAnimation template)
    {
        var primary = template.CreateClock();
        try
        {
            _brush.ApplyAnimationClock(Brush.OpacityProperty, primary);
            PumpAnimationTick();
            primary.Controller!.Pause();
            PumpAnimationTick();
            var firstIteration = VerifyFirstIteration(primary);
            var clones = VerifyCloneSemantics();
            var remainingTimeline = VerifyRemainingTimeline(primary);
            var handoff = VerifyHandoff(primary);
            _animationClockDetails = $"first={firstIteration}({_firstIterationDetails}),clones={clones},timeline={remainingTimeline},handoff={handoff}({_handoffDetails})";
            return All(firstIteration, clones, remainingTimeline, handoff);
        }
        finally
        {
            primary.Controller!.Remove();
        }
    }

    /// <summary>Checks forward, pause/resume, and reverse checkpoints and leaves the clock at five seconds.</summary>
    /// <param name="primary">The primary paused clock.</param>
    /// <returns>Whether the first active period matched WPF.</returns>
    private bool VerifyFirstIteration(AnimationClock primary)
    {
        Seek(primary, 1);
        var forwardQuarter = All(
            Close(_brush.Opacity, ForwardQuarterOpacity),
            primary.CurrentState == ClockState.Active,
            primary.CurrentIteration == 1,
            Close(primary.CurrentProgress ?? double.NaN, QuarterProgress));
        var pausedSpeed = primary.CurrentGlobalSpeed;
        var paused = Close(pausedSpeed ?? double.NaN, 0);
        primary.Controller!.Resume();
        PumpAnimationTick();
        var resumed = !primary.IsPaused && Math.Abs(primary.CurrentGlobalSpeed ?? 0) > 0;
        primary.Controller.Pause();
        PumpAnimationTick();
        Seek(primary, AnimationDurationSeconds);
        var forwardEnd = All(Close(_brush.Opacity, AnimationDestinationOpacity), Close(primary.CurrentProgress ?? double.NaN, 1));
        Seek(primary, ReverseQuarterSeekSeconds);
        var reverseQuarter = All(
            Close(_brush.Opacity, ReverseQuarterOpacity),
            primary.CurrentTime == TimeSpan.FromSeconds(ReverseClockSeconds),
            Close(primary.CurrentProgress ?? double.NaN, ReverseQuarterProgress));
        _firstIterationDetails = $"quarter={forwardQuarter},paused={paused}:{pausedSpeed},resumed={resumed},end={forwardEnd},reverse={reverseQuarter}";
        return All(forwardQuarter, paused, resumed, forwardEnd, reverseQuarter);
    }

    /// <summary>Checks base-value and current-value clone snapshots and their freeze eligibility.</summary>
    /// <returns>Whether clone behavior matched WPF.</returns>
    private bool VerifyCloneSemantics()
    {
        var baseClone = _brush.Clone();
        var currentClone = _brush.CloneCurrentValue();
        var values = All(
            Close(baseClone.Opacity, AnimationBaseOpacity),
            Close(currentClone.Opacity, ReverseQuarterOpacity),
            !baseClone.HasAnimatedProperties,
            !currentClone.HasAnimatedProperties,
            baseClone.CanFreeze,
            currentClone.CanFreeze);
        baseClone.Freeze();
        currentClone.Freeze();
        return All(values, baseClone.IsFrozen, currentClone.IsFrozen);
    }

    /// <summary>Checks the second iteration and fill boundary.</summary>
    /// <param name="primary">The primary paused clock.</param>
    /// <returns>Whether the later timeline matched WPF.</returns>
    private bool VerifyRemainingTimeline(AnimationClock primary)
    {
        Seek(primary, SecondIterationSeekSeconds);
        var secondIteration = All(
            Close(_brush.Opacity, AnimationBaseOpacity),
            primary.CurrentIteration == RepeatIterations,
            Close(primary.CurrentProgress ?? double.NaN, 0));
        Seek(primary, SecondForwardEndSeekSeconds);
        var secondForwardEnd = All(
            Close(_brush.Opacity, AnimationDestinationOpacity),
            primary.CurrentIteration == RepeatIterations);
        Seek(primary, FillSeekSeconds);
        var filling = All(
            Close(_brush.Opacity, AnimationBaseOpacity),
            primary.CurrentState == ClockState.Filling,
            primary.CurrentIteration == RepeatIterations,
            Close(primary.CurrentProgress ?? double.NaN, 0));
        return All(secondIteration, secondForwardEnd, filling);
    }

    /// <summary>Checks composed and replacement clock ownership and removal.</summary>
    /// <param name="primary">The primary paused clock.</param>
    /// <returns>Whether handoff behavior matched WPF.</returns>
    private bool VerifyHandoff(AnimationClock primary)
    {
        AnimationClock? additive = null;
        AnimationClock? replacement = null;
        try
        {
            Seek(primary, 1);
            additive = ((DoubleAnimation)Resources[GradientAdditiveAnimationKey]).Clone().CreateClock();
            _brush.ApplyAnimationClock(Brush.OpacityProperty, additive, HandoffBehavior.Compose);
            PumpAnimationTick();
            additive.Controller!.Pause();
            PumpAnimationTick();
            Seek(additive, 1);
            var composed = Close(_brush.Opacity, ForwardQuarterOpacity + AdditiveOpacity);
            additive.Controller.Remove();
            PumpAnimationTick();
            additive = null;
            var revealedOpacity = _brush.Opacity;
            var revealedAnimated = _brush.HasAnimatedProperties;
            var revealed = All(Close(revealedOpacity, ForwardQuarterOpacity), revealedAnimated);

            replacement = new DoubleAnimation(ReplacementOpacity, ReplacementOpacity, TimeSpan.FromSeconds(AnimationDurationSeconds)).CreateClock();
            _brush.ApplyAnimationClock(Brush.OpacityProperty, replacement, HandoffBehavior.SnapshotAndReplace);
            PumpAnimationTick();
            replacement.Controller!.Pause();
            PumpAnimationTick();
            Seek(replacement, 1);
            var replaced = Close(_brush.Opacity, ReplacementOpacity);
            replacement.Controller.Remove();
            PumpAnimationTick();
            replacement = null;
            var restoredOpacity = _brush.Opacity;
            var restoredAnimated = _brush.HasAnimatedProperties;
            var restoredCanFreeze = _brush.CanFreeze;
            var restored = All(Close(restoredOpacity, AnimationBaseOpacity), !restoredAnimated, restoredCanFreeze);
            _handoffDetails = $"composed={composed},revealed={revealed}:{revealedOpacity:F3}/{revealedAnimated}," +
                $"replaced={replaced},restored={restored}:{restoredOpacity:F3}/{restoredAnimated}/{restoredCanFreeze}";
            return All(composed, revealed, replaced, restored);
        }
        finally
        {
            additive?.Controller?.Remove();
            replacement?.Controller?.Remove();
        }
    }

    /// <summary>Attaches the final paused reverse-quarter clock for visual comparison.</summary>
    /// <param name="template">The compiled XAML animation description.</param>
    /// <returns>The attached controllable clock.</returns>
    private AnimationClock AttachDisplayClock(DoubleAnimation template)
    {
        var display = template.CreateClock();
        _brush.ApplyAnimationClock(Brush.OpacityProperty, display);
        PumpAnimationTick();
        display.Controller!.Pause();
        PumpAnimationTick();
        Seek(display, ReverseQuarterSeekSeconds);
        return display;
    }

    /// <summary>Removes the retained display clock without changing scenario history.</summary>
    private void StopAnimationClock()
    {
        if (_animationClock is null)
        {
            return;
        }

        _animationClock.Controller!.Remove();
        _animationClock = null;
    }

    /// <summary>Runs the deterministic animation scenario from the interactive button.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="e">The routed event.</param>
    private void OnAnimationClock(object sender, System.Windows.RoutedEventArgs e) => _ = UseAnimationClock();
}
