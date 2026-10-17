// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from Validations.cs, Exceptions.cs and Strings.resx; see ../LICENSE.TXT.

#nullable disable

using System;
using System.Globalization;
using System.Text;

namespace System.Windows.Input.Manipulations;

/// <summary>Provides only validation reached by the manipulation processor.</summary>
internal static class ManipulationProcessorValidation
{
    /// <summary>The canonical finite nonnegative value message.</summary>
    private static readonly CompositeFormat _finiteNonNegativeFormat = CompositeFormat.Parse("Value of {0} must be finite and non-negative.");

    /// <summary>The canonical invalid flags message.</summary>
    private static readonly CompositeFormat _enumFormat = CompositeFormat.Parse("Value of {0} is outside of the allowed range.");

    /// <summary>Rejects nonfinite or negative values.</summary>
    /// <param name="value">The value used for validation.</param>
    /// <param name="property">The property used for validation.</param>
    internal static void CheckFiniteNonNegative(float value, string property)
    {
        if (!float.IsInfinity(value) && !float.IsNaN(value) && value >= 0)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(value), value, string.Format(CultureInfo.CurrentCulture, _finiteNonNegativeFormat, property));
    }

    /// <summary>Creates the canonical invalid flags exception.</summary>
    /// <param name="property">The property used for validation.</param>
    /// <param name="parameterName">The parameterName used for validation.</param>
    /// <param name="value">The value used for validation.</param>
    /// <returns>The validation exception.</returns>
    internal static ArgumentOutOfRangeException InvalidEnum(string property, string parameterName, Manipulations2D value)
    {
        return new(parameterName, value, string.Format(CultureInfo.CurrentCulture, _enumFormat, property));
    }

    /// <summary>Creates the canonical decreasing timestamp exception.</summary>
    /// <param name="parameterName">The parameterName used for validation.</param>
    /// <param name="value">The value used for validation.</param>
    /// <returns>The validation exception.</returns>
    internal static ArgumentOutOfRangeException InvalidTimestamp(string parameterName, long value)
    {
        return new(parameterName, value, "Timestamp values must not decrease.");
    }
}
