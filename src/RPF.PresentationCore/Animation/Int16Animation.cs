// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Animates 16-bit integers using explicit or implicit endpoints and optional easing.</summary>
public class Int16Animation : Int16AnimationBase
{
    /// <summary>Identifies the optional progress transformation.</summary>
    public static readonly DependencyProperty EasingFunctionProperty = DependencyProperty.Register(nameof(EasingFunction), typeof(IEasingFunction), typeof(Int16Animation), new((object?)null));

    /// <summary>Identifies the optional start value.</summary>
    public static readonly DependencyProperty FromProperty = DependencyProperty.Register(nameof(From), typeof(short?), typeof(Int16Animation), new((object?)null), IsValidOptional);

    /// <summary>Identifies the optional destination value.</summary>
    public static readonly DependencyProperty ToProperty = DependencyProperty.Register(nameof(To), typeof(short?), typeof(Int16Animation), new((object?)null), IsValidOptional);

    /// <summary>Identifies the optional relative displacement.</summary>
    public static readonly DependencyProperty ByProperty = DependencyProperty.Register(nameof(By), typeof(short?), typeof(Int16Animation), new((object?)null), IsValidOptional);

    /// <summary>Identifies whether explicit endpoints are offsets from the implicit origin.</summary>
    private static readonly DependencyProperty IsAdditiveProperty = DependencyProperty.Register(nameof(IsAdditive), typeof(bool), typeof(Int16Animation), new(false));

    /// <summary>Identifies whether each completed iteration adds its displacement.</summary>
    private static readonly DependencyProperty IsCumulativeProperty = DependencyProperty.Register(nameof(IsCumulative), typeof(bool), typeof(Int16Animation), new(false));

    /// <summary>Initializes a new instance of the <see cref="Int16Animation"/> class.</summary>
    public Int16Animation()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Int16Animation"/> class.</summary>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward iteration duration.</param>
    public Int16Animation(short toValue, Duration duration)
    {
        To = toValue;
        Duration = duration;
    }

    /// <summary>Initializes a new instance of the <see cref="Int16Animation"/> class.</summary>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward duration.</param>
    /// <param name="fillBehavior">The end behavior.</param>
    public Int16Animation(short toValue, Duration duration, FillBehavior fillBehavior)
        : this(toValue, duration) => FillBehavior = fillBehavior;

    /// <summary>Initializes a new instance of the <see cref="Int16Animation"/> class.</summary>
    /// <param name="fromValue">The origin.</param>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward duration.</param>
    public Int16Animation(short fromValue, short toValue, Duration duration)
        : this(toValue, duration) => From = fromValue;

    /// <summary>Initializes a new instance of the <see cref="Int16Animation"/> class.</summary>
    /// <param name="fromValue">The origin.</param>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward duration.</param>
    /// <param name="fillBehavior">The end behavior.</param>
    public Int16Animation(short fromValue, short toValue, Duration duration, FillBehavior fillBehavior)
        : this(fromValue, toValue, duration) => FillBehavior = fillBehavior;

    /// <summary>Gets or sets the function that transforms iteration progress.</summary>
    public IEasingFunction? EasingFunction
    {
        get => (IEasingFunction?)GetValue(EasingFunctionProperty);
        set => SetValue(EasingFunctionProperty, value);
    }

    /// <summary>Gets or sets the optional origin.</summary>
    public short? From
    {
        get => (short?)GetValue(FromProperty);
        set => SetValue(FromProperty, value);
    }

    /// <summary>Gets or sets the optional destination.</summary>
    public short? To
    {
        get => (short?)GetValue(ToProperty);
        set => SetValue(ToProperty, value);
    }

    /// <summary>Gets or sets the optional displacement, used when To is absent.</summary>
    public short? By
    {
        get => (short?)GetValue(ByProperty);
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
    public new Int16Animation Clone() => (Int16Animation)base.Clone();

    /// <inheritdoc/>
#nullable disable annotations
    protected override Freezable CreateInstanceCore()
#nullable restore annotations
        => new Int16Animation();

    /// <inheritdoc/>
    protected override short GetCurrentValueCore(short defaultOriginValue, short defaultDestinationValue, AnimationClock animationClock)
    {
        var additive = UsesAdditiveOrigin();
        var origin = From ?? (additive ? (short)0 : defaultOriginValue);
        var destination = ResolveDestination(origin, defaultDestinationValue);
        var progress = animationClock.CurrentProgress ?? throw new InvalidOperationException("The clock has no active progress.");
        progress = EaseProgress(progress);
        var value = Int16AnimationOperations.Interpolate(origin, destination, progress);
        var accumulated = (short)0;
        if (IsCumulative && animationClock.CurrentIteration is int iteration && iteration > 1)
        {
            accumulated = unchecked((short)((double)unchecked((short)(destination - origin)) * (iteration - 1)));
        }

        var foundation = additive ? defaultOriginValue : (short)0;
        return unchecked((short)(foundation + unchecked((short)(accumulated + value))));
    }

    /// <summary>Accepts absent or short animation endpoint values.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the endpoint is valid.</returns>
    private static bool IsValidOptional(object? value) => value is null || value is short;

    /// <summary>Transforms progress without changing endpoint or iteration accumulation.</summary>
    /// <param name="progress">The clock progress.</param>
    /// <returns>The eased progress.</returns>
    private double EaseProgress(double progress) => EasingFunction?.Ease(progress) ?? progress;

    /// <summary>Resolves the explicit endpoint or relative displacement.</summary>
    /// <param name="origin">The resolved start value.</param>
    /// <param name="defaultDestinationValue">The implicit destination.</param>
    /// <returns>The resolved endpoint.</returns>
    private short ResolveDestination(short origin, short defaultDestinationValue)
    {
        if (To is { } destination)
        {
            return destination;
        }

        return By is { } delta ? unchecked((short)(origin + delta)) : defaultDestinationValue;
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
