// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace System.Windows.Media.Animation;

/// <summary>Animates quaternions using explicit or implicit endpoints and optional easing.</summary>
public class QuaternionAnimation : QuaternionAnimationBase
{
    /// <summary>Identifies the optional progress transformation.</summary>
    public static readonly DependencyProperty EasingFunctionProperty = DependencyProperty.Register(nameof(EasingFunction), typeof(IEasingFunction), typeof(QuaternionAnimation), new((object?)null));

    /// <summary>Identifies the optional start value.</summary>
    public static readonly DependencyProperty FromProperty = DependencyProperty.Register(nameof(From), typeof(Quaternion?), typeof(QuaternionAnimation), new((object?)null), IsFiniteOptional);

    /// <summary>Identifies the optional destination value.</summary>
    public static readonly DependencyProperty ToProperty = DependencyProperty.Register(nameof(To), typeof(Quaternion?), typeof(QuaternionAnimation), new((object?)null), IsFiniteOptional);

    /// <summary>Identifies the optional relative displacement.</summary>
    public static readonly DependencyProperty ByProperty = DependencyProperty.Register(nameof(By), typeof(Quaternion?), typeof(QuaternionAnimation), new((object?)null), IsFiniteOptional);

    /// <summary>Identifies shortest arc interpolation.</summary>
    public static readonly DependencyProperty UseShortestPathProperty = DependencyProperty.Register(nameof(UseShortestPath), typeof(bool), typeof(QuaternionAnimation), new(true));

    /// <summary>Identifies whether explicit endpoints are offsets from the implicit origin.</summary>
    private static readonly DependencyProperty IsAdditiveProperty = DependencyProperty.Register(nameof(IsAdditive), typeof(bool), typeof(QuaternionAnimation), new(false));

    /// <summary>Identifies whether each completed iteration adds its displacement.</summary>
    private static readonly DependencyProperty IsCumulativeProperty = DependencyProperty.Register(nameof(IsCumulative), typeof(bool), typeof(QuaternionAnimation), new(false));

    /// <summary>Initializes a new instance of the <see cref="QuaternionAnimation"/> class.</summary>
    public QuaternionAnimation()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="QuaternionAnimation"/> class.</summary>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward iteration duration.</param>
    public QuaternionAnimation(Quaternion toValue, Duration duration)
    {
        To = toValue;
        Duration = duration;
    }

    /// <summary>Initializes a new instance of the <see cref="QuaternionAnimation"/> class.</summary>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward duration.</param>
    /// <param name="fillBehavior">The end behavior.</param>
    public QuaternionAnimation(Quaternion toValue, Duration duration, FillBehavior fillBehavior)
        : this(toValue, duration) => FillBehavior = fillBehavior;

    /// <summary>Initializes a new instance of the <see cref="QuaternionAnimation"/> class.</summary>
    /// <param name="fromValue">The origin.</param>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward duration.</param>
    public QuaternionAnimation(Quaternion fromValue, Quaternion toValue, Duration duration)
        : this(toValue, duration) => From = fromValue;

    /// <summary>Initializes a new instance of the <see cref="QuaternionAnimation"/> class.</summary>
    /// <param name="fromValue">The origin.</param>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward duration.</param>
    /// <param name="fillBehavior">The end behavior.</param>
    public QuaternionAnimation(Quaternion fromValue, Quaternion toValue, Duration duration, FillBehavior fillBehavior)
        : this(fromValue, toValue, duration) => FillBehavior = fillBehavior;

    /// <summary>Gets or sets shortest arc interpolation.</summary>
    public bool UseShortestPath
    {
        get => (bool)GetValue(UseShortestPathProperty)!;
        set => SetValue(UseShortestPathProperty, value);
    }

    /// <summary>Gets or sets the function that transforms iteration progress.</summary>
    public IEasingFunction? EasingFunction
    {
        get => (IEasingFunction?)GetValue(EasingFunctionProperty);
        set => SetValue(EasingFunctionProperty, value);
    }

    /// <summary>Gets or sets the optional origin.</summary>
    public Quaternion? From
    {
        get => (Quaternion?)GetValue(FromProperty);
        set => SetValue(FromProperty, value);
    }

    /// <summary>Gets or sets the optional destination.</summary>
    public Quaternion? To
    {
        get => (Quaternion?)GetValue(ToProperty);
        set => SetValue(ToProperty, value);
    }

    /// <summary>Gets or sets the optional displacement, used when To is absent.</summary>
    public Quaternion? By
    {
        get => (Quaternion?)GetValue(ByProperty);
        set => SetValue(ByProperty, value);
    }

    /// <summary>Gets or sets whether explicit values add to the implicit origin.</summary>
    public bool IsAdditive
    {
        get => (bool)GetValue(IsAdditiveProperty)!;
        set => SetValue(IsAdditiveProperty, value);
    }

    /// <summary>Gets or sets accumulation across iterations.</summary>
    public bool IsCumulative
    {
        get => (bool)GetValue(IsCumulativeProperty)!;
        set => SetValue(IsCumulativeProperty, value);
    }

    /// <summary>Copies base parameters without clocks.</summary>
    /// <returns>The mutable animation.</returns>
    public new QuaternionAnimation Clone() => (QuaternionAnimation)base.Clone();

    /// <inheritdoc/>
#nullable disable annotations
    protected override Freezable CreateInstanceCore()
#nullable restore annotations
        => new QuaternionAnimation();

    /// <inheritdoc/>
    protected override Quaternion GetCurrentValueCore(Quaternion defaultOriginValue, Quaternion defaultDestinationValue, AnimationClock animationClock)
    {
        var additive = UsesAdditiveOrigin();
        var origin = From ?? (additive ? default : defaultOriginValue);
        var destination = ResolveDestination(origin, defaultDestinationValue);
        var progress = animationClock.CurrentProgress ?? throw new InvalidOperationException("The clock has no active progress.");
        progress = EaseProgress(progress);
        ValidateImplicitValues(defaultOriginValue, defaultDestinationValue, additive);
        var value = Quaternion.Slerp(origin, destination, progress, UseShortestPath);
        Quaternion accumulated = default;
        if (IsCumulative && animationClock.CurrentIteration is int iteration && iteration > 1)
        {
            var inverse = origin;
            inverse.Invert();
            var displacement = destination * inverse;
            accumulated = new(displacement.Axis, displacement.Angle * (iteration - 1));
        }

        Quaternion foundation = additive ? defaultOriginValue : default;
        return foundation * (accumulated * value);
    }

    /// <summary>Accepts only absent or finite animation endpoint values.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the endpoint is valid.</returns>
    private static bool IsFiniteOptional(object? value) => value is null || (value is Quaternion item && IsFinite(item));

    /// <summary>Validates the typed coordinate components.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Whether every component is finite.</returns>
    private static bool IsFinite(Quaternion value) =>
        double.IsFinite(value.X) && double.IsFinite(value.Y) && double.IsFinite(value.Z) && double.IsFinite(value.W);

    /// <summary>Validates only implicit values used by the selected endpoint mode.</summary>
    /// <param name="origin">The underlying origin.</param>
    /// <param name="destination">The underlying destination.</param>
    /// <param name="additive">Whether the origin supplies a foundation.</param>
    private void ValidateImplicitValues(Quaternion origin, Quaternion destination, bool additive)
    {
        if ((!From.HasValue || additive) && !IsFinite(origin))
        {
            throw new InvalidOperationException("The implicit animation origin is nonfinite.");
        }

        if (To is not null || By is not null || IsFinite(destination))
        {
            return;
        }

        throw new InvalidOperationException("The implicit animation destination is nonfinite.");
    }

    /// <summary>Transforms progress without changing endpoint or iteration accumulation.</summary>
    /// <param name="progress">The clock progress.</param>
    /// <returns>The eased progress.</returns>
    private double EaseProgress(double progress) => EasingFunction?.Ease(progress) ?? progress;

    /// <summary>Resolves the explicit endpoint or relative displacement.</summary>
    /// <param name="origin">The resolved start value.</param>
    /// <param name="defaultDestinationValue">The implicit destination.</param>
    /// <returns>The resolved endpoint.</returns>
    private Quaternion ResolveDestination(Quaternion origin, Quaternion defaultDestinationValue)
    {
        if (To is { } destination)
        {
            return destination;
        }

        return By is { } delta ? origin * delta : defaultDestinationValue;
    }

    /// <summary>Determines whether explicit endpoints offset the implicit origin.</summary>
    /// <returns>Whether the origin supplies an additive base.</returns>
    private bool UsesAdditiveOrigin()
    {
        if (From is null && To is null && By.HasValue)
        {
            return true;
        }

        return IsAdditive && From.HasValue && (To.HasValue || By.HasValue);
    }
}
