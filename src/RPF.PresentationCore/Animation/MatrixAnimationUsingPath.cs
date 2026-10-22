// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Animates a matrix along the length of a geometric path.</summary>
public class MatrixAnimationUsingPath : MatrixAnimationBase
{
    /// <summary>Identifies rotation with the path tangent.</summary>
    public static readonly DependencyProperty DoesRotateWithTangentProperty = DependencyProperty.Register(nameof(DoesRotateWithTangent), typeof(bool), typeof(MatrixAnimationUsingPath), new(false));

    /// <summary>Identifies cumulative tangent rotation.</summary>
    public static readonly DependencyProperty IsAngleCumulativeProperty = DependencyProperty.Register(nameof(IsAngleCumulative), typeof(bool), typeof(MatrixAnimationUsingPath), new(false));

    /// <summary>Identifies cumulative endpoint displacement.</summary>
    public static readonly DependencyProperty IsOffsetCumulativeProperty = DependencyProperty.Register(nameof(IsOffsetCumulative), typeof(bool), typeof(MatrixAnimationUsingPath), new(false));

    /// <summary>Identifies the path geometry.</summary>
    public static readonly DependencyProperty PathGeometryProperty = DependencyProperty.Register(nameof(PathGeometry), typeof(PathGeometry), typeof(MatrixAnimationUsingPath), new((object?)null));

    /// <summary>Converts radians to degrees.</summary>
    private const double DegreesPerRadian = 180 / Math.PI;

    /// <summary>The angle of a full rotation.</summary>
    private const double FullTurn = 360;

    /// <summary>Identifies additive composition without a noncanonical public identifier.</summary>
    private static readonly DependencyProperty AdditiveProperty = DependencyProperty.Register(nameof(IsAdditive), typeof(bool), typeof(MatrixAnimationUsingPath), new(false));

    /// <summary>The cached endpoint displacement and angle, invalidated by resource graph changes.</summary>
    private volatile EndpointDisplacement? _displacement;

    /// <summary>Gets or sets whether the matrix rotates with the path tangent.</summary>
    public bool DoesRotateWithTangent { get => (bool)GetValue(DoesRotateWithTangentProperty)!; set => SetValue(DoesRotateWithTangentProperty, value); }

    /// <summary>Gets or sets whether the generated matrix precedes the underlying origin.</summary>
    public bool IsAdditive { get => (bool)GetValue(AdditiveProperty)!; set => SetValue(AdditiveProperty, value); }

    /// <summary>Gets or sets whether endpoint tangent angle differences accumulate over repeats.</summary>
    public bool IsAngleCumulative { get => (bool)GetValue(IsAngleCumulativeProperty)!; set => SetValue(IsAngleCumulativeProperty, value); }

    /// <summary>Gets or sets whether endpoint displacement accumulates over repeats.</summary>
    public bool IsOffsetCumulative { get => (bool)GetValue(IsOffsetCumulativeProperty)!; set => SetValue(IsOffsetCumulativeProperty, value); }

    /// <summary>Gets or sets the path sampled by the animation.</summary>
    public PathGeometry? PathGeometry { get => (PathGeometry?)GetValue(PathGeometryProperty); set => SetValue(PathGeometryProperty, value); }

    /// <summary>Copies the base path-animation values.</summary>
    /// <returns>The independent mutable animation.</returns>
    public new MatrixAnimationUsingPath Clone() => (MatrixAnimationUsingPath)base.Clone();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new MatrixAnimationUsingPath();

    /// <inheritdoc/>
    protected override void OnChanged()
    {
        _displacement = null;
        base.OnChanged();
    }

    /// <inheritdoc/>
    protected override Matrix GetCurrentValueCore(Matrix defaultOriginValue, Matrix defaultDestinationValue, AnimationClock animationClock)
    {
        var path = PathGeometry;
        if (path is null)
        {
            return defaultDestinationValue;
        }

        path.GetPointAtFractionLength(animationClock.CurrentProgress ?? 0, out var point, out var tangent);
        var angle = DoesRotateWithTangent ? Angle(tangent) : 0;
        (point, angle) = ApplyRepetition(path, point, angle, animationClock.CurrentIteration ?? 1);
        Matrix value = new();
        value.Rotate(angle);
        value.Translate(point.X, point.Y);
        return IsAdditive ? Matrix.Multiply(value, defaultOriginValue) : value;
    }

    /// <summary>Converts a unit tangent to clockwise degrees in the closed positive-turn convention.</summary>
    /// <param name="tangent">The unit tangent.</param>
    /// <returns>The clockwise tangent angle.</returns>
    private static double Angle(Point tangent)
    {
        var angle = Math.Acos(tangent.X) * DegreesPerRadian;
        return tangent.Y < 0 ? FullTurn - angle : angle;
    }

    /// <summary>Applies endpoint displacement for completed iterations.</summary>
    /// <param name="path">The sampled path.</param>
    /// <param name="point">The current path point.</param>
    /// <param name="angle">The current tangent angle.</param>
    /// <param name="iteration">The current iteration.</param>
    /// <returns>The accumulated point and angle.</returns>
    private (Point Point, double Angle) ApplyRepetition(PathGeometry path, Point point, double angle, int iteration)
    {
        if (iteration > 1 && (IsOffsetCumulative || (DoesRotateWithTangent && IsAngleCumulative)))
        {
            if (_displacement is not { } displacement)
            {
                path.GetPointAtFractionLength(0, out var startPoint, out var startTangent);
                path.GetPointAtFractionLength(1, out var endPoint, out var endTangent);
                displacement = new(endPoint - startPoint, Angle(endTangent) - Angle(startTangent));
                _displacement = displacement;
            }

            var repeats = iteration - 1;
            if (IsOffsetCumulative)
            {
                point += displacement.Offset * repeats;
            }

            if (DoesRotateWithTangent && IsAngleCumulative)
            {
                angle += displacement.Angle * repeats;
            }
        }

        return (point, angle);
    }

    /// <summary>Retains immutable cumulative path measurements.</summary>
    /// <param name="Offset">The endpoint displacement.</param>
    /// <param name="Angle">The endpoint tangent angle difference.</param>
    private sealed record EndpointDisplacement(Vector Offset, double Angle);
}
