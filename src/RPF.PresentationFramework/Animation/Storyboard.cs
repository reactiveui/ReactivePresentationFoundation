// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.CompilerServices;

namespace System.Windows.Media.Animation;

/// <summary>Groups animations that target elements and controls their playback.</summary>
/// <remarks>Animations apply to <see cref="UIElement"/> and <see cref="ContentElement"/> targets; other targets are skipped.
/// Template-scoped names resolve against the containing object.</remarks>
public class Storyboard : ParallelTimeline
{
    /// <summary>Identifies the attached name of the element an animation targets.</summary>
    public static readonly DependencyProperty TargetNameProperty = DependencyProperty.RegisterAttached("TargetName", typeof(string), typeof(Storyboard));

    /// <summary>Identifies the attached object an animation targets.</summary>
    public static readonly DependencyProperty TargetProperty = DependencyProperty.RegisterAttached("Target", typeof(DependencyObject), typeof(Storyboard), PropertyMetadata.CreateLiveReference());

    /// <summary>Identifies the attached property path an animation targets.</summary>
    public static readonly DependencyProperty TargetPropertyProperty = DependencyProperty.RegisterAttached(nameof(TargetProperty), typeof(PropertyPath), typeof(Storyboard));

    /// <summary>Stores the controller of each containing object that has begun this storyboard.</summary>
    private readonly ConditionalWeakTable<DependencyObject, ClockController> _controllers = new();

    /// <summary>Stores the controller used when the storyboard begins without a containing object.</summary>
    private ClockController? _defaultController;

    /// <summary>Gets the object an animation targets.</summary>
    /// <param name="element">The animation timeline.</param>
    /// <returns>The target, or null when none is set.</returns>
    public static DependencyObject? GetTarget(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (DependencyObject?)element.GetValue(TargetProperty);
    }

    /// <summary>Gets the name of the element an animation targets.</summary>
    /// <param name="element">The animation timeline.</param>
    /// <returns>The name, or null when none is set.</returns>
    public static string? GetTargetName(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (string?)element.GetValue(TargetNameProperty);
    }

    /// <summary>Gets the property an animation targets.</summary>
    /// <param name="element">The animation timeline.</param>
    /// <returns>The property path, or null when none is set.</returns>
    public static PropertyPath? GetTargetProperty(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (PropertyPath?)element.GetValue(TargetPropertyProperty);
    }

    /// <summary>Sets the object an animation targets.</summary>
    /// <param name="element">The animation timeline.</param>
    /// <param name="value">The target.</param>
    public static void SetTarget(DependencyObject element, DependencyObject? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TargetProperty, value);
    }

    /// <summary>Sets the name of the element an animation targets.</summary>
    /// <param name="element">The animation timeline.</param>
    /// <param name="name">The name.</param>
    public static void SetTargetName(DependencyObject element, string? name)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TargetNameProperty, name);
    }

    /// <summary>Sets the property an animation targets.</summary>
    /// <param name="element">The animation timeline.</param>
    /// <param name="path">The property path.</param>
    public static void SetTargetProperty(DependencyObject element, PropertyPath? path)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TargetPropertyProperty, path);
    }

    /// <summary>Begins the storyboard without a containing object.</summary>
    public void Begin() => BeginCore(null, HandoffBehavior.SnapshotAndReplace, false);

    /// <summary>Begins the storyboard for a containing content element.</summary>
    /// <param name="containingObject">The containing object.</param>
    public void Begin(FrameworkContentElement containingObject) => BeginCore(containingObject, HandoffBehavior.SnapshotAndReplace, false);

    /// <summary>Begins the storyboard for a containing content element.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <param name="isControllable">Whether the playback can be controlled.</param>
    public void Begin(FrameworkContentElement containingObject, bool isControllable) => BeginCore(containingObject, HandoffBehavior.SnapshotAndReplace, isControllable);

    /// <summary>Begins the storyboard for a containing content element.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <param name="handoffBehavior">How existing animations on the targets are handled.</param>
    public void Begin(FrameworkContentElement containingObject, HandoffBehavior handoffBehavior) => BeginCore(containingObject, handoffBehavior, false);

    /// <summary>Begins the storyboard for a containing content element.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <param name="handoffBehavior">How existing animations on the targets are handled.</param>
    /// <param name="isControllable">Whether the playback can be controlled.</param>
    public void Begin(FrameworkContentElement containingObject, HandoffBehavior handoffBehavior, bool isControllable) => BeginCore(containingObject, handoffBehavior, isControllable);

    /// <summary>Begins the storyboard for a containing element.</summary>
    /// <param name="containingObject">The containing object.</param>
    public void Begin(FrameworkElement containingObject) => BeginCore(containingObject, HandoffBehavior.SnapshotAndReplace, false);

    /// <summary>Begins the storyboard for a containing element.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <param name="isControllable">Whether the playback can be controlled.</param>
    public void Begin(FrameworkElement containingObject, bool isControllable) => BeginCore(containingObject, HandoffBehavior.SnapshotAndReplace, isControllable);

    /// <summary>Begins the storyboard for a containing element and template.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <param name="frameworkTemplate">The template that scopes the target names.</param>
    public void Begin(FrameworkElement containingObject, FrameworkTemplate frameworkTemplate) =>
        BeginCore(containingObject, HandoffBehavior.SnapshotAndReplace, false, frameworkTemplate);

    /// <summary>Begins the storyboard for a containing element and template.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <param name="frameworkTemplate">The template that scopes the target names.</param>
    /// <param name="isControllable">Whether the playback can be controlled.</param>
    public void Begin(FrameworkElement containingObject, FrameworkTemplate frameworkTemplate, bool isControllable) =>
        BeginCore(containingObject, HandoffBehavior.SnapshotAndReplace, isControllable, frameworkTemplate);

    /// <summary>Begins the storyboard for a containing element and template.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <param name="frameworkTemplate">The template that scopes the target names.</param>
    /// <param name="handoffBehavior">How existing animations on the targets are handled.</param>
    public void Begin(FrameworkElement containingObject, FrameworkTemplate frameworkTemplate, HandoffBehavior handoffBehavior) =>
        BeginCore(containingObject, handoffBehavior, false, frameworkTemplate);

    /// <summary>Begins the storyboard for a containing element and template.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <param name="frameworkTemplate">The template that scopes the target names.</param>
    /// <param name="handoffBehavior">How existing animations on the targets are handled.</param>
    /// <param name="isControllable">Whether the playback can be controlled.</param>
    public void Begin(FrameworkElement containingObject, FrameworkTemplate frameworkTemplate, HandoffBehavior handoffBehavior, bool isControllable) =>
        BeginCore(containingObject, handoffBehavior, isControllable, frameworkTemplate);

    /// <summary>Begins the storyboard for a containing element.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <param name="handoffBehavior">How existing animations on the targets are handled.</param>
    public void Begin(FrameworkElement containingObject, HandoffBehavior handoffBehavior) => BeginCore(containingObject, handoffBehavior, false);

    /// <summary>Begins the storyboard for a containing element.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <param name="handoffBehavior">How existing animations on the targets are handled.</param>
    /// <param name="isControllable">Whether the playback can be controlled.</param>
    public void Begin(FrameworkElement containingObject, HandoffBehavior handoffBehavior, bool isControllable) => BeginCore(containingObject, handoffBehavior, isControllable);

    /// <summary>Creates a copy of the storyboard.</summary>
    /// <returns>The copy.</returns>
    public new Storyboard Clone() => (Storyboard)base.Clone();

    /// <summary>Gets the speed ratio of the storyboard launched without a containing object.</summary>
    /// <returns>The global speed, or 1 when the storyboard is not running.</returns>
    public double GetCurrentGlobalSpeed() => ClockFor(null)?.CurrentGlobalSpeed ?? 1D;

    /// <summary>Gets the speed ratio of the storyboard launched for a containing content element.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <returns>The global speed, or null when the storyboard is not running for the object.</returns>
    public double? GetCurrentGlobalSpeed(FrameworkContentElement containingObject) => ClockFor(containingObject)?.CurrentGlobalSpeed;

    /// <summary>Gets the speed ratio of the storyboard launched for a containing element.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <returns>The global speed, or null when the storyboard is not running for the object.</returns>
    public double? GetCurrentGlobalSpeed(FrameworkElement containingObject) => ClockFor(containingObject)?.CurrentGlobalSpeed;

    /// <summary>Gets the current iteration of the storyboard launched without a containing object.</summary>
    /// <returns>The iteration, or 0 when the storyboard is not running.</returns>
    public int GetCurrentIteration() => ClockFor(null)?.CurrentIteration ?? 0;

    /// <summary>Gets the current iteration of the storyboard launched for a containing content element.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <returns>The iteration, or null when the storyboard is not running for the object.</returns>
    public int? GetCurrentIteration(FrameworkContentElement containingObject) => ClockFor(containingObject)?.CurrentIteration;

    /// <summary>Gets the current iteration of the storyboard launched for a containing element.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <returns>The iteration, or null when the storyboard is not running for the object.</returns>
    public int? GetCurrentIteration(FrameworkElement containingObject) => ClockFor(containingObject)?.CurrentIteration;

    /// <summary>Gets the progress of the storyboard launched without a containing object.</summary>
    /// <returns>The progress, or 0 when the storyboard is not running.</returns>
    public double GetCurrentProgress() => ClockFor(null)?.CurrentProgress ?? 0D;

    /// <summary>Gets the progress of the storyboard launched for a containing content element.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <returns>The progress, or null when the storyboard is not running for the object.</returns>
    public double? GetCurrentProgress(FrameworkContentElement containingObject) => ClockFor(containingObject)?.CurrentProgress;

    /// <summary>Gets the progress of the storyboard launched for a containing element.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <returns>The progress, or null when the storyboard is not running for the object.</returns>
    public double? GetCurrentProgress(FrameworkElement containingObject) => ClockFor(containingObject)?.CurrentProgress;

    /// <summary>Gets the state of the storyboard launched without a containing object.</summary>
    /// <returns>The state, or stopped when the storyboard is not running.</returns>
    public ClockState GetCurrentState() => ClockFor(null)?.CurrentState ?? ClockState.Stopped;

    /// <summary>Gets the state of the storyboard launched for a containing content element.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <returns>The state, or stopped when the storyboard is not running for the object.</returns>
    public ClockState GetCurrentState(FrameworkContentElement containingObject) => ClockFor(containingObject)?.CurrentState ?? ClockState.Stopped;

    /// <summary>Gets the state of the storyboard launched for a containing element.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <returns>The state, or stopped when the storyboard is not running for the object.</returns>
    public ClockState GetCurrentState(FrameworkElement containingObject) => ClockFor(containingObject)?.CurrentState ?? ClockState.Stopped;

    /// <summary>Gets the current time of the storyboard launched without a containing object.</summary>
    /// <returns>The time, or zero when the storyboard is not running.</returns>
    public TimeSpan GetCurrentTime() => ClockFor(null)?.CurrentTime ?? TimeSpan.Zero;

    /// <summary>Gets the current time of the storyboard launched for a containing content element.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <returns>The time, or null when the storyboard is not running for the object.</returns>
    public TimeSpan? GetCurrentTime(FrameworkContentElement containingObject) => ClockFor(containingObject)?.CurrentTime;

    /// <summary>Gets the current time of the storyboard launched for a containing element.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <returns>The time, or null when the storyboard is not running for the object.</returns>
    public TimeSpan? GetCurrentTime(FrameworkElement containingObject) => ClockFor(containingObject)?.CurrentTime;

    /// <summary>Gets whether the storyboard launched without a containing object is paused.</summary>
    /// <returns>Whether the storyboard is paused.</returns>
    public bool GetIsPaused() => ClockFor(null)?.IsPaused ?? false;

    /// <summary>Gets whether the storyboard launched for a containing content element is paused.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <returns>Whether the storyboard is paused.</returns>
    public bool GetIsPaused(FrameworkContentElement containingObject) => ClockFor(containingObject)?.IsPaused ?? false;

    /// <summary>Gets whether the storyboard launched for a containing element is paused.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <returns>Whether the storyboard is paused.</returns>
    public bool GetIsPaused(FrameworkElement containingObject) => ClockFor(containingObject)?.IsPaused ?? false;

    /// <summary>Pauses the storyboard launched without a containing object.</summary>
    public void Pause() => ControllerFor(null)?.Pause();

    /// <summary>Pauses the storyboard launched for a containing content element.</summary>
    /// <param name="containingObject">The containing object.</param>
    public void Pause(FrameworkContentElement containingObject) => ControllerFor(containingObject)?.Pause();

    /// <summary>Pauses the storyboard launched for a containing element.</summary>
    /// <param name="containingObject">The containing object.</param>
    public void Pause(FrameworkElement containingObject) => ControllerFor(containingObject)?.Pause();

    /// <summary>Removes the storyboard launched without a containing object.</summary>
    public void Remove() => ControllerFor(null)?.Remove();

    /// <summary>Removes the storyboard launched for a containing content element.</summary>
    /// <param name="containingObject">The containing object.</param>
    public void Remove(FrameworkContentElement containingObject) => ControllerFor(containingObject)?.Remove();

    /// <summary>Removes the storyboard launched for a containing element.</summary>
    /// <param name="containingObject">The containing object.</param>
    public void Remove(FrameworkElement containingObject) => ControllerFor(containingObject)?.Remove();

    /// <summary>Resumes the storyboard launched without a containing object.</summary>
    public void Resume() => ControllerFor(null)?.Resume();

    /// <summary>Resumes the storyboard launched for a containing content element.</summary>
    /// <param name="containingObject">The containing object.</param>
    public void Resume(FrameworkContentElement containingObject) => ControllerFor(containingObject)?.Resume();

    /// <summary>Resumes the storyboard launched for a containing element.</summary>
    /// <param name="containingObject">The containing object.</param>
    public void Resume(FrameworkElement containingObject) => ControllerFor(containingObject)?.Resume();

    /// <summary>Seeks the storyboard launched without a containing object from the beginning.</summary>
    /// <param name="offset">The offset.</param>
    public void Seek(TimeSpan offset) => SeekCore(null, offset, TimeSeekOrigin.BeginTime, false);

    /// <summary>Seeks the storyboard launched without a containing object.</summary>
    /// <param name="offset">The offset.</param>
    /// <param name="origin">The point the offset is measured from.</param>
    public void Seek(TimeSpan offset, TimeSeekOrigin origin) => SeekCore(null, offset, origin, false);

    /// <summary>Seeks the storyboard launched for a containing content element.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="origin">The point the offset is measured from.</param>
    public void Seek(FrameworkContentElement containingObject, TimeSpan offset, TimeSeekOrigin origin) => SeekCore(containingObject, offset, origin, false);

    /// <summary>Seeks the storyboard launched for a containing element.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="origin">The point the offset is measured from.</param>
    public void Seek(FrameworkElement containingObject, TimeSpan offset, TimeSeekOrigin origin) => SeekCore(containingObject, offset, origin, false);

    /// <summary>Seeks the storyboard launched without a containing object to the last tick boundary.</summary>
    /// <param name="offset">The offset.</param>
    public void SeekAlignedToLastTick(TimeSpan offset) => SeekCore(null, offset, TimeSeekOrigin.BeginTime, true);

    /// <summary>Seeks the storyboard launched without a containing object to the last tick boundary.</summary>
    /// <param name="offset">The offset.</param>
    /// <param name="origin">The point the offset is measured from.</param>
    public void SeekAlignedToLastTick(TimeSpan offset, TimeSeekOrigin origin) => SeekCore(null, offset, origin, true);

    /// <summary>Seeks the storyboard launched for a containing content element to the last tick boundary.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="origin">The point the offset is measured from.</param>
    public void SeekAlignedToLastTick(FrameworkContentElement containingObject, TimeSpan offset, TimeSeekOrigin origin) => SeekCore(containingObject, offset, origin, true);

    /// <summary>Seeks the storyboard launched for a containing element to the last tick boundary.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="origin">The point the offset is measured from.</param>
    public void SeekAlignedToLastTick(FrameworkElement containingObject, TimeSpan offset, TimeSeekOrigin origin) => SeekCore(containingObject, offset, origin, true);

    /// <summary>Sets the speed ratio of the storyboard launched without a containing object.</summary>
    /// <param name="speedRatio">The speed ratio.</param>
    public void SetSpeedRatio(double speedRatio) => SetSpeedRatioCore(null, speedRatio);

    /// <summary>Sets the speed ratio of the storyboard launched for a containing content element.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <param name="speedRatio">The speed ratio.</param>
    public void SetSpeedRatio(FrameworkContentElement containingObject, double speedRatio) => SetSpeedRatioCore(containingObject, speedRatio);

    /// <summary>Sets the speed ratio of the storyboard launched for a containing element.</summary>
    /// <param name="containingObject">The containing object.</param>
    /// <param name="speedRatio">The speed ratio.</param>
    public void SetSpeedRatio(FrameworkElement containingObject, double speedRatio) => SetSpeedRatioCore(containingObject, speedRatio);

    /// <summary>Jumps the storyboard launched without a containing object to the end of its fill.</summary>
    public void SkipToFill() => ControllerFor(null)?.SkipToFill();

    /// <summary>Jumps the storyboard launched for a containing content element to the end of its fill.</summary>
    /// <param name="containingObject">The containing object.</param>
    public void SkipToFill(FrameworkContentElement containingObject) => ControllerFor(containingObject)?.SkipToFill();

    /// <summary>Jumps the storyboard launched for a containing element to the end of its fill.</summary>
    /// <param name="containingObject">The containing object.</param>
    public void SkipToFill(FrameworkElement containingObject) => ControllerFor(containingObject)?.SkipToFill();

    /// <summary>Stops the storyboard launched without a containing object.</summary>
    public void Stop() => ControllerFor(null)?.Stop();

    /// <summary>Stops the storyboard launched for a containing content element.</summary>
    /// <param name="containingObject">The containing object.</param>
    public void Stop(FrameworkContentElement containingObject) => ControllerFor(containingObject)?.Stop();

    /// <summary>Stops the storyboard launched for a containing element.</summary>
    /// <param name="containingObject">The containing object.</param>
    public void Stop(FrameworkElement containingObject) => ControllerFor(containingObject)?.Stop();

    /// <summary>Creates a fresh storyboard for the clone machinery.</summary>
    /// <returns>An empty storyboard of the same runtime type.</returns>
    protected override Freezable CreateInstanceCore() => new Storyboard();

    /// <summary>Finds the object an animation targets within a containing object.</summary>
    /// <param name="timeline">The animation timeline.</param>
    /// <param name="containingObject">The containing object, or null.</param>
    /// <param name="template">The template whose parts the target names refer to, or null.</param>
    /// <returns>The target, or null when none resolves.</returns>
    private static DependencyObject? ResolveTarget(Timeline timeline, DependencyObject? containingObject, FrameworkTemplate? template)
    {
        if (GetTargetName(timeline) is not { Length: > 0 } name)
        {
            return GetTarget(timeline) ?? containingObject;
        }

        // A storyboard begun for a template names the parts of that template.
        return template is not null && containingObject is FrameworkElement templatedParent
            ? template.FindName(name, templatedParent) as DependencyObject
            : FindNamedTarget(containingObject, name);
    }

    /// <summary>Finds a named object within a containing object.</summary>
    /// <param name="containingObject">The containing object, or null.</param>
    /// <param name="name">The name to find.</param>
    /// <returns>The named object, or null when none is found.</returns>
    private static DependencyObject? FindNamedTarget(DependencyObject? containingObject, string name) => containingObject switch
    {
        FrameworkElement element => element.FindName(name) as DependencyObject,
        FrameworkContentElement content => content.FindName(name) as DependencyObject,
        _ => null,
    };

    /// <summary>Finds the dependency property an animation targets on its target.</summary>
    /// <param name="timeline">The animation timeline.</param>
    /// <param name="target">The target object.</param>
    /// <returns>The property, or null when none resolves.</returns>
    private static DependencyProperty? ResolveProperty(Timeline timeline, DependencyObject target)
    {
        var propertyPath = GetTargetProperty(timeline);
        if (propertyPath?.Path is not { Length: > 0 } path)
        {
            return null;
        }

        var name = path.Trim('(', ')');
        if (path.Length != name.Length &&
            int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out var index))
        {
            return index < propertyPath.PathParameters.Count && propertyPath.PathParameters[index] is DependencyProperty parameter
                ? parameter
                : throw new InvalidOperationException("The animation accessor must resolve to a dependency property.");
        }

        var dot = name.LastIndexOf('.');
        return DependencyProperty.FromName(dot < 0 ? name : name[(dot + 1)..], target.GetType());
    }

    /// <summary>Finds the dependency property an animation targets and the object that owns it, which is the target itself unless the path reaches into an object the target holds.</summary>
    /// <param name="timeline">The animation timeline.</param>
    /// <param name="target">The target object.</param>
    /// <param name="owner">The object that owns the animated property.</param>
    /// <returns>The property, or null when none resolves.</returns>
    private static DependencyProperty? ResolveAnimatedProperty(Timeline timeline, DependencyObject target, out DependencyObject owner)
    {
        owner = target;
        return GetTargetProperty(timeline) is { } path && StoryboardPropertyPath.IsNested(path.Path)
            ? StoryboardPropertyPath.Resolve(path, target, out owner)
            : ResolveProperty(timeline, target);
    }

    /// <summary>Applies one animation clock to its target when both resolve.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="property">The animated property.</param>
    /// <param name="clock">The clock.</param>
    /// <param name="handoffBehavior">How existing animations on the target are handled.</param>
    private static void ApplyToTarget(DependencyObject target, DependencyProperty property, AnimationClock clock, HandoffBehavior handoffBehavior)
    {
        if (target is UIElement element)
        {
            element.ApplyElementAnimationClock(property, clock, handoffBehavior);
        }
        else if (target is ContentElement content)
        {
            content.ApplyElementAnimationClock(property, clock, handoffBehavior);
        }
        else if (target is Animatable animatable)
        {
            animatable.ApplyAnimationClock(property, clock, handoffBehavior);
        }
    }

    /// <summary>Begins the storyboard for a containing object and binds each animation to its target.</summary>
    /// <param name="containingObject">The containing object, or null.</param>
    /// <param name="handoffBehavior">How existing animations on the targets are handled.</param>
    /// <param name="isControllable">Whether the playback can be controlled.</param>
    /// <param name="template">The template whose parts the target names refer to, or null for the names of the containing object.</param>
    private void BeginCore(DependencyObject? containingObject, HandoffBehavior handoffBehavior, bool isControllable, FrameworkTemplate? template = null)
    {
        var root = (ClockGroup)CreateClock(isControllable);
        var timelines = new List<Timeline>(Children);
        var clocks = new List<Clock>(root.Children);
        for (var index = 0; index < timelines.Count && index < clocks.Count; index++)
        {
            if (clocks[index] is AnimationClock clock &&
                ResolveTarget(timelines[index], containingObject, template) is { } target &&
                ResolveAnimatedProperty(timelines[index], target, out var owner) is { } property)
            {
                ApplyToTarget(owner, property, clock, handoffBehavior);
            }
        }

        if (root.Controller is not { } controller)
        {
            return;
        }

        if (containingObject is null)
        {
            _defaultController = controller;
        }
        else
        {
            _controllers.AddOrUpdate(containingObject, controller);
        }
    }

    /// <summary>Seeks the storyboard launched for a containing object.</summary>
    /// <param name="containingObject">The containing object, or null.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="origin">The point the offset is measured from.</param>
    /// <param name="alignedToLastTick">Whether the seek aligns to the last tick.</param>
    private void SeekCore(DependencyObject? containingObject, TimeSpan offset, TimeSeekOrigin origin, bool alignedToLastTick)
    {
        if (ControllerFor(containingObject) is not { } controller)
        {
            return;
        }

        if (alignedToLastTick)
        {
            controller.SeekAlignedToLastTick(offset, origin);
        }
        else
        {
            controller.Seek(offset, origin);
        }
    }

    /// <summary>Sets the speed ratio of the storyboard launched for a containing object.</summary>
    /// <param name="containingObject">The containing object, or null.</param>
    /// <param name="speedRatio">The speed ratio.</param>
    private void SetSpeedRatioCore(DependencyObject? containingObject, double speedRatio) => ControllerFor(containingObject)?.SpeedRatio = speedRatio;

    /// <summary>Gets the controller of the storyboard launched for a containing object.</summary>
    /// <param name="containingObject">The containing object, or null for the storyboard launched without one.</param>
    /// <returns>The controller, or null when the storyboard is not running for the object.</returns>
    private ClockController? ControllerFor(DependencyObject? containingObject)
    {
        if (containingObject is null)
        {
            return _defaultController;
        }

        return _controllers.TryGetValue(containingObject, out var controller) ? controller : null;
    }

    /// <summary>Gets the clock of the storyboard launched for a containing object.</summary>
    /// <param name="containingObject">The containing object, or null.</param>
    /// <returns>The clock, or null when the storyboard is not running for the object.</returns>
    private Clock? ClockFor(DependencyObject? containingObject) => ControllerFor(containingObject)?.Clock;
}
