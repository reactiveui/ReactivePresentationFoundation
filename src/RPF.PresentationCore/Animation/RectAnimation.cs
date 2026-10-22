// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Animates rectangles using explicit or implicit endpoints and optional easing.</summary>
public class RectAnimation : RectAnimationBase
{
    /// <summary>Identifies the optional progress transformation.</summary>
    public static readonly DependencyProperty EasingFunctionProperty = DependencyProperty.Register(nameof(EasingFunction), typeof(IEasingFunction), typeof(RectAnimation), new((object?)null));

    /// <summary>Identifies the optional start value.</summary>
    public static readonly DependencyProperty FromProperty = DependencyProperty.Register(nameof(From), typeof(Rect?), typeof(RectAnimation), new((object?)null), IsFiniteOptional);

    /// <summary>Identifies the optional destination value.</summary>
    public static readonly DependencyProperty ToProperty = DependencyProperty.Register(nameof(To), typeof(Rect?), typeof(RectAnimation), new((object?)null), IsFiniteOptional);

    /// <summary>Identifies the optional relative displacement.</summary>
    public static readonly DependencyProperty ByProperty = DependencyProperty.Register(nameof(By), typeof(Rect?), typeof(RectAnimation), new((object?)null), IsFiniteOptional);

    /// <summary>Identifies whether explicit endpoints are offsets from the implicit origin.</summary>
    private static readonly DependencyProperty IsAdditiveProperty = DependencyProperty.Register(nameof(IsAdditive), typeof(bool), typeof(RectAnimation), new(false));

    /// <summary>Identifies whether each completed iteration adds its displacement.</summary>
    private static readonly DependencyProperty IsCumulativeProperty = DependencyProperty.Register(nameof(IsCumulative), typeof(bool), typeof(RectAnimation), new(false));

    /// <summary>Initializes a new instance of the <see cref="RectAnimation"/> class.</summary>
    public RectAnimation()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RectAnimation"/> class.</summary>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward iteration duration.</param>
    public RectAnimation(Rect toValue, Duration duration)
    {
        To = toValue;
        Duration = duration;
    }

    /// <summary>Initializes a new instance of the <see cref="RectAnimation"/> class.</summary>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward duration.</param>
    /// <param name="fillBehavior">The end behavior.</param>
    public RectAnimation(Rect toValue, Duration duration, FillBehavior fillBehavior)
        : this(toValue, duration) => FillBehavior = fillBehavior;

    /// <summary>Initializes a new instance of the <see cref="RectAnimation"/> class.</summary>
    /// <param name="fromValue">The origin.</param>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward duration.</param>
    public RectAnimation(Rect fromValue, Rect toValue, Duration duration)
        : this(toValue, duration) => From = fromValue;

    /// <summary>Initializes a new instance of the <see cref="RectAnimation"/> class.</summary>
    /// <param name="fromValue">The origin.</param>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward duration.</param>
    /// <param name="fillBehavior">The end behavior.</param>
    public RectAnimation(Rect fromValue, Rect toValue, Duration duration, FillBehavior fillBehavior)
        : this(fromValue, toValue, duration) => FillBehavior = fillBehavior;

    /// <summary>Gets or sets the function that transforms iteration progress.</summary>
    public IEasingFunction? EasingFunction
    {
        get => (IEasingFunction?)GetValue(EasingFunctionProperty);
        set => SetValue(EasingFunctionProperty, value);
    }

    /// <summary>Gets or sets the optional origin.</summary>
    public Rect? From
    {
        get => (Rect?)GetValue(FromProperty);
        set => SetValue(FromProperty, value);
    }

    /// <summary>Gets or sets the optional destination.</summary>
    public Rect? To
    {
        get => (Rect?)GetValue(ToProperty);
        set => SetValue(ToProperty, value);
    }

    /// <summary>Gets or sets the optional displacement, used when To is absent.</summary>
    public Rect? By
    {
        get => (Rect?)GetValue(ByProperty);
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
    public new RectAnimation Clone() => (RectAnimation)base.Clone();

    /// <inheritdoc/>
#nullable disable annotations
    protected override Freezable CreateInstanceCore()
#nullable restore annotations
        => new RectAnimation();

    /// <inheritdoc/>
    protected override Rect GetCurrentValueCore(Rect defaultOriginValue, Rect defaultDestinationValue, AnimationClock animationClock)
    {
        var additive = UsesAdditiveOrigin();
        var origin = From ?? (additive ? default : defaultOriginValue);
        var destination = ResolveDestination(origin, defaultDestinationValue);
        var progress = animationClock.CurrentProgress ?? throw new InvalidOperationException("The clock has no active progress.");
        progress = EaseProgress(progress);
        ValidateImplicitValues(defaultOriginValue, defaultDestinationValue, additive);
        var accumulated = default(Rect);
        if (IsCumulative && animationClock.CurrentIteration is int iteration && iteration > 1)
        {
            // WPF constructs the size difference before scaling; shrinking repeats can throw.
            accumulated = Scale(Subtract(destination, origin), iteration - 1);
        }

        var value = Add(accumulated, Interpolate(origin, destination, progress));
        return Add(additive ? defaultOriginValue : default, value);
    }

    /// <summary>Accepts only absent or finite animation endpoint values.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the endpoint is valid.</returns>
    private static bool IsFiniteOptional(object? value) => value is null ||
        (value is Rect rectangle && !rectangle.IsEmpty && double.IsFinite(rectangle.X) && double.IsFinite(rectangle.Y) &&
        double.IsFinite(rectangle.Width) && double.IsFinite(rectangle.Height));

    /// <summary>Adds rectangle components.</summary>
    /// <param name="left">The first rectangle.</param>
    /// <param name="right">The second rectangle.</param>
    /// <returns>The component sum.</returns>
    private static Rect Add(Rect left, Rect right) => new(left.X + right.X, left.Y + right.Y, left.Width + right.Width, left.Height + right.Height);

    /// <summary>Subtracts rectangle components using size constraints.</summary>
    /// <param name="left">The first rectangle.</param>
    /// <param name="right">The second rectangle.</param>
    /// <returns>The component difference.</returns>
    private static Rect Subtract(Rect left, Rect right) => new(left.X - right.X, left.Y - right.Y, left.Width - right.Width, left.Height - right.Height);

    /// <summary>Scales rectangle components.</summary>
    /// <param name="value">The rectangle.</param>
    /// <param name="factor">The multiplier.</param>
    /// <returns>The scaled rectangle.</returns>
    private static Rect Scale(Rect value, double factor) => new(value.X * factor, value.Y * factor, value.Width * factor, value.Height * factor);

    /// <summary>Interpolates rectangle components.</summary>
    /// <param name="from">The origin.</param>
    /// <param name="to">The destination.</param>
    /// <param name="progress">The interpolation progress.</param>
    /// <returns>The interpolated rectangle.</returns>
    private static Rect Interpolate(Rect from, Rect to, double progress) => new(
        from.X + ((to.X - from.X) * progress),
        from.Y + ((to.Y - from.Y) * progress),
        from.Width + ((to.Width - from.Width) * progress),
        from.Height + ((to.Height - from.Height) * progress));

    /// <summary>Transforms progress without changing endpoint or iteration accumulation.</summary>
    /// <param name="progress">The clock progress.</param>
    /// <returns>The eased progress.</returns>
    private double EaseProgress(double progress) => EasingFunction?.Ease(progress) ?? progress;

    /// <summary>Resolves the explicit endpoint or relative displacement.</summary>
    /// <param name="origin">The resolved start value.</param>
    /// <param name="defaultDestinationValue">The implicit destination.</param>
    /// <returns>The resolved endpoint.</returns>
    private Rect ResolveDestination(Rect origin, Rect defaultDestinationValue)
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
    private void ValidateImplicitValues(Rect origin, Rect destination, bool additive)
    {
        if ((additive || From is null) && !IsFiniteOptional(origin))
        {
            throw new InvalidOperationException("The animation requires a finite nonempty default origin.");
        }

        if (To is not null || By is not null || IsFiniteOptional(destination))
        {
            return;
        }

        throw new InvalidOperationException("The animation requires a finite nonempty default destination.");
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
