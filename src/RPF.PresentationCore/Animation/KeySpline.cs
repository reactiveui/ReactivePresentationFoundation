// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable
using System.ComponentModel;
using System.Diagnostics;
using SR = System.Windows.Media.Animation.KeySplineResources;

namespace System.Windows.Media.Animation;

/// <summary>Defines the control points of a cubic spline used by a key frame animation.</summary>
[TypeConverter(typeof(KeySplineConverter))]
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public class KeySpline : Freezable, IFormattable
{
    /// <summary>Defines one third of the desired horizontal accuracy.</summary>
    private const double Accuracy = 0.001; // 1/3 the desired Accuracy in X

    /// <summary>Defines the computational zero threshold.</summary>
    private const double Fuzz = 0.000001; // computational zero

    /// <summary>Defines the degree of the cubic Bezier curve.</summary>
    private const int BezierDegree = 3;

    /// <summary>Defines the divisor used to bisect the search interval.</summary>
    private const int BisectionDivisor = 2;

    /// <summary>Stores the control point for the starting endpoint.</summary>
    private Point _controlPoint1;

    /// <summary>Stores the control point for the ending endpoint.</summary>
    private Point _controlPoint2;

    /// <summary>Indicates whether the spline differs from the identity mapping.</summary>
    private bool _isSpecified;

    /// <summary>Indicates whether the cached coefficients require rebuilding.</summary>
    private bool _isDirty;

    /// <summary>Stores the parameter corresponding to the most recent progress value.</summary>
    private double _parameter;

    /// <summary>Stores three times the first horizontal control coordinate.</summary>
    private double _bx; // 3*points[0].X

    /// <summary>Stores three times the second horizontal control coordinate.</summary>
    private double _cx; // 3*points[1].X

    /// <summary>Stores twice the difference of the horizontal coefficients.</summary>
    private double _horizontalCoefficientDifference; // 2*(Cx - Bx)

    /// <summary>Stores three minus the second horizontal coefficient.</summary>
    private double _threeMinusCx; // 3 - Cx

    /// <summary>Stores three times the first vertical control coordinate.</summary>
    private double _by; // 3*points[0].Y

    /// <summary>Stores three times the second vertical control coordinate.</summary>
    private double _cy; // 3*points[1].Y

    /// <summary>Initializes a new instance of the <see cref="KeySpline"/> class.</summary>
    public KeySpline()
    {
        _controlPoint1 = new(0.0, 0.0);
        _controlPoint2 = new(1.0, 1.0);
    }

    /// <summary>Initializes a new instance of the <see cref="KeySpline"/> class.</summary>
    /// <param name="x1">The first control point's horizontal coordinate.</param>
    /// <param name="y1">The first control point's vertical coordinate.</param>
    /// <param name="x2">The second control point's horizontal coordinate.</param>
    /// <param name="y2">The second control point's vertical coordinate.</param>
    public KeySpline(double x1, double y1, double x2, double y2)
        : this(new Point(x1, y1), new Point(x2, y2))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="KeySpline"/> class.</summary>
    /// <param name="controlPoint1">The control point for the starting endpoint.</param>
    /// <param name="controlPoint2">The control point for the ending endpoint.</param>
    public KeySpline(Point controlPoint1, Point controlPoint2)
    {
        if (!IsValidControlPoint(controlPoint1))
        {
            throw new ArgumentException(SR.Format(
                SR.Animation_KeySpline_InvalidValue,
                nameof(controlPoint1),
                controlPoint1));
        }

        if (!IsValidControlPoint(controlPoint2))
        {
            throw new ArgumentException(SR.Format(
                SR.Animation_KeySpline_InvalidValue,
                nameof(controlPoint2),
                controlPoint2));
        }

        _controlPoint1 = controlPoint1;
        _controlPoint2 = controlPoint2;

        _isDirty = true;
    }

    /// <summary>Gets or sets the control point for the starting endpoint.</summary>
    public Point ControlPoint1
    {
        get
        {
            ReadPreamble();

            return _controlPoint1;
        }

        set
        {
            WritePreamble();

            if (value == _controlPoint1)
            {
                return;
            }

            if (!IsValidControlPoint(value))
            {
                throw new ArgumentException(SR.Format(
                    SR.Animation_KeySpline_InvalidValue,
                    nameof(ControlPoint1),
                    value));
            }

            _controlPoint1 = value;

            WritePostscript();
        }
    }

    /// <summary>Gets or sets the control point for the ending endpoint.</summary>
    public Point ControlPoint2
    {
        get
        {
            ReadPreamble();

            return _controlPoint2;
        }

        set
        {
            WritePreamble();

            if (value == _controlPoint2)
            {
                return;
            }

            if (!IsValidControlPoint(value))
            {
                throw new ArgumentException(SR.Format(
                    SR.Animation_KeySpline_InvalidValue,
                    nameof(ControlPoint2),
                    value));
            }

            _controlPoint2 = value;

            WritePostscript();
        }
    }

    /// <summary>Calculates spline progress from a linear progress value.</summary>
    /// <param name="linearProgress">The linear progress value to transform.</param>
    /// <returns>The corresponding spline progress value.</returns>
    public double GetSplineProgress(double linearProgress)
    {
        ReadPreamble();

        if (_isDirty)
        {
            Build();
        }

        if (!_isSpecified)
        {
            return linearProgress;
        }

        SetParameterFromX(linearProgress);

        return GetBezierValue(_by, _cy, _parameter);
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        ReadPreamble();

        return InternalConvertToString(null, null);
    }

    /// <summary>Formats the spline using the supplied format provider.</summary>
    /// <param name="formatProvider">The format provider, or null to use the current culture.</param>
    /// <returns>The formatted spline control points.</returns>
    public string ToString(IFormatProvider formatProvider)
    {
        ReadPreamble();

        return InternalConvertToString(null, formatProvider);
    }

    /// <summary>Formats the spline control points for the supplied culture.</summary>
    /// <param name="format">The format string retained for upstream API compatibility.</param>
    /// <param name="formatProvider">The format provider, or null to use the current culture.</param>
    /// <returns>The formatted spline control points.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2249", Justification = "Retains upstream composite formatting and argument order.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1223",
        Justification = "Preserves WPF composite formatting, argument order, and provider dispatch for Point IFormattable values.")]
    internal string InternalConvertToString(string format, IFormatProvider formatProvider)
    {
        // Helper to get the numeric list separator for a given culture.
        var separator = KeySplineTokens.GetNumericListSeparator(formatProvider);

        return string.Format(
            formatProvider,
            "{1}{0}{2}",
            separator,
            _controlPoint1,
            _controlPoint2);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore()
    {
        return new KeySpline();
    }

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        var sourceKeySpline = (KeySpline)sourceFreezable;
        base.CloneCore(sourceFreezable);
        CloneCommon(sourceKeySpline);
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        var sourceKeySpline = (KeySpline)sourceFreezable;
        base.CloneCurrentValueCore(sourceFreezable);
        CloneCommon(sourceKeySpline);
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceKeySpline = (KeySpline)sourceFreezable;
        base.GetAsFrozenCore(sourceFreezable);
        CloneCommon(sourceKeySpline);
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceKeySpline = (KeySpline)sourceFreezable;
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CloneCommon(sourceKeySpline);
    }

    /// <inheritdoc/>
    protected override void OnChanged()
    {
        _isDirty = true;

        base.OnChanged();
    }

    /// <summary>Determines whether a control point has a horizontal coordinate in the unit interval.</summary>
    /// <param name="point">The control point to validate.</param>
    /// <returns>Whether the horizontal coordinate is valid.</returns>
    private static bool IsValidControlPoint(Point point)
    {
        return point.X >= 0.0
            && point.X <= 1.0;
    }

    /// <summary>Evaluates a Bezier component at the supplied parameter.</summary>
    /// <param name="b">The second Bezier coefficient.</param>
    /// <param name="c">The third Bezier coefficient.</param>
    /// <param name="t">The parameter at which to evaluate the component.</param>
    /// <returns>The value of the Bezier component.</returns>
    private static double GetBezierValue(double b, double c, double t)
    {
        var s = 1.0 - t;
        var t2 = t * t;

        return (b * t * s * s) + (c * t2 * s) + (t2 * t);
    }

    /// <summary>Computes the cached spline coefficients.</summary>
    private void Build()
    {
        Debug.Assert(_isDirty, "Spline coefficients must require rebuilding.");

        if (_controlPoint1 == new Point(0, 0)
            && _controlPoint2 == new Point(1, 1))
        {
            // This KeySpline would have no effect on the progress.
            _isSpecified = false;
        }
        else
        {
            _isSpecified = true;

            _parameter = 0;

            // X coefficients
            _bx = BezierDegree * _controlPoint1.X;
            _cx = BezierDegree * _controlPoint2.X;
            _horizontalCoefficientDifference = BisectionDivisor * (_cx - _bx);
            _threeMinusCx = BezierDegree - _cx;

            // Y coefficients
            _by = BezierDegree * _controlPoint1.Y;
            _cy = BezierDegree * _controlPoint2.Y;
        }

        _isDirty = false;
    }

    /// <summary>Evaluates the horizontal component and its derivative.</summary>
    /// <param name="t">The parameter at which to evaluate the component.</param>
    /// <param name="x">The horizontal component value.</param>
    /// <param name="dx">The horizontal derivative value.</param>
    private void GetXAndDx(double t, out double x, out double dx)
    {
        Debug.Assert(_isSpecified, "The spline must differ from the identity mapping.");

        var s = 1.0 - t;
        var t2 = t * t;
        var s2 = s * s;

        x = (_bx * t * s2) + (_cx * t2 * s) + (t2 * t);
        dx = (_bx * s2) + (_horizontalCoefficientDifference * s * t) + (_threeMinusCx * t2);
    }

    /// <summary>Solves the horizontal component using the upstream clamped Newton-Raphson iteration.</summary>
    /// <param name="time">The horizontal progress value to solve for.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "SST1443", Justification = "Preserves the upstream numerical solver and its evaluation order.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1198", Justification = "Preserves the upstream numerical solver branches and evaluation order.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "SST1473", Justification = "WPF requires exact endpoint detection; a tolerance would incorrectly snap nearby progress values.")]
    private void SetParameterFromX(double time)
    {
        Debug.Assert(_isSpecified, "The spline must differ from the identity mapping.");

        // Dynamic search interval to clamp with
        double bottom = 0;
        double top = 1;

        if (time == 0)
        {
            _parameter = 0;
        }
        else if (time == 1)
        {
            _parameter = 1;
        }
        else
        {
            // Loop while improving the guess
            while (top - bottom > Fuzz)
            {
                // Get x and dx/dt at the current parameter
                GetXAndDx(_parameter, out var x, out var dx);
                var absdx = Math.Abs(dx);

                // Clamp down the search interval, relying on the monotonicity of X(t)
                if (x > time)
                {
                    top = _parameter; // because parameter > solution
                }
                else
                {
                    bottom = _parameter; // because parameter < solution
                }

                // The desired accuracy is ultimately in y, not in x, so the
                // accuracy needs to be multiplied by dx/dy = (dx/dt) / (dy/dt).
                // But dy/dt <=3, so we omit that
                if (Math.Abs(x - time) < Accuracy * absdx)
                {
                    break; // We're there
                }

                if (absdx > Fuzz)
                {
                    // Nonzero derivative, use Newton-Raphson to obtain the next guess
                    var next = _parameter - ((x - time) / dx);

                    // If next guess is out of the search interval then clamp it in
                    if (next >= top)
                    {
                        _parameter = (_parameter + top) / BisectionDivisor;
                    }
                    else if (next <= bottom)
                    {
                        _parameter = (_parameter + bottom) / BisectionDivisor;
                    }
                    else
                    {
                        // Next guess is inside the search interval, accept it
                        _parameter = next;
                    }
                }
                else // Zero derivative, halve the search interval
                {
                    _parameter = (bottom + top) / BisectionDivisor;
                }
            }
        }
    }

    /// <summary>Copies the control points and invalidates the cached coefficients.</summary>
    /// <param name="sourceKeySpline">The spline whose control points are copied.</param>
    private void CloneCommon(KeySpline sourceKeySpline)
    {
        _controlPoint1 = sourceKeySpline._controlPoint1;
        _controlPoint2 = sourceKeySpline._controlPoint2;
        _isDirty = true;
    }

    /// <inheritdoc/>
    string IFormattable.ToString(string format, IFormatProvider formatProvider)
    {
        ReadPreamble();

        return InternalConvertToString(format, formatProvider);
    }
}
