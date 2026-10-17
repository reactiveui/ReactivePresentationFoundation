// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from Validations.cs, Exceptions.cs and Strings.resx; see ../LICENSE.TXT.

#nullable disable

using System;
using System.Globalization;

namespace System.Windows.Input.Manipulations;

/// <summary>Provides only validation reached by the manipulation processor.</summary>
internal static class ManipulationProcessorValidation
{
    internal static void CheckFiniteNonNegative(float value, string property)
    {
        if (!float.IsInfinity(value) && !float.IsNaN(value) && value >= 0)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(
            "value", value,
            string.Format(CultureInfo.CurrentCulture, "Value of {0} must be finite and non-negative.", property));
    }

    internal static ArgumentOutOfRangeException InvalidEnum(string property, string parameterName, Manipulations2D value)
    {
        return new ArgumentOutOfRangeException(
            parameterName, value,
            string.Format(CultureInfo.CurrentCulture, "Value of {0} is outside of the allowed range.", property));
    }

    internal static ArgumentOutOfRangeException InvalidTimestamp(string parameterName, long value)
    {
        return new ArgumentOutOfRangeException(parameterName, value, "Timestamp values must not decrease.");
    }
}
