// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;

namespace System.Windows.Media.Animation;

/// <summary>Runs a parallel collection of child clocks from its current iteration time.</summary>
public class ClockGroup : Clock
{
    /// <summary>Stores the immutable child-clock topology.</summary>
    private readonly List<Clock> _children = [];

    /// <summary>Initializes a new instance of the <see cref="ClockGroup"/> class.</summary>
    /// <param name="timelineGroup">The group description to capture.</param>
    protected internal ClockGroup(TimelineGroup timelineGroup)
        : base(timelineGroup)
    {
    }

    /// <summary>Gets a read-only view over this group's child clocks.</summary>
    public ClockCollection Children
    {
        get
        {
            VerifyAccess();
            return new(this, _children.Count == 0 ? null : _children);
        }
    }

    /// <summary>Gets the immutable group description.</summary>
    public new TimelineGroup Timeline => (TimelineGroup)base.Timeline;

    /// <inheritdoc/>
    internal override void BuildTree()
    {
        if (Timeline.Children is { } timelines)
        {
            foreach (var timeline in timelines)
            {
                var child = timeline.AllocateClock();
                child.AttachToParent(this);
                child.BuildTree();
                _children.Add(child);
            }
        }

        InitializeGroupDuration();
    }

    /// <inheritdoc/>
    internal override void ValidateTree()
    {
        base.ValidateTree();
        ValidateSlipSettings(true);
    }

    /// <summary>Recalculates the current natural duration after child metadata changes.</summary>
    internal void RefreshNaturalDuration()
    {
        InitializeGroupDuration();
        PublishDurationChange();
    }

    /// <inheritdoc/>
    internal override void DiscontinueChildren()
    {
        ExceptionDispatchInfo? failure = null;
        foreach (var child in _children)
        {
            try
            {
                child.DiscontinueFromParent();
            }
            catch (Exception exception)
            {
                failure ??= ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Validates the WPF restrictions on synchronized groups before starting a tree.</summary>
    /// <param name="isRoot">Whether this group is the tree root.</param>
    internal void ValidateSlipSettings(bool isRoot)
    {
        if (_children.Count == 0)
        {
            return;
        }

        if (Timeline is ParallelTimeline { SlipBehavior: SlipBehavior.Slip } &&
            (!isRoot || Timeline.RepeatBehavior.HasDuration || Timeline.AutoReverse || Timeline.AccelerationRatio > 0 || Timeline.DecelerationRatio > 0))
        {
            throw new NotSupportedException("Synchronized slipping requires a simple root parallel timeline.");
        }

        foreach (var child in _children)
        {
            if (child is ClockGroup group)
            {
                group.ValidateSlipSettings(false);
            }
            else
            {
                child.ValidateTree();
            }
        }
    }

    /// <summary>Updates all children while preserving the first publication failure.</summary>
    /// <param name="failure">The first callback failure, if any.</param>
    internal override void UpdateChildren(ref ExceptionDispatchInfo? failure)
    {
        foreach (var child in _children)
        {
            try
            {
                child.UpdateFromParent();
            }
            catch (Exception exception)
            {
                failure ??= ExceptionDispatchInfo.Capture(exception);
            }
        }
    }

    /// <summary>Delivers removal to every descendant even if a callback fails.</summary>
    /// <param name="failure">The first callback failure, if any.</param>
    internal override void RemoveChildren(ref ExceptionDispatchInfo? failure)
    {
        foreach (var child in _children)
        {
            try
            {
                child.PublishRemoval(ref failure);
            }
            catch (Exception exception)
            {
                failure ??= ExceptionDispatchInfo.Capture(exception);
            }
        }
    }
}
