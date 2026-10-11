// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows.Media.Animation;
using SR = System.Windows.Media.Animation.KeySplineResources;
using TokenizerHelper = System.Windows.Media.Animation.KeySplineTokens;

namespace System.Windows;

/// <summary>Converts spline control points to and from text and constructor descriptors.</summary>
public class KeySplineConverter : TypeConverter
{
    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Retains the canonical WPF KeySplineConverter parameter names.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserves canonical WPF public parameter names for named-argument compatibility.")]
    public override bool CanConvertFrom(ITypeDescriptorContext typeDescriptor, Type destinationType)
        => destinationType == typeof(string);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
        => destinationType == typeof(InstanceDescriptor) || destinationType == typeof(string);

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Retains the canonical WPF KeySplineConverter parameter names.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserves canonical WPF public parameter names for named-argument compatibility.")]
    public override object ConvertFrom(
        ITypeDescriptorContext context,
        CultureInfo cultureInfo,
        object value)
    {
        var stringValue = value as string;

        if (value is null)
        {
            throw new NotSupportedException(SR.Converter_ConvertFromNotSupported);
        }

        var th = new TokenizerHelper(stringValue, cultureInfo);

        return new KeySpline(
            Convert.ToDouble(th.NextTokenRequired(), cultureInfo),
            Convert.ToDouble(th.NextTokenRequired(), cultureInfo),
            Convert.ToDouble(th.NextTokenRequired(), cultureInfo),
            Convert.ToDouble(th.NextTokenRequired(), cultureInfo));
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Retains the canonical WPF KeySplineConverter parameter names.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserves canonical WPF public parameter names for named-argument compatibility.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2249", Justification = "Retains upstream composite formatting and argument order.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1223", Justification = "Preserves WPF composite formatting, argument order, and culture-provider dispatch.")]
    public override object ConvertTo(
        ITypeDescriptorContext context,
        CultureInfo cultureInfo,
        object value,
        Type destinationType)
    {
        if (value is KeySpline keySpline && destinationType is not null)
        {
            if (destinationType == typeof(InstanceDescriptor))
            {
                var ci = typeof(KeySpline).GetConstructor(
                    [typeof(double), typeof(double), typeof(double), typeof(double)]);

                return new InstanceDescriptor(
                    ci,
                    new object[]
                    {
                        keySpline.ControlPoint1.X, keySpline.ControlPoint1.Y,
                        keySpline.ControlPoint2.X, keySpline.ControlPoint2.Y
                    });
            }

            if (destinationType == typeof(string))
            {
                return string.Format(
                    cultureInfo,
                    "{0}{4}{1}{4}{2}{4}{3}",
                    keySpline.ControlPoint1.X,
                    keySpline.ControlPoint1.Y,
                    keySpline.ControlPoint2.X,
                    keySpline.ControlPoint2.Y,
                    cultureInfo?.TextInfo.ListSeparator ?? CultureInfo.InvariantCulture.TextInfo.ListSeparator);
            }
        }

        // Pass unhandled cases to base class (which will throw exceptions for null value or destinationType.)
        return base.ConvertTo(context, cultureInfo, value, destinationType);
    }
}
