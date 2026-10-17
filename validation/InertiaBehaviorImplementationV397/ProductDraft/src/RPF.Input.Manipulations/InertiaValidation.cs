// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

#nullable disable

using System.Globalization;

namespace System.Windows.Input.Manipulations;

/// <summary>Validates publicly assignable inertia behavior values.</summary>
internal static class InertiaValidation
{
    /// <summary>Rejects a nonfinite initial velocity before any property changes.</summary>
    /// <param name="value">The proposed property value.</param>
    /// <param name="propertyName">The canonical property name displayed in the exception.</param>
    /// <exception cref="ArgumentOutOfRangeException">The proposed value is outside the property's range.</exception>
    internal static void CheckFinite(float value, string propertyName)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, string.Format(
                CultureInfo.CurrentCulture, "Value of {0} must be finite.", propertyName));
        }
    }

    /// <summary>Rejects a nonfinite or negative desired value before any property changes.</summary>
    /// <param name="value">The proposed property value.</param>
    /// <param name="propertyName">The canonical property name displayed in the exception.</param>
    /// <exception cref="ArgumentOutOfRangeException">The proposed value is outside the property's range.</exception>
    internal static void CheckFiniteNonNegative(float value, string propertyName)
    {
        if (float.IsInfinity(value) || float.IsNaN(value) || value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, string.Format(
                CultureInfo.CurrentCulture, "Value of {0} must be finite and non-negative.", propertyName));
        }
    }

    /// <summary>Rejects an initial expansion radius that is not finite and at least one.</summary>
    /// <param name="value">The proposed property value.</param>
    /// <exception cref="ArgumentOutOfRangeException">The proposed value is outside the property's range.</exception>
    internal static void CheckRadius(float value)
    {
        if (value < 1 || float.IsInfinity(value) || float.IsNaN(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), value,
                "InitialRadius should be a finite number, greater than or equal to 1.");
        }
    }
}
