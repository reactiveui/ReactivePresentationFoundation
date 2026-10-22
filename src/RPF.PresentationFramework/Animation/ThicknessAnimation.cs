// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Animates thickness values using explicit or implicit endpoints and optional easing.</summary>
public class ThicknessAnimation : ThicknessAnimationBase
{
    /// <summary>Identifies the optional progress transformation.</summary>
    public static readonly DependencyProperty EasingFunctionProperty = DependencyProperty.Register(nameof(EasingFunction), typeof(IEasingFunction), typeof(ThicknessAnimation), new((object?)null));

    /// <summary>Identifies the optional start value.</summary>
    public static readonly DependencyProperty FromProperty = DependencyProperty.Register(nameof(From), typeof(Thickness?), typeof(ThicknessAnimation), new((object?)null), IsFiniteOptional);

    /// <summary>Identifies the optional destination value.</summary>
    public static readonly DependencyProperty ToProperty = DependencyProperty.Register(nameof(To), typeof(Thickness?), typeof(ThicknessAnimation), new((object?)null), IsFiniteOptional);

    /// <summary>Identifies the optional relative displacement.</summary>
    public static readonly DependencyProperty ByProperty = DependencyProperty.Register(nameof(By), typeof(Thickness?), typeof(ThicknessAnimation), new((object?)null), IsFiniteOptional);

    /// <summary>Identifies whether explicit endpoints are offsets from the implicit origin.</summary>
    private static readonly DependencyProperty IsAdditiveProperty = DependencyProperty.Register(nameof(IsAdditive), typeof(bool), typeof(ThicknessAnimation), new(false));

    /// <summary>Identifies whether each completed iteration adds its displacement.</summary>
    private static readonly DependencyProperty IsCumulativeProperty = DependencyProperty.Register(nameof(IsCumulative), typeof(bool), typeof(ThicknessAnimation), new(false));

    /// <summary>Initializes a new instance of the <see cref="ThicknessAnimation"/> class.</summary>
    public ThicknessAnimation()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ThicknessAnimation"/> class.</summary>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward iteration duration.</param>
    public ThicknessAnimation(Thickness toValue, Duration duration)
    {
        To = toValue;
        Duration = duration;
    }

    /// <summary>Initializes a new instance of the <see cref="ThicknessAnimation"/> class.</summary>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward duration.</param>
    /// <param name="fillBehavior">The end behavior.</param>
    public ThicknessAnimation(Thickness toValue, Duration duration, FillBehavior fillBehavior)
        : this(toValue, duration) => FillBehavior = fillBehavior;

    /// <summary>Initializes a new instance of the <see cref="ThicknessAnimation"/> class.</summary>
    /// <param name="fromValue">The origin.</param>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward duration.</param>
    public ThicknessAnimation(Thickness fromValue, Thickness toValue, Duration duration)
        : this(toValue, duration) => From = fromValue;

    /// <summary>Initializes a new instance of the <see cref="ThicknessAnimation"/> class.</summary>
    /// <param name="fromValue">The origin.</param>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward duration.</param>
    /// <param name="fillBehavior">The end behavior.</param>
    public ThicknessAnimation(Thickness fromValue, Thickness toValue, Duration duration, FillBehavior fillBehavior)
        : this(fromValue, toValue, duration) => FillBehavior = fillBehavior;

    /// <summary>Gets or sets the function that transforms iteration progress.</summary>
    public IEasingFunction? EasingFunction
    {
        get => (IEasingFunction?)GetValue(EasingFunctionProperty);
        set => SetValue(EasingFunctionProperty, value);
    }

    /// <summary>Gets or sets the optional origin.</summary>
    public Thickness? From
    {
        get => (Thickness?)GetValue(FromProperty);
        set => SetValue(FromProperty, value);
    }

    /// <summary>Gets or sets the optional destination.</summary>
    public Thickness? To
    {
        get => (Thickness?)GetValue(ToProperty);
        set => SetValue(ToProperty, value);
    }

    /// <summary>Gets or sets the optional displacement, used when To is absent.</summary>
    public Thickness? By
    {
        get => (Thickness?)GetValue(ByProperty);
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
    public new ThicknessAnimation Clone() => (ThicknessAnimation)base.Clone();

    /// <inheritdoc/>
#nullable disable annotations
    protected override Freezable CreateInstanceCore()
#nullable restore annotations
        => new ThicknessAnimation();

    /// <inheritdoc/>
    protected override Thickness GetCurrentValueCore(Thickness defaultOriginValue, Thickness defaultDestinationValue, AnimationClock animationClock)
    {
        var additive = UsesAdditiveOrigin();
        var origin = From ?? (additive ? default : defaultOriginValue);
        var destination = ResolveDestination(origin, defaultDestinationValue);
        var progress = animationClock.CurrentProgress ?? throw new InvalidOperationException("The clock has no active progress.");
        progress = EaseProgress(progress);
        ValidateImplicitValues(defaultOriginValue, defaultDestinationValue, additive);
        var accumulated = default(Thickness);
        if (IsCumulative && animationClock.CurrentIteration is int iteration && iteration > 1)
        {
            accumulated = Scale(Subtract(destination, origin), iteration - 1);
        }

        var value = Add(accumulated, Interpolate(origin, destination, progress));
        return Add(additive ? defaultOriginValue : default, value);
    }

    /// <summary>Accepts only absent or valid animation endpoint values.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the endpoint is valid.</returns>
    private static bool IsFiniteOptional(object? value) => value is null || (value is Thickness thickness && IsFinite(thickness));

    /// <summary>Preserves WPF's acceptance of any finite side.</summary>
    /// <param name="value">The thickness value.</param>
    /// <returns>Whether at least one side is finite.</returns>
    private static bool IsFinite(Thickness value) => double.IsFinite(value.Left) || double.IsFinite(value.Top) ||
        double.IsFinite(value.Right) || double.IsFinite(value.Bottom);

    /// <summary>Adds thickness value components.</summary>
    /// <param name="left">The first thickness.</param>
    /// <param name="right">The second thickness.</param>
    /// <returns>The component sum.</returns>
    private static Thickness Add(Thickness left, Thickness right) => new(left.Left + right.Left, left.Top + right.Top, left.Right + right.Right, left.Bottom + right.Bottom);

    /// <summary>Subtracts all four side components.</summary>
    /// <param name="left">The first thickness.</param>
    /// <param name="right">The second thickness.</param>
    /// <returns>The component difference.</returns>
    private static Thickness Subtract(Thickness left, Thickness right) => new(left.Left - right.Left, left.Top - right.Top, left.Right - right.Right, left.Bottom - right.Bottom);

    /// <summary>Scales thickness value components.</summary>
    /// <param name="value">The thickness.</param>
    /// <param name="factor">The multiplier.</param>
    /// <returns>The scaled thickness.</returns>
    private static Thickness Scale(Thickness value, double factor) => new(value.Left * factor, value.Top * factor, value.Right * factor, value.Bottom * factor);

    /// <summary>Interpolates thickness value components.</summary>
    /// <param name="from">The origin.</param>
    /// <param name="to">The destination.</param>
    /// <param name="progress">The interpolation progress.</param>
    /// <returns>The interpolated thickness.</returns>
    private static Thickness Interpolate(Thickness from, Thickness to, double progress) => new(
        from.Left + ((to.Left - from.Left) * progress),
        from.Top + ((to.Top - from.Top) * progress),
        from.Right + ((to.Right - from.Right) * progress),
        from.Bottom + ((to.Bottom - from.Bottom) * progress));

    /// <summary>Transforms progress without changing endpoint or iteration accumulation.</summary>
    /// <param name="progress">The clock progress.</param>
    /// <returns>The eased progress.</returns>
    private double EaseProgress(double progress) => EasingFunction?.Ease(progress) ?? progress;

    /// <summary>Resolves the explicit endpoint or relative displacement.</summary>
    /// <param name="origin">The resolved start value.</param>
    /// <param name="defaultDestinationValue">The implicit destination.</param>
    /// <returns>The resolved endpoint.</returns>
    private Thickness ResolveDestination(Thickness origin, Thickness defaultDestinationValue)
    {
        if (To is { } destination)
        {
            return destination;
        }

        return By is { } delta ? Add(origin, delta) : defaultDestinationValue;
    }

    /// <summary>Validates only consumed underlying endpoints.</summary>
    /// <param name="origin">The implicit origin.</param>
    /// <param name="destination">The implicit destination.</param>
    /// <param name="additive">Whether the origin supplies the foundation.</param>
    private void ValidateImplicitValues(Thickness origin, Thickness destination, bool additive)
    {
        if ((additive || From is null) && !IsFinite(origin))
        {
            throw new InvalidOperationException("The animation requires a valid default origin.");
        }

        if (To is not null || By is not null || IsFinite(destination))
        {
            return;
        }

        throw new InvalidOperationException("The animation requires a valid default destination.");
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
