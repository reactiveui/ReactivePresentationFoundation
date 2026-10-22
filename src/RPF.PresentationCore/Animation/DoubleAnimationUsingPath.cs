// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Animates a coordinate or tangent angle along a geometric path.</summary>
public class DoubleAnimationUsingPath : DoubleAnimationBase
{
    /// <summary>Identifies the path geometry dependency property.</summary>
    public static readonly DependencyProperty PathGeometryProperty = DependencyProperty.Register(
        nameof(PathGeometry),
        typeof(PathGeometry),
        typeof(DoubleAnimationUsingPath),
        new((object?)null));

    /// <summary>Identifies the source component dependency property.</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(PathAnimationSource),
        typeof(DoubleAnimationUsingPath),
        new(PathAnimationSource.X),
        static value => value is PathAnimationSource.X or PathAnimationSource.Y or PathAnimationSource.Angle);

    /// <summary>Converts radians to degrees.</summary>
    private const double DegreesPerRadian = 180 / Math.PI;

    /// <summary>The angle of a full rotation.</summary>
    private const double FullTurn = 360;

    /// <summary>Identifies additive composition without exposing a noncanonical public field.</summary>
    private static readonly DependencyProperty AdditiveProperty = DependencyProperty.Register(nameof(IsAdditive), typeof(bool), typeof(DoubleAnimationUsingPath), new(false));

    /// <summary>Identifies cumulative composition without exposing a noncanonical public field.</summary>
    private static readonly DependencyProperty CumulativeProperty = DependencyProperty.Register(nameof(IsCumulative), typeof(bool), typeof(DoubleAnimationUsingPath), new(false));

    /// <summary>The endpoint displacement, invalidated when the resource graph changes.</summary>
    private volatile object? _displacement;

    /// <summary>Gets or sets the path sampled by the animation.</summary>
    public PathGeometry? PathGeometry
    {
        get => (PathGeometry?)GetValue(PathGeometryProperty);
        set => SetValue(PathGeometryProperty, value);
    }

    /// <summary>Gets or sets the coordinate or tangent angle supplied by the path.</summary>
    public PathAnimationSource Source
    {
        get => (PathAnimationSource)GetValue(SourceProperty)!;
        set => SetValue(SourceProperty, value);
    }

    /// <summary>Gets or sets whether the path output is added to the underlying origin.</summary>
    public bool IsAdditive { get => (bool)GetValue(AdditiveProperty)!; set => SetValue(AdditiveProperty, value); }

    /// <summary>Gets or sets whether endpoint displacement accumulates across iterations.</summary>
    public bool IsCumulative { get => (bool)GetValue(CumulativeProperty)!; set => SetValue(CumulativeProperty, value); }

    /// <summary>Copies the base path-animation values.</summary>
    /// <returns>The independent mutable animation.</returns>
    public new DoubleAnimationUsingPath Clone() => (DoubleAnimationUsingPath)base.Clone();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DoubleAnimationUsingPath();

    /// <inheritdoc/>
    protected override void OnChanged()
    {
        _displacement = null;
        base.OnChanged();
    }

    /// <inheritdoc/>
    protected override double GetCurrentValueCore(double defaultOriginValue, double defaultDestinationValue, AnimationClock animationClock)
    {
        var path = PathGeometry;
        if (path is null)
        {
            return defaultDestinationValue;
        }

        var value = Sample(path, animationClock.CurrentProgress ?? 0);
        if (IsCumulative && animationClock.CurrentIteration is int iteration && iteration > 1)
        {
            if (_displacement is not double displacement)
            {
                displacement = Sample(path, 1) - Sample(path, 0);
                _displacement = displacement;
            }

            value += displacement * (iteration - 1);
        }

        return IsAdditive ? defaultOriginValue + value : value;
    }

    /// <summary>Expresses a normalized tangent in the closed positive-turn convention.</summary>
    /// <param name="tangent">The unit path tangent.</param>
    /// <returns>The clockwise angle in degrees.</returns>
    private static double Angle(Point tangent)
    {
        var angle = Math.Acos(tangent.X) * DegreesPerRadian;
        return tangent.Y < 0 ? FullTurn - angle : angle;
    }

    /// <summary>Samples one normalized path-length position.</summary>
    /// <param name="path">The source geometry.</param>
    /// <param name="progress">The normalized path-length fraction.</param>
    /// <returns>The requested coordinate or clockwise tangent angle.</returns>
    private double Sample(PathGeometry path, double progress)
    {
        path.GetPointAtFractionLength(progress, out var point, out var tangent);
        return Source switch
        {
            PathAnimationSource.X => point.X,
            PathAnimationSource.Y => point.Y,
            _ => Angle(tangent),
        };
    }
}
