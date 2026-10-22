// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace System.Windows.Media.Animation;

/// <summary>Animates rotations using explicit or implicit endpoints and optional easing.</summary>
public class Rotation3DAnimation : Rotation3DAnimationBase
{
    /// <summary>Identifies the optional progress transformation.</summary>
    public static readonly DependencyProperty EasingFunctionProperty = DependencyProperty.Register(nameof(EasingFunction), typeof(IEasingFunction), typeof(Rotation3DAnimation), new((object?)null));

    /// <summary>Identifies the optional start value.</summary>
    public static readonly DependencyProperty FromProperty = DependencyProperty.Register(nameof(From), typeof(Rotation3D), typeof(Rotation3DAnimation), new((object?)null), IsValidOptional);

    /// <summary>Identifies the optional destination value.</summary>
    public static readonly DependencyProperty ToProperty = DependencyProperty.Register(nameof(To), typeof(Rotation3D), typeof(Rotation3DAnimation), new((object?)null), IsValidOptional);

    /// <summary>Identifies the optional relative displacement.</summary>
    public static readonly DependencyProperty ByProperty = DependencyProperty.Register(nameof(By), typeof(Rotation3D), typeof(Rotation3DAnimation), new((object?)null), IsValidOptional);

    /// <summary>Identifies whether explicit endpoints are offsets from the implicit origin.</summary>
    private static readonly DependencyProperty IsAdditiveProperty = DependencyProperty.Register(nameof(IsAdditive), typeof(bool), typeof(Rotation3DAnimation), new(false));

    /// <summary>Identifies whether each completed iteration adds its displacement.</summary>
    private static readonly DependencyProperty IsCumulativeProperty = DependencyProperty.Register(nameof(IsCumulative), typeof(bool), typeof(Rotation3DAnimation), new(false));

    /// <summary>Initializes a new instance of the <see cref="Rotation3DAnimation"/> class.</summary>
    public Rotation3DAnimation()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Rotation3DAnimation"/> class.</summary>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward iteration duration.</param>
    public Rotation3DAnimation(Rotation3D toValue, Duration duration)
    {
        To = toValue;
        Duration = duration;
    }

    /// <summary>Initializes a new instance of the <see cref="Rotation3DAnimation"/> class.</summary>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward duration.</param>
    /// <param name="fillBehavior">The end behavior.</param>
    public Rotation3DAnimation(Rotation3D toValue, Duration duration, FillBehavior fillBehavior)
        : this(toValue, duration) => FillBehavior = fillBehavior;

    /// <summary>Initializes a new instance of the <see cref="Rotation3DAnimation"/> class.</summary>
    /// <param name="fromValue">The origin.</param>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward duration.</param>
    public Rotation3DAnimation(Rotation3D fromValue, Rotation3D toValue, Duration duration)
        : this(toValue, duration) => From = fromValue;

    /// <summary>Initializes a new instance of the <see cref="Rotation3DAnimation"/> class.</summary>
    /// <param name="fromValue">The origin.</param>
    /// <param name="toValue">The destination.</param>
    /// <param name="duration">The forward duration.</param>
    /// <param name="fillBehavior">The end behavior.</param>
    public Rotation3DAnimation(Rotation3D fromValue, Rotation3D toValue, Duration duration, FillBehavior fillBehavior)
        : this(fromValue, toValue, duration) => FillBehavior = fillBehavior;

    /// <summary>Gets or sets the function that transforms iteration progress.</summary>
    public IEasingFunction? EasingFunction
    {
        get => (IEasingFunction?)GetValue(EasingFunctionProperty);
        set => SetValue(EasingFunctionProperty, value);
    }

    /// <summary>Gets or sets the optional origin.</summary>
    public Rotation3D? From
    {
        get => (Rotation3D?)GetValue(FromProperty);
        set => SetValue(FromProperty, value);
    }

    /// <summary>Gets or sets the optional destination.</summary>
    public Rotation3D? To
    {
        get => (Rotation3D?)GetValue(ToProperty);
        set => SetValue(ToProperty, value);
    }

    /// <summary>Gets or sets the optional displacement, used when To is absent.</summary>
    public Rotation3D? By
    {
        get => (Rotation3D?)GetValue(ByProperty);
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
    public new Rotation3DAnimation Clone() => (Rotation3DAnimation)base.Clone();

    /// <inheritdoc/>
#nullable disable annotations
    protected override Freezable CreateInstanceCore()
#nullable restore annotations
        => new Rotation3DAnimation();

    /// <inheritdoc/>
    protected override Rotation3D GetCurrentValueCore(Rotation3D defaultOriginValue, Rotation3D defaultDestinationValue, AnimationClock animationClock)
    {
        var additive = UsesAdditiveOrigin();
        var origin = From ?? (additive ? Rotation3D.Identity : defaultOriginValue);
        var destination = ResolveDestination(origin, defaultDestinationValue);
        var progress = animationClock.CurrentProgress ?? throw new InvalidOperationException("The clock has no active progress.");
        progress = EaseProgress(progress);
        ValidateImplicitValues(defaultOriginValue, defaultDestinationValue, additive);
        var value = Interpolate(origin, destination, progress);
        var accumulated = Rotation3D.Identity;
        if (IsCumulative && animationClock.CurrentIteration is int iteration && iteration > 1)
        {
            accumulated = Scale(Subtract(destination, origin), iteration - 1);
        }

        var foundation = additive ? defaultOriginValue : Rotation3D.Identity;
        return Add(foundation, Add(accumulated, value));
    }

    /// <summary>Accepts absent or valid rotation endpoints.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the endpoint is valid.</returns>
    private static bool IsValidOptional(object? value) => value is null || (value is Rotation3D rotation && IsValidRotation3D(rotation));

    /// <summary>Accepts rotation values using the animation rotation validity contract.</summary>
    /// <param name="value">The rotation.</param>
    /// <returns>Whether every quaternion component is finite.</returns>
    private static bool IsValidRotation3D(Rotation3D value)
    {
        var quaternion = value.InternalQuaternion;
        return double.IsFinite(quaternion.X) && double.IsFinite(quaternion.Y) && double.IsFinite(quaternion.Z) && double.IsFinite(quaternion.W);
    }

    /// <summary>Composes two rotations.</summary>
    /// <param name="from">The first rotation.</param>
    /// <param name="to">The second rotation.</param>
    /// <returns>The composed rotation.</returns>
    private static QuaternionRotation3D Add(Rotation3D from, Rotation3D to) => new((from ?? Rotation3D.Identity).InternalQuaternion * (to ?? Rotation3D.Identity).InternalQuaternion);

    /// <summary>Computes the rotational displacement.</summary>
    /// <param name="from">The destination rotation.</param>
    /// <param name="to">The origin rotation.</param>
    /// <returns>The relative rotation.</returns>
    private static QuaternionRotation3D Subtract(Rotation3D from, Rotation3D to)
    {
        var inverse = to.InternalQuaternion;
        inverse.Invert();
        return new(from.InternalQuaternion * inverse);
    }

    /// <summary>Scales the angle of a rotational displacement.</summary>
    /// <param name="value">The rotation.</param>
    /// <param name="factor">The scale.</param>
    /// <returns>The scaled rotation.</returns>
    private static QuaternionRotation3D Scale(Rotation3D value, double factor)
    {
        var quaternion = value.InternalQuaternion;
        return new(new Quaternion(quaternion.Axis, quaternion.Angle * factor));
    }

    /// <summary>Interpolates between rotations.</summary>
    /// <param name="from">The origin.</param>
    /// <param name="to">The destination.</param>
    /// <param name="progress">The progress.</param>
    /// <returns>The interpolated rotation.</returns>
    private static QuaternionRotation3D Interpolate(Rotation3D from, Rotation3D to, double progress) => new(Quaternion.Slerp(from.InternalQuaternion, to.InternalQuaternion, progress));

    /// <summary>Validates only implicit values used by the selected endpoint mode.</summary>
    /// <param name="origin">The underlying origin.</param>
    /// <param name="destination">The underlying destination.</param>
    /// <param name="additive">Whether the origin supplies a foundation.</param>
    private void ValidateImplicitValues(Rotation3D origin, Rotation3D destination, bool additive)
    {
        if ((From is null || additive) && !IsValidRotation3D(origin))
        {
            throw new InvalidOperationException("The implicit animation origin is nonfinite.");
        }

        if (To is not null || By is not null || IsValidRotation3D(destination))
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
    private Rotation3D ResolveDestination(Rotation3D origin, Rotation3D defaultDestinationValue)
    {
        if (To is { } destination)
        {
            return destination;
        }

        return By is { } delta ? Add(origin, delta) : defaultDestinationValue;
    }

    /// <summary>Determines whether explicit endpoints offset the implicit origin.</summary>
    /// <returns>Whether the origin supplies an additive base.</returns>
    private bool UsesAdditiveOrigin()
    {
        if (From is null && To is null && By is not null)
        {
            return true;
        }

        return IsAdditive && From is not null && (To is not null || By is not null);
    }
}
