// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Animates a point along the length of a geometric path.</summary>
public class PointAnimationUsingPath : PointAnimationBase
{
    /// <summary>Identifies the path geometry dependency property.</summary>
    public static readonly DependencyProperty PathGeometryProperty = DependencyProperty.Register(nameof(PathGeometry), typeof(PathGeometry), typeof(PointAnimationUsingPath), new((object?)null));

    /// <summary>Identifies additive composition.</summary>
    private static readonly DependencyProperty AdditiveProperty = DependencyProperty.Register(nameof(IsAdditive), typeof(bool), typeof(PointAnimationUsingPath), new(false));

    /// <summary>Identifies cumulative composition.</summary>
    private static readonly DependencyProperty CumulativeProperty = DependencyProperty.Register(nameof(IsCumulative), typeof(bool), typeof(PointAnimationUsingPath), new(false));

    /// <summary>The cached endpoint displacement.</summary>
    private volatile object? _displacement;

    /// <summary>Gets or sets the path sampled by the animation.</summary>
    public PathGeometry? PathGeometry
    {
        get => (PathGeometry?)GetValue(PathGeometryProperty);
        set => SetValue(PathGeometryProperty, value);
    }

    /// <summary>Gets or sets whether output adds to the underlying origin.</summary>
    public bool IsAdditive
    {
        get => (bool)GetValue(AdditiveProperty)!;
        set => SetValue(AdditiveProperty, value);
    }

    /// <summary>Gets or sets whether endpoint displacement accumulates across iterations.</summary>
    public bool IsCumulative
    {
        get => (bool)GetValue(CumulativeProperty)!;
        set => SetValue(CumulativeProperty, value);
    }

    /// <summary>Copies base path-animation values.</summary>
    /// <returns>The independent mutable animation.</returns>
    public new PointAnimationUsingPath Clone() => (PointAnimationUsingPath)base.Clone();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new PointAnimationUsingPath();

    /// <inheritdoc/>
    protected override void OnChanged()
    {
        _displacement = null;
        base.OnChanged();
    }

    /// <inheritdoc/>
    protected override Point GetCurrentValueCore(Point defaultOriginValue, Point defaultDestinationValue, AnimationClock animationClock)
    {
        var path = PathGeometry;
        if (path is null)
        {
            return defaultDestinationValue;
        }

        var value = Sample(path, animationClock.CurrentProgress ?? 0);
        if (IsCumulative && animationClock.CurrentIteration is int iteration && iteration > 1)
        {
            if (_displacement is not Vector displacement)
            {
                displacement = Sample(path, 1) - Sample(path, 0);
                _displacement = displacement;
            }

            value += displacement * (iteration - 1);
        }

        return IsAdditive ? new Point(value.X + defaultOriginValue.X, value.Y + defaultOriginValue.Y) : value;
    }

    /// <summary>Samples a normalized path-length fraction.</summary>
    /// <param name="path">The source geometry.</param>
    /// <param name="progress">The normalized fraction.</param>
    /// <returns>The sampled point.</returns>
    private static Point Sample(PathGeometry path, double progress)
    {
        path.GetPointAtFractionLength(progress, out var point, out _);
        return point;
    }
}
