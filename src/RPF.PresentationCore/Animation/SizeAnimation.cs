// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Animates sizes using explicit or implicit endpoints and optional easing.</summary>
public class SizeAnimation : SizeAnimationBase
{
    /// <summary>Identifies the optional progress transformation.</summary>
    public static readonly DependencyProperty EasingFunctionProperty = DependencyProperty.Register(nameof(EasingFunction), typeof(IEasingFunction), typeof(SizeAnimation), new((object?)null));

    /// <summary>Identifies the optional start value.</summary>
    public static readonly DependencyProperty FromProperty = DependencyProperty.Register(nameof(From), typeof(Size?), typeof(SizeAnimation), new((object?)null), IsFiniteOptional);

    /// <summary>Identifies the optional destination value.</summary>
    public static readonly DependencyProperty ToProperty = DependencyProperty.Register(nameof(To), typeof(Size?), typeof(SizeAnimation), new((object?)null), IsFiniteOptional);

    /// <summary>Identifies the optional relative displacement.</summary>
    public static readonly DependencyProperty ByProperty = DependencyProperty.Register(nameof(By), typeof(Size?), typeof(SizeAnimation), new((object?)null), IsFiniteOptional);

    /// <summary>Identifies whether explicit endpoints are offsets from the implicit origin.</summary>
    private static readonly DependencyProperty IsAdditiveProperty = DependencyProperty.Register(nameof(IsAdditive), typeof(bool), typeof(SizeAnimation), new(false));

    /// <summary>Identifies whether each completed iteration adds its displacement.</summary>
    private static readonly DependencyProperty IsCumulativeProperty = DependencyProperty.Register(nameof(IsCumulative), typeof(bool), typeof(SizeAnimation), new(false));

    /// <summary>Initializes a new instance of the <see cref="SizeAnimation"/> class.</summary>
    public SizeAnimation()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SizeAnimation"/> class.</summary>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward iteration duration.</param>
    public SizeAnimation(Size toValue, Duration duration)
    {
        To = toValue;
        Duration = duration;
    }

    /// <summary>Initializes a new instance of the <see cref="SizeAnimation"/> class.</summary>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward duration.</param>
    /// <param name="fillBehavior">The end behavior.</param>
    public SizeAnimation(Size toValue, Duration duration, FillBehavior fillBehavior)
        : this(toValue, duration) => FillBehavior = fillBehavior;

    /// <summary>Initializes a new instance of the <see cref="SizeAnimation"/> class.</summary>
    /// <param name="fromValue">The origin.</param>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward duration.</param>
    public SizeAnimation(Size fromValue, Size toValue, Duration duration)
        : this(toValue, duration) => From = fromValue;

    /// <summary>Initializes a new instance of the <see cref="SizeAnimation"/> class.</summary>
    /// <param name="fromValue">The origin.</param>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward duration.</param>
    /// <param name="fillBehavior">The end behavior.</param>
    public SizeAnimation(Size fromValue, Size toValue, Duration duration, FillBehavior fillBehavior)
        : this(fromValue, toValue, duration) => FillBehavior = fillBehavior;

    /// <summary>Gets or sets the function that transforms iteration progress.</summary>
    public IEasingFunction? EasingFunction
    {
        get => (IEasingFunction?)GetValue(EasingFunctionProperty);
        set => SetValue(EasingFunctionProperty, value);
    }

    /// <summary>Gets or sets the optional origin.</summary>
    public Size? From
    {
        get => (Size?)GetValue(FromProperty);
        set => SetValue(FromProperty, value);
    }

    /// <summary>Gets or sets the optional destination.</summary>
    public Size? To
    {
        get => (Size?)GetValue(ToProperty);
        set => SetValue(ToProperty, value);
    }

    /// <summary>Gets or sets the optional displacement, used when To is absent.</summary>
    public Size? By
    {
        get => (Size?)GetValue(ByProperty);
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
    public new SizeAnimation Clone() => (SizeAnimation)base.Clone();

    /// <inheritdoc/>
#nullable disable annotations
    protected override Freezable CreateInstanceCore()
#nullable restore annotations
        => new SizeAnimation();

    /// <inheritdoc/>
    protected override Size GetCurrentValueCore(Size defaultOriginValue, Size defaultDestinationValue, AnimationClock animationClock)
    {
        var additive = UsesAdditiveOrigin();
        var origin = From ?? (additive ? default : defaultOriginValue);
        var destination = ResolveDestination(origin, defaultDestinationValue);
        var progress = animationClock.CurrentProgress ?? throw new InvalidOperationException("The clock has no active progress.");
        progress = EaseProgress(progress);
        ValidateImplicitValues(defaultOriginValue, defaultDestinationValue, additive);
        var value = (Size)((Vector)origin + (((Vector)destination - (Vector)origin) * progress));
        Size accumulated = default;
        if (IsCumulative && animationClock.CurrentIteration is int iteration && iteration > 1)
        {
            var displacement = new Size(destination.Width - origin.Width, destination.Height - origin.Height);
            accumulated = (Size)((Vector)displacement * (iteration - 1));
        }

        Size foundation = additive ? defaultOriginValue : default;
        return new(foundation.Width + (accumulated.Width + value.Width), foundation.Height + (accumulated.Height + value.Height));
    }

    /// <summary>Accepts only absent or finite animation endpoint values.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the endpoint is valid.</returns>
    private static bool IsFiniteOptional(object? value) => value is null || (value is Size size && double.IsFinite(size.Width) && double.IsFinite(size.Height));

    /// <summary>Validates only implicit values used by the selected endpoint mode.</summary>
    /// <param name="origin">The underlying origin.</param>
    /// <param name="destination">The underlying destination.</param>
    /// <param name="additive">Whether the origin supplies a foundation.</param>
    private void ValidateImplicitValues(Size origin, Size destination, bool additive)
    {
        if ((!From.HasValue || additive) && (!double.IsFinite(origin.Width) || !double.IsFinite(origin.Height)))
        {
            throw new InvalidOperationException("The implicit animation origin is nonfinite.");
        }

        if (To is not null || By is not null || (double.IsFinite(destination.Width) && double.IsFinite(destination.Height)))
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
    private Size ResolveDestination(Size origin, Size defaultDestinationValue)
    {
        if (To is { } destination)
        {
            return destination;
        }

        return By is { } delta ? new Size(origin.Width + delta.Width, origin.Height + delta.Height) : defaultDestinationValue;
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
