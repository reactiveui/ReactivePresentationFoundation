// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

#nullable disable
namespace System.Windows.Input.Manipulations;

/// <summary>Validates and queries supported manipulation flags.</summary>
internal static class Manipulations2DExtensions
{
    /// <summary>Provides validation and flag queries for manipulation modes.</summary>
    /// <param name="value">The manipulation flags to inspect.</param>
    extension(Manipulations2D value)
    {
        /// <summary>Reports whether the flags contain only supported bits.</summary>
        /// <returns>Whether every flag is supported.</returns>
        internal bool IsValid()
        {
            int maskedValue = (int)value & ~(int)Manipulations2D.All;
            return maskedValue == 0;
        }

        /// <summary>Rejects unsupported flag combinations.</summary>
        /// <param name="property">The property being validated.</param>
        /// <param name="parameterName">The exception parameter name.</param>
        internal void CheckValue(string property, string parameterName)
        {
            if (value.IsValid())
            {
                return;
            }

            throw ManipulationProcessorValidation.InvalidEnum(property, parameterName, value);
        }

        /// <summary>Reports whether any requested flag is supported.</summary>
        /// <param name="supported">The flags to query.</param>
        /// <returns>Whether the sets overlap.</returns>
        internal bool SupportsAny(Manipulations2D supported)
        {
            return (value & supported) != 0;
        }
    }
}
