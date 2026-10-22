// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Animates vectors using explicit or implicit endvectors and optional easing.</summary>
public class VectorAnimation : VectorAnimationBase
{
    /// <summary>Identifies the optional progress transformation.</summary>
    public static readonly DependencyProperty EasingFunctionProperty = DependencyProperty.Register(nameof(EasingFunction), typeof(IEasingFunction), typeof(VectorAnimation), new((object?)null));

    /// <summary>Identifies the optional start value.</summary>
    public static readonly DependencyProperty FromProperty = DependencyProperty.Register(nameof(From), typeof(Vector?), typeof(VectorAnimation), new((object?)null), IsFiniteOptional);

    /// <summary>Identifies the optional destination value.</summary>
    public static readonly DependencyProperty ToProperty = DependencyProperty.Register(nameof(To), typeof(Vector?), typeof(VectorAnimation), new((object?)null), IsFiniteOptional);

    /// <summary>Identifies the optional relative displacement.</summary>
    public static readonly DependencyProperty ByProperty = DependencyProperty.Register(nameof(By), typeof(Vector?), typeof(VectorAnimation), new((object?)null), IsFiniteOptional);

    /// <summary>Identifies whether explicit endvectors are offsets from the implicit origin.</summary>
    private static readonly DependencyProperty IsAdditiveProperty = DependencyProperty.Register(nameof(IsAdditive), typeof(bool), typeof(VectorAnimation), new(false));

    /// <summary>Identifies whether each completed iteration adds its displacement.</summary>
    private static readonly DependencyProperty IsCumulativeProperty = DependencyProperty.Register(nameof(IsCumulative), typeof(bool), typeof(VectorAnimation), new(false));

    /// <summary>Initializes a new instance of the <see cref="VectorAnimation"/> class.</summary>
    public VectorAnimation()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="VectorAnimation"/> class.</summary>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward iteration duration.</param>
    public VectorAnimation(Vector toValue, Duration duration)
    {
        To = toValue;
        Duration = duration;
    }

    /// <summary>Initializes a new instance of the <see cref="VectorAnimation"/> class.</summary>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward duration.</param>
    /// <param name="fillBehavior">The end behavior.</param>
    public VectorAnimation(Vector toValue, Duration duration, FillBehavior fillBehavior)
        : this(toValue, duration) => FillBehavior = fillBehavior;

    /// <summary>Initializes a new instance of the <see cref="VectorAnimation"/> class.</summary>
    /// <param name="fromValue">The origin.</param>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward duration.</param>
    public VectorAnimation(Vector fromValue, Vector toValue, Duration duration)
        : this(toValue, duration) => From = fromValue;

    /// <summary>Initializes a new instance of the <see cref="VectorAnimation"/> class.</summary>
    /// <param name="fromValue">The origin.</param>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward duration.</param>
    /// <param name="fillBehavior">The end behavior.</param>
    public VectorAnimation(Vector fromValue, Vector toValue, Duration duration, FillBehavior fillBehavior)
        : this(fromValue, toValue, duration) => FillBehavior = fillBehavior;

    /// <summary>Gets or sets the function that transforms iteration progress.</summary>
    public IEasingFunction? EasingFunction
    {
        get => (IEasingFunction?)GetValue(EasingFunctionProperty);
        set => SetValue(EasingFunctionProperty, value);
    }

    /// <summary>Gets or sets the optional origin.</summary>
    public Vector? From
    {
        get => (Vector?)GetValue(FromProperty);
        set => SetValue(FromProperty, value);
    }

    /// <summary>Gets or sets the optional destination.</summary>
    public Vector? To
    {
        get => (Vector?)GetValue(ToProperty);
        set => SetValue(ToProperty, value);
    }

    /// <summary>Gets or sets the optional displacement, used when To is absent.</summary>
    public Vector? By
    {
        get => (Vector?)GetValue(ByProperty);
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
    public new VectorAnimation Clone() => (VectorAnimation)base.Clone();

    /// <inheritdoc/>
#nullable disable annotations
    protected override Freezable CreateInstanceCore()
#nullable restore annotations
        => new VectorAnimation();

    /// <inheritdoc/>
    protected override Vector GetCurrentValueCore(Vector defaultOriginValue, Vector defaultDestinationValue, AnimationClock animationClock)
    {
        var additive = UsesAdditiveOrigin();
        var origin = From ?? (additive ? default : defaultOriginValue);
        var destination = ResolveDestination(origin, defaultDestinationValue);
        var progress = animationClock.CurrentProgress ?? throw new InvalidOperationException("The clock has no active progress.");
        progress = EaseProgress(progress);
        ValidateImplicitValues(defaultOriginValue, defaultDestinationValue, additive);
        var value = origin + ((destination - origin) * progress);
        Vector accumulated = default;
        if (IsCumulative && animationClock.CurrentIteration is int iteration && iteration > 1)
        {
            accumulated = (destination - origin) * (iteration - 1);
        }

        Vector foundation = additive ? defaultOriginValue : default;
        return new(foundation.X + (accumulated.X + value.X), foundation.Y + (accumulated.Y + value.Y));
    }

    /// <summary>Accepts only absent or finite animation endvector values.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the endvector is valid.</returns>
    private static bool IsFiniteOptional(object? value) => value is null || (value is Vector vector && double.IsFinite(vector.X) && double.IsFinite(vector.Y));

    /// <summary>Validates only implicit values used by the selected endvector mode.</summary>
    /// <param name="origin">The underlying origin.</param>
    /// <param name="destination">The underlying destination.</param>
    /// <param name="additive">Whether the origin supplies a foundation.</param>
    private void ValidateImplicitValues(Vector origin, Vector destination, bool additive)
    {
        if ((!From.HasValue || additive) && (!double.IsFinite(origin.X) || !double.IsFinite(origin.Y)))
        {
            throw new InvalidOperationException("The implicit animation origin is nonfinite.");
        }

        if (To is not null || By is not null || (double.IsFinite(destination.X) && double.IsFinite(destination.Y)))
        {
            return;
        }

        throw new InvalidOperationException("The implicit animation destination is nonfinite.");
    }

    /// <summary>Transforms progress without changing endvector or iteration accumulation.</summary>
    /// <param name="progress">The clock progress.</param>
    /// <returns>The eased progress.</returns>
    private double EaseProgress(double progress) => EasingFunction?.Ease(progress) ?? progress;

    /// <summary>Resolves the explicit endvector or relative displacement.</summary>
    /// <param name="origin">The resolved start value.</param>
    /// <param name="defaultDestinationValue">The implicit destination.</param>
    /// <returns>The resolved endvector.</returns>
    private Vector ResolveDestination(Vector origin, Vector defaultDestinationValue)
    {
        if (To is { } destination)
        {
            return destination;
        }

        return By is { } delta ? new Vector(origin.X + delta.X, origin.Y + delta.Y) : defaultDestinationValue;
    }

    /// <summary>Determines whether explicit endvectors offset the implicit origin.</summary>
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
