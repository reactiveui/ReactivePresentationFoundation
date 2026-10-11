// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Media.Animation;

/// <summary>Describes a timeline containing child timelines.</summary>
[ContentProperty(nameof(Children))]
public abstract class TimelineGroup : Timeline, IAddChild
{
    /// <summary>Identifies the collection of child timelines.</summary>
    public static readonly DependencyProperty ChildrenProperty = DependencyProperty.Register(
        nameof(Children),
        typeof(TimelineCollection),
        typeof(TimelineGroup),
        PropertyMetadata.CreateFreezableDefault(CreateDefaultChildren()));

    /// <summary>Initializes a new instance of the <see cref="TimelineGroup"/> class.</summary>
    protected TimelineGroup()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TimelineGroup"/> class.</summary>
    /// <param name="beginTime">The scheduled beginning.</param>
    protected TimelineGroup(TimeSpan? beginTime)
        : base(beginTime)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TimelineGroup"/> class.</summary>
    /// <param name="beginTime">The scheduled beginning.</param>
    /// <param name="duration">The iteration duration.</param>
    protected TimelineGroup(TimeSpan? beginTime, Duration duration)
        : base(beginTime, duration)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TimelineGroup"/> class.</summary>
    /// <param name="beginTime">The scheduled beginning.</param>
    /// <param name="duration">The iteration duration.</param>
    /// <param name="repeatBehavior">The repetition interval.</param>
    protected TimelineGroup(TimeSpan? beginTime, Duration duration, RepeatBehavior repeatBehavior)
        : base(beginTime, duration, repeatBehavior)
    {
    }

    /// <summary>Gets or sets the child timelines.</summary>
    public TimelineCollection Children
    {
        get => (TimelineCollection)GetValue(ChildrenProperty)!;
        set => SetValue(ChildrenProperty, value);
    }

    /// <summary>Copies the base values of this group and its descendants.</summary>
    /// <returns>The mutable group.</returns>
    public new TimelineGroup Clone() => (TimelineGroup)base.Clone();

    /// <summary>Copies the current values of this group and its descendants.</summary>
    /// <returns>The mutable group.</returns>
    public new TimelineGroup CloneCurrentValue() => (TimelineGroup)base.CloneCurrentValue();

    /// <summary>Creates a controllable clock tree from this group.</summary>
    /// <returns>The independently scheduled clock group.</returns>
    public new ClockGroup CreateClock() => (ClockGroup)base.CreateClock();

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Preserves WPF's explicit implementation parameter name child.")]
    void IAddChild.AddChild(object child)
    {
        WritePreamble();
        ArgumentNullException.ThrowIfNull(child);
        AddChild(child);
        WritePostscript();
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Preserves WPF's explicit implementation parameter name childText.")]
    void IAddChild.AddText(string childText)
    {
        WritePreamble();
        ArgumentNullException.ThrowIfNull(childText);
        AddText(childText);
        WritePostscript();
    }

    /// <inheritdoc/>
    protected internal override Clock AllocateClock() => new ClockGroup(this);

    /// <summary>Adds a timeline to the children collection.</summary>
    /// <param name="child">The child timeline.</param>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    protected virtual void AddChild(object child)
    {
        if (child is not Timeline timeline)
        {
            throw new ArgumentException("A child must be a Timeline.", nameof(child));
        }

        Children.Add(timeline);
    }

    /// <summary>Rejects text content.</summary>
    /// <param name="childText">The text content.</param>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    protected virtual void AddText(string childText) => throw new InvalidOperationException("Timeline groups do not accept text children.");

    /// <summary>Creates the frozen prototype for per-owner child collections.</summary>
    /// <returns>The immutable empty collection.</returns>
    private static TimelineCollection CreateDefaultChildren()
    {
        var children = new TimelineCollection();
        children.Freeze();
        return children;
    }
}
