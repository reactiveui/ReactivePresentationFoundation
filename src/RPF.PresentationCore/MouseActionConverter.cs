// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows.Input;

#nullable disable

/// <summary>Converts mouse actions to and from text.</summary>
public class MouseActionConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        if (destinationType != typeof(string))
        {
            return false;
        }

        if (context is null || context.Instance is null)
        {
            return false;
        }

        return IsDefinedMouseAction((MouseAction)context.Instance);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Matches the WPF public parameter name.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Matches the WPF public parameter name.")]
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object source)
    {
        if (source is not string mouseAction)
        {
            throw GetConvertFromException(source);
        }

        var token = mouseAction.AsSpan().Trim();
        return token switch
        {
            _ when token.IsEmpty => MouseAction.None,
            _ when token.Equals("None", StringComparison.OrdinalIgnoreCase) => MouseAction.None,
            _ when token.Equals("LeftClick", StringComparison.OrdinalIgnoreCase) => MouseAction.LeftClick,
            _ when token.Equals("RightClick", StringComparison.OrdinalIgnoreCase) => MouseAction.RightClick,
            _ when token.Equals("MiddleClick", StringComparison.OrdinalIgnoreCase) => MouseAction.MiddleClick,
            _ when token.Equals("WheelClick", StringComparison.OrdinalIgnoreCase) => MouseAction.WheelClick,
            _ when token.Equals("LeftDoubleClick", StringComparison.OrdinalIgnoreCase) => MouseAction.LeftDoubleClick,
            _ when token.Equals("RightDoubleClick", StringComparison.OrdinalIgnoreCase) => MouseAction.RightDoubleClick,
            _ when token.Equals("MiddleDoubleClick", StringComparison.OrdinalIgnoreCase) => MouseAction.MiddleDoubleClick,
            _ => throw new NotSupportedException($"Unsupported MouseAction '{token}'."),
        };
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        if (value is null || destinationType != typeof(string))
        {
            throw GetConvertToException(value, destinationType);
        }

        var mouseAction = (MouseAction)value;
        return mouseAction switch
        {
            MouseAction.None => string.Empty,
            MouseAction.LeftClick => "LeftClick",
            MouseAction.RightClick => "RightClick",
            MouseAction.MiddleClick => "MiddleClick",
            MouseAction.WheelClick => "WheelClick",
            MouseAction.LeftDoubleClick => "LeftDoubleClick",
            MouseAction.RightDoubleClick => "RightDoubleClick",
            MouseAction.MiddleDoubleClick => "MiddleDoubleClick",
            _ => throw new InvalidEnumArgumentException(nameof(value), (int)mouseAction, typeof(MouseAction)),
        };
    }

    /// <summary>Determines whether the action is in the defined enumeration range.</summary>
    /// <param name="mouseAction">The mouse action.</param>
    /// <returns>Whether the action is defined.</returns>
    internal static bool IsDefinedMouseAction(MouseAction mouseAction) => mouseAction is >= MouseAction.None and <= MouseAction.MiddleDoubleClick;
}
