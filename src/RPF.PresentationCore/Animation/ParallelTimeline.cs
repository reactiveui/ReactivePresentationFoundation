// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Media.Animation;

/// <summary>Runs child timelines in parallel relative to each parent iteration.</summary>
public class ParallelTimeline : TimelineGroup
{
    /// <summary>Identifies the synchronized clock slipping behavior.</summary>
    public static readonly DependencyProperty SlipBehaviorProperty = DependencyProperty.Register(
        nameof(SlipBehavior),
        typeof(SlipBehavior),
        typeof(ParallelTimeline),
        new(SlipBehavior.Grow),
        static value => value is SlipBehavior.Grow or SlipBehavior.Slip);

    /// <summary>Initializes a new instance of the <see cref="ParallelTimeline"/> class.</summary>
    public ParallelTimeline()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ParallelTimeline"/> class.</summary>
    /// <param name="beginTime">The delay before this group begins.</param>
    public ParallelTimeline(TimeSpan? beginTime)
        : base(beginTime)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ParallelTimeline"/> class.</summary>
    /// <param name="beginTime">The delay before this group begins.</param>
    /// <param name="duration">The forward iteration duration.</param>
    public ParallelTimeline(TimeSpan? beginTime, Duration duration)
        : base(beginTime, duration)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ParallelTimeline"/> class.</summary>
    /// <param name="beginTime">The delay before this group begins.</param>
    /// <param name="duration">The forward iteration duration.</param>
    /// <param name="repeatBehavior">The repetition interval.</param>
    public ParallelTimeline(TimeSpan? beginTime, Duration duration, RepeatBehavior repeatBehavior)
        : base(beginTime, duration, repeatBehavior)
    {
    }

    /// <summary>Gets or sets the behavior used for synchronized media slipping.</summary>
    [DefaultValue(SlipBehavior.Grow)]
    public SlipBehavior SlipBehavior
    {
        get => (SlipBehavior)GetValue(SlipBehaviorProperty)!;
        set => SetValue(SlipBehaviorProperty, value);
    }

    /// <summary>Copies this group and its child descriptions.</summary>
    /// <returns>The mutable group.</returns>
    public new ParallelTimeline Clone() => (ParallelTimeline)base.Clone();

    /// <summary>Copies current values of this group and its child descriptions.</summary>
    /// <returns>The mutable group.</returns>
    public new ParallelTimeline CloneCurrentValue() => (ParallelTimeline)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new ParallelTimeline();

    /// <inheritdoc/>
    protected override Duration GetNaturalDurationCore(Clock clock)
    {
        var duration = new Duration(TimeSpan.Zero);
        var unresolved = false;
        foreach (var child in ((ClockGroup)clock).Children)
        {
            var end = child.EndOfActivePeriod;
            if (end == Duration.Forever)
            {
                return Duration.Forever;
            }

            if (end == Duration.Automatic)
            {
                unresolved = true;
            }
            else if (end > duration)
            {
                duration = end;
            }
        }

        return unresolved ? Duration.Automatic : duration;
    }
}
