// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks transcendental easing formulas, exceptional inputs, and Freezable behavior.</summary>
public sealed class EasingTranscendentalTests
{
    /// <summary>The shape parameter and half-interval scale used by the test cases.</summary>
    private const double ShapeParameter = 2D;

    /// <summary>The normalized sample progress.</summary>
    private const double Sample = .5D;

    /// <summary>The allowed error for transcendental calculations.</summary>
    private const double Tolerance = 1e-12;

    /// <summary>The circular ease-in midpoint.</summary>
    private const double CircleMidpoint = .1339745962155614D;

    /// <summary>The sinusoidal ease-in midpoint.</summary>
    private const double SineMidpoint = .2928932188134524D;

    /// <summary>The exponential ease-in midpoint with the default exponent.</summary>
    private const double ExponentialMidpoint = .2689414213699951D;

    /// <summary>The retracting ease-in midpoint with the default amplitude.</summary>
    private const double BackMidpoint = -.375D;

    /// <summary>The cubic midpoint with retraction disabled.</summary>
    private const double CubicMidpoint = .125D;

    /// <summary>A nonzero exponent within WPF's linear fallback interval.</summary>
    private const double TinyExponent = 1e-16;

    /// <summary>An exponent large enough to overflow the exponential calculation.</summary>
    private const double OverflowExponent = 1000D;

    /// <summary>Verifies default dependency values and independent analytic midpoint values.</summary>
    [Test]
    public void DefaultsAndEaseInCurvesMatchWpf()
    {
        var sine = new SineEase();
        var circle = new CircleEase();
        var exponential = new ExponentialEase();
        var back = new BackEase();
        Require(sine.EasingMode == EasingMode.EaseOut && circle.EasingMode == EasingMode.EaseOut);
        Require(exponential.EasingMode == EasingMode.EaseOut && back.EasingMode == EasingMode.EaseOut);
        Near(exponential.Exponent, ShapeParameter);
        Near(back.Amplitude, 1D);
        Near((double)ExponentialEase.ExponentProperty.GetMetadata(typeof(ExponentialEase)).DefaultValue!, ShapeParameter);
        Near((double)BackEase.AmplitudeProperty.GetMetadata(typeof(BackEase)).DefaultValue!, 1D);
        CheckModes(sine, SineMidpoint);
        CheckModes(circle, CircleMidpoint);
        CheckModes(exponential, ExponentialMidpoint);
        CheckModes(back, BackMidpoint);
    }

    /// <summary>Checks curve-specific handling of out-of-range, NaN, and infinite progress.</summary>
    [Test]
    public void CircleClampsWhileSinePropagatesNonfiniteProgress()
    {
        var circle = new CircleEase { EasingMode = EasingMode.EaseIn };
        Near(circle.Ease(-1D), 0D);
        Near(circle.Ease(ShapeParameter), 1D);
        Near(circle.Ease(double.NegativeInfinity), 0D);
        Near(circle.Ease(double.PositiveInfinity), 1D);
        Require(double.IsNaN(circle.Ease(double.NaN)));
        var sine = new SineEase { EasingMode = EasingMode.EaseIn };
        Near(sine.Ease(-1D), 1D);
        Near(sine.Ease(ShapeParameter), ShapeParameter);
        Require(double.IsNaN(sine.Ease(double.PositiveInfinity)));
        Require(double.IsNaN(sine.Ease(double.NaN)));
    }

    /// <summary>Checks linear fallback, negative exponents, and IEEE overflow behavior.</summary>
    [Test]
    public void ExponentialHandlesZeroNegativeAndNonfiniteExponents()
    {
        var easing = new ExponentialEase { EasingMode = EasingMode.EaseIn, Exponent = 0D };
        Near(easing.Ease(Sample), Sample);
        easing.Exponent = TinyExponent;
        Near(easing.Ease(Sample), Sample);
        easing.Exponent = -TinyExponent;
        Near(easing.Ease(Sample), Sample);
        easing.Exponent = -ShapeParameter;
        Near(easing.Ease(Sample), 1D - ExponentialMidpoint);
        Near(easing.Exponent, -ShapeParameter);
        easing.Exponent = double.NaN;
        Require(double.IsNaN(easing.Ease(Sample)));
        easing.Exponent = double.PositiveInfinity;
        Require(double.IsNaN(easing.Ease(Sample)));
        easing.Exponent = double.NegativeInfinity;
        Near(easing.Ease(Sample), 1D);
        easing.Exponent = OverflowExponent;
        Near(easing.Ease(Sample), 0D);
        Require(double.IsNaN(easing.Ease(1D)));
    }

    /// <summary>Checks that retraction is clamped during evaluation without coercing the dependency value.</summary>
    [Test]
    public void BackClampsNegativeAmplitudeDuringEvaluation()
    {
        var easing = new BackEase { EasingMode = EasingMode.EaseIn, Amplitude = -1D };
        Near(easing.Amplitude, -1D);
        Near(easing.Ease(Sample), CubicMidpoint);
        easing.Amplitude = 0D;
        Near(easing.Ease(Sample), CubicMidpoint);
        easing.Amplitude = double.NaN;
        Require(double.IsNaN(easing.Ease(Sample)));
        easing.Amplitude = double.PositiveInfinity;
        Require(double.IsNegativeInfinity(easing.Ease(Sample)));
        easing.Amplitude = double.NegativeInfinity;
        Near(easing.Ease(Sample), CubicMidpoint);
    }

    /// <summary>Checks that cloning preserves concrete types and settings while frozen objects reject mutation.</summary>
    [Test]
    public void FrozenInstancesCloneToIndependentMutableObjects()
    {
        EasingFunctionBase[] functions =
        [
            new SineEase(),
            new CircleEase(),
            new ExponentialEase { Exponent = -ShapeParameter },
            new BackEase { Amplitude = ShapeParameter },
        ];
        foreach (var function in functions)
        {
            function.EasingMode = EasingMode.EaseIn;
            var expected = function.Ease(Sample);
            Require(function.CanFreeze);
            function.Freeze();
            Require(function.IsFrozen);
            RejectMutation(function);
            var clone = (EasingFunctionBase)function.Clone();
            var currentClone = (EasingFunctionBase)function.CloneCurrentValue();
            Require(clone.GetType() == function.GetType() && currentClone.GetType() == function.GetType());
            Require(!ReferenceEquals(clone, function) && !ReferenceEquals(currentClone, function));
            Require(!clone.IsFrozen && !currentClone.IsFrozen);
            Near(clone.Ease(Sample), expected);
            Near(currentClone.Ease(Sample), expected);
            clone.EasingMode = EasingMode.EaseOut;
            currentClone.EasingMode = EasingMode.EaseInOut;
            Require(function.EasingMode == EasingMode.EaseIn);
        }
    }

    /// <summary>Checks endpoints and mode transformations for a curve with a known midpoint.</summary>
    /// <param name="function">The easing function.</param>
    /// <param name="midpoint">The independent expected ease-in midpoint.</param>
    private static void CheckModes(EasingFunctionBase function, double midpoint)
    {
        function.EasingMode = EasingMode.EaseIn;
        Near(function.Ease(0D), 0D);
        Near(function.Ease(1D), 1D);
        Near(function.Ease(Sample), midpoint);
        function.EasingMode = EasingMode.EaseOut;
        Near(function.Ease(Sample), 1D - midpoint);
        function.EasingMode = EasingMode.EaseInOut;
        Near(function.Ease(Sample), Sample);
        Near(function.Ease(Sample / ShapeParameter), midpoint / ShapeParameter);
        Near(function.Ease(1D - (Sample / ShapeParameter)), 1D - (midpoint / ShapeParameter));
    }

    /// <summary>Requires that a frozen dependency property cannot be changed.</summary>
    /// <param name="function">The frozen easing function.</param>
    private static void RejectMutation(EasingFunctionBase function)
    {
        try
        {
            function.EasingMode = EasingMode.EaseOut;
        }
        catch (InvalidOperationException)
        {
            return;
        }

        throw new InvalidOperationException("A frozen easing function accepted a property change.");
    }

    /// <summary>Checks an expected finite floating point result.</summary>
    /// <param name="actual">The computed value.</param>
    /// <param name="expected">The expected value.</param>
    private static void Near(double actual, double expected) => Require(Math.Abs(actual - expected) < Tolerance);

    /// <summary>Requires an observable easing contract.</summary>
    /// <param name="condition">Whether the contract holds.</param>
    private static void Require(bool condition)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException("The transcendental easing contract was not satisfied.");
    }
}
