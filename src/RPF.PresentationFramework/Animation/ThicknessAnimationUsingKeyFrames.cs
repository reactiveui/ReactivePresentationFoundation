// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations
using System.Collections;
using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Media.Animation;

/// <summary>Animates thickness values through a sequence of timed key frames.</summary>
[ContentProperty(nameof(KeyFrames))]
public class ThicknessAnimationUsingKeyFrames : ThicknessAnimationBase, IAddChild, IKeyFrameAnimation
{
    /// <summary>Identifies additive composition of key frame values.</summary>
    private static readonly DependencyProperty AdditiveProperty = DependencyProperty.Register(nameof(IsAdditive), typeof(bool), typeof(ThicknessAnimationUsingKeyFrames), new(false));

    /// <summary>Identifies accumulation across completed iterations.</summary>
    private static readonly DependencyProperty CumulativeProperty = DependencyProperty.Register(nameof(IsCumulative), typeof(bool), typeof(ThicknessAnimationUsingKeyFrames), new(false));

    /// <summary>Retains the lazily created owned collection.</summary>
    private ThicknessKeyFrameCollection _keyFrames;

    /// <summary>Caches resolved timing and stable frame order until the graph changes.</summary>
    private volatile ResolvedFrames _resolvedFrames;

    /// <summary>Gets or sets whether values are offsets from the default origin.</summary>
    public bool IsAdditive
    {
        get => (bool)GetValue(AdditiveProperty);
        set => SetValue(AdditiveProperty, value);
    }

    /// <summary>Gets or sets whether completed iterations add the final key frame value.</summary>
    public bool IsCumulative
    {
        get => (bool)GetValue(CumulativeProperty);
        set => SetValue(CumulativeProperty, value);
    }

    /// <summary>Gets or sets the owned key frame collection.</summary>
    public ThicknessKeyFrameCollection KeyFrames
    {
        get
        {
            ReadPreamble();
            if (_keyFrames is null)
            {
                if (IsFrozen)
                {
                    return ThicknessKeyFrameCollection.Empty;
                }

                var collection = new ThicknessKeyFrameCollection();
                OnFreezablePropertyChanged(null, collection);
                _keyFrames = collection;
                WritePostscript();
            }

            return _keyFrames;
        }

        set
        {
            WritePreamble();
            ArgumentNullException.ThrowIfNull(value);
            if (ReferenceEquals(_keyFrames, value))
            {
                return;
            }

            OnFreezablePropertyChanged(_keyFrames, value);
            _keyFrames = value;
            WritePostscript();
        }
    }

    IList IKeyFrameAnimation.KeyFrames
    {
        get => KeyFrames;
        set => KeyFrames = (ThicknessKeyFrameCollection)value;
    }

    /// <summary>Creates a mutable copy of this animation.</summary>
    /// <returns>The copied animation.</returns>
    public new ThicknessAnimationUsingKeyFrames Clone() => (ThicknessAnimationUsingKeyFrames)base.Clone();

    /// <summary>Creates a mutable copy of the current animation values.</summary>
    /// <returns>The copied animation.</returns>
    public new ThicknessAnimationUsingKeyFrames CloneCurrentValue() => (ThicknessAnimationUsingKeyFrames)base.CloneCurrentValue();

    /// <summary>Determines whether the collection contains serializable content.</summary>
    /// <returns>Whether at least one key frame exists.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeKeyFrames()
    {
        ReadPreamble();
        return _keyFrames is { Count: > 0 };
    }

    void IAddChild.AddChild(object value)
    {
        WritePreamble();
        ArgumentNullException.ThrowIfNull(value);
        AddChild(value);
        WritePostscript();
    }

    void IAddChild.AddText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        AddText(text);
    }

    /// <summary>Adds a thickness value key frame supplied by markup.</summary>
    /// <param name="child">The key frame to add.</param>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    protected virtual void AddChild(object child)
    {
        if (child is not ThicknessKeyFrame frame)
        {
            throw new ArgumentException("The child must be a thickness value key frame.", nameof(child));
        }

        _ = KeyFrames.Add(frame);
    }

    /// <summary>Rejects text supplied by markup.</summary>
    /// <param name="childText">The supplied text.</param>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    protected virtual void AddText(string childText) => throw new InvalidOperationException("An animation cannot contain text.");

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new ThicknessAnimationUsingKeyFrames();

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopyFrames((ThicknessAnimationUsingKeyFrames)sourceFreezable, currentValue: false, freeze: false);
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopyFrames((ThicknessAnimationUsingKeyFrames)sourceFreezable, currentValue: true, freeze: false);
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserves the canonical WPF override parameter name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Preserves the canonical WPF override parameter name.")]
    protected override void GetAsFrozenCore(Freezable source)
    {
        base.GetAsFrozenCore(source);
        CopyFrames((ThicknessAnimationUsingKeyFrames)source, currentValue: false, freeze: true);
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserves the canonical WPF override parameter name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Preserves the canonical WPF override parameter name.")]
    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        base.GetCurrentValueAsFrozenCore(source);
        CopyFrames((ThicknessAnimationUsingKeyFrames)source, currentValue: true, freeze: true);
    }

    /// <inheritdoc/>
    protected override bool FreezeCore(bool isChecking)
    {
        var canFreeze = base.FreezeCore(isChecking);
        canFreeze &= Freeze(_keyFrames, isChecking);
        if (canFreeze && _keyFrames is { Count: > 0 })
        {
            _ = GetResolvedFrames();
        }

        return canFreeze;
    }

    /// <inheritdoc/>
    protected override void OnChanged()
    {
        _resolvedFrames = null;
        base.OnChanged();
    }

    /// <inheritdoc/>
    protected sealed override Duration GetNaturalDurationCore(Clock clock)
    {
        var maximum = TimeSpan.Zero;
        var hasExplicitTime = false;
        if (_keyFrames is not null)
        {
            foreach (ThicknessKeyFrame frame in _keyFrames)
            {
                if (frame.KeyTime.Type == KeyTimeType.TimeSpan)
                {
                    hasExplicitTime = true;
                    if (frame.KeyTime.TimeSpan > maximum)
                    {
                        maximum = frame.KeyTime.TimeSpan;
                    }
                }
            }
        }

        return new(hasExplicitTime ? maximum : TimeSpan.FromSeconds(1));
    }

    /// <inheritdoc/>
    protected sealed override Thickness GetCurrentValueCore(Thickness defaultOriginValue, Thickness defaultDestinationValue, AnimationClock animationClock)
    {
        if (_keyFrames is not { Count: > 0 })
        {
            return defaultDestinationValue;
        }

        var frames = GetResolvedFrames();
        var times = frames.Times;
        var order = frames.Order;
        var currentTime = animationClock.CurrentTime ?? TimeSpan.Zero;
        var position = 0;
        while (position < order.Length && times[order[position]] <= currentTime.Ticks)
        {
            position++;
        }

        var value = IsAdditive ? default : defaultOriginValue;
        if (position > 0)
        {
            value = _keyFrames[order[position - 1]].Value;
        }

        if (ShouldInterpolate(frames, position, currentTime.Ticks))
        {
            var previousTime = position == 0 ? 0 : times[order[position - 1]];
            var nextTime = times[order[position]];
            var progress = (double)(currentTime.Ticks - previousTime) / (nextTime - previousTime);
            value = _keyFrames[order[position]].InterpolateValue(value, progress);
        }

        return ApplyIterationOffsets(value, defaultOriginValue, _keyFrames[order[^1]].Value, animationClock.CurrentIteration ?? 1);
    }

    /// <summary>Measures the Euclidean distance between frame values.</summary>
    /// <param name="start">The preceding value.</param>
    /// <param name="end">The following value.</param>
    /// <returns>The distance between the thickness values.</returns>
    private static double Distance(Thickness start, Thickness end)
    {
        var left = end.Left - start.Left;
        var top = end.Top - start.Top;
        var right = end.Right - start.Right;
        var bottom = end.Bottom - start.Bottom;
        return Math.Sqrt((left * left) + (top * top) + (right * right) + (bottom * bottom));
    }

    /// <summary>Determines whether the sample lies between stored frame boundaries.</summary>
    /// <param name="frames">The resolved ordering.</param>
    /// <param name="position">The next frame position.</param>
    /// <param name="ticks">The local sample time.</param>
    /// <returns>Whether to invoke the next frame's interpolation.</returns>
    private static bool ShouldInterpolate(ResolvedFrames frames, int position, long ticks) =>
        position < frames.Order.Length && (position == 0 || frames.Times[frames.Order[position - 1]] != ticks);

    /// <summary>Divides each unresolved block between its surrounding anchors.</summary>
    /// <param name="times">The partially resolved times.</param>
    private static void ResolveUniformTimes(long[] times)
    {
        var index = 0;
        while (index < times.Length)
        {
            if (times[index] != long.MinValue)
            {
                index++;
                continue;
            }

            var start = index;
            while (times[index] == long.MinValue)
            {
                index++;
            }

            var previous = start == 0 ? 0 : times[start - 1];
            var step = (times[index] - previous) / (index - start + 1);
            for (var unresolved = start; unresolved < index; unresolved++)
            {
                times[unresolved] = previous + (step * (unresolved - start + 1));
            }
        }
    }

    /// <summary>Composes cumulative displacement before the additive underlying value.</summary>
    /// <param name="value">The interpolated frame value.</param>
    /// <param name="origin">The underlying property value.</param>
    /// <param name="finalValue">The last frame value.</param>
    /// <param name="iteration">The active repeat iteration.</param>
    /// <returns>The composed output.</returns>
    private Thickness ApplyIterationOffsets(Thickness value, Thickness origin, Thickness finalValue, int iteration)
    {
        if (IsCumulative && iteration > 1)
        {
            value = new(
                value.Left + (finalValue.Left * (iteration - 1)),
                value.Top + (finalValue.Top * (iteration - 1)),
                value.Right + (finalValue.Right * (iteration - 1)),
                value.Bottom + (finalValue.Bottom * (iteration - 1)));
        }

        return IsAdditive ? new(value.Left + origin.Left, value.Top + origin.Top, value.Right + origin.Right, value.Bottom + origin.Bottom) : value;
    }

    /// <summary>Resolves key times once per graph revision and retains stable duplicate ordering.</summary>
    /// <returns>The immutable timing snapshot.</returns>
    private ResolvedFrames GetResolvedFrames()
    {
        if (_resolvedFrames is not null)
        {
            return _resolvedFrames;
        }

        var times = ResolveTimes();
        var order = new int[times.Length];
        for (var index = 0; index < order.Length; index++)
        {
            order[index] = index;
        }

        Array.Sort(order, (left, right) =>
        {
            var comparison = times[left].CompareTo(times[right]);
            return comparison != 0 ? comparison : left.CompareTo(right);
        });
        _resolvedFrames = new(times, order);
        return _resolvedFrames;
    }

    /// <summary>Copies the collection using the active graph copy semantics.</summary>
    /// <param name="source">The source animation.</param>
    /// <param name="currentValue">Whether current values are copied.</param>
    /// <param name="freeze">Whether frozen children can be shared.</param>
    private void CopyFrames(ThicknessAnimationUsingKeyFrames source, bool currentValue, bool freeze)
    {
        var frames = source._keyFrames;
        ThicknessKeyFrameCollection copy = null;
        if (frames is not null)
        {
            copy = (ThicknessKeyFrameCollection)((freeze, currentValue) switch
            {
                (true, true) => frames.GetCurrentValueAsFrozen(),
                (true, false) => frames.GetAsFrozen(),
                (false, true) => frames.CloneCurrentValue(),
                _ => frames.Clone(),
            });
        }

        OnFreezablePropertyChanged(_keyFrames, copy);
        _keyFrames = copy;
    }

    /// <summary>Resolves absolute, percentage, uniform, and paced times in collection order.</summary>
    /// <returns>The resolved time in ticks for each frame.</returns>
    private long[] ResolveTimes()
    {
        var duration = Duration.HasTimeSpan ? Duration.TimeSpan : GetNaturalDurationCore(null).TimeSpan;
        var times = new long[_keyFrames.Count];
        for (var index = 0; index < times.Length; index++)
        {
            var keyTime = _keyFrames[index].KeyTime;
            times[index] = keyTime.Type switch
            {
                KeyTimeType.TimeSpan => keyTime.TimeSpan.Ticks,
                KeyTimeType.Percent => TimeSpan.FromMilliseconds(duration.TotalMilliseconds * keyTime.Percent).Ticks,
                _ => long.MinValue,
            };
        }

        if (times[^1] == long.MinValue)
        {
            times[^1] = duration.Ticks;
        }

        if (_keyFrames[0].KeyTime.Type == KeyTimeType.Paced && times.Length > 1)
        {
            times[0] = 0;
        }

        ResolveUniformTimes(times);
        ResolvePacedTimes(times);
        return times;
    }

    /// <summary>Redistributes interior paced frames in proportion to value distances.</summary>
    /// <param name="times">The uniformly resolved times.</param>
    private void ResolvePacedTimes(long[] times)
    {
        var index = 1;
        while (index < times.Length - 1)
        {
            if (_keyFrames[index].KeyTime.Type != KeyTimeType.Paced)
            {
                index++;
                continue;
            }

            var start = index;
            var distance = 0D;
            while (index < times.Length - 1 && _keyFrames[index].KeyTime.Type == KeyTimeType.Paced)
            {
                distance += Distance(_keyFrames[index - 1].Value, _keyFrames[index].Value);
                index++;
            }

            distance += Distance(_keyFrames[index - 1].Value, _keyFrames[index].Value);
            if (distance > 0)
            {
                var elapsedDistance = 0D;
                var startTime = times[start - 1];
                var interval = TimeSpan.FromTicks(times[index] - startTime);
                for (var paced = start; paced < index; paced++)
                {
                    elapsedDistance += Distance(_keyFrames[paced - 1].Value, _keyFrames[paced].Value);
                    times[paced] = startTime + TimeSpan.FromMilliseconds(interval.TotalMilliseconds * (elapsedDistance / distance)).Ticks;
                }
            }
        }
    }

    /// <summary>Stores resolved time ticks and collection indices without per-tick allocations.</summary>
    /// <param name="Times">The time for each collection position.</param>
    /// <param name="Order">The stable chronological frame indices.</param>
    private sealed record ResolvedFrames(long[] Times, int[] Order);
}
