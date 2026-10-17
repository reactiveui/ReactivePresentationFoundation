// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

#nullable disable
namespace System.Windows.Input.Manipulations;

/// <summary>Specifies the possible affine two-dimensional manipulations.</summary>
[Flags]
public enum Manipulations2D
{
    /// <summary>No manipulations.</summary>
    None = 0,

    /// <summary>Translation along the horizontal axis.</summary>
    TranslateX = 1,

    /// <summary>Translation along the vertical axis.</summary>
    TranslateY = 2,

    /// <summary>Translation along either or both axes.</summary>
    Translate = TranslateX | TranslateY,

    /// <summary>Scaling along both axes.</summary>
    Scale = 4,

    /// <summary>Rotation around the pivot.</summary>
    Rotate = 8,

    /// <summary>All available manipulations.</summary>
    All = Translate | Rotate | Scale,
}

/// <summary>Validates and queries supported manipulation flags.</summary>
internal static class Manipulations2DUtil
{
    internal static bool IsValid(this Manipulations2D value)
    {
        int maskedValue = (int)value & ~(int)Manipulations2D.All;
        return maskedValue == 0;
    }

    internal static void CheckValue(this Manipulations2D value, string property, string parameterName)
    {
        if (!value.IsValid())
        {
            throw ManipulationProcessorValidation.InvalidEnum(property, parameterName, value);
        }
    }

    internal static bool SupportsAny(this Manipulations2D value, Manipulations2D supported)
    {
        return (value & supported) != 0;
    }
}
