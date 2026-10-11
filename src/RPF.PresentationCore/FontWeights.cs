// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
namespace System.Windows;

/// <summary>Provides standard font weights.</summary>
public static class FontWeights
{
    /// <summary>Defines thin weight.</summary>
    private const int ThinWeight = 100;

    /// <summary>Defines extra light weight.</summary>
    private const int ExtraLightWeight = 200;

    /// <summary>Defines light weight.</summary>
    private const int LightWeight = 300;

    /// <summary>Defines medium weight.</summary>
    private const int MediumWeight = 500;

    /// <summary>Defines semibold weight.</summary>
    private const int SemiBoldWeight = 600;

    /// <summary>Defines extra bold weight.</summary>
    private const int ExtraBoldWeight = 800;

    /// <summary>Defines black weight.</summary>
    private const int BlackWeight = 900;

    /// <summary>Defines extra black weight.</summary>
    private const int ExtraBlackWeight = 950;

    /// <summary>Gets the thin weight.</summary>
    public static FontWeight Thin => FontWeight.FromOpenTypeWeight(ThinWeight);

    /// <summary>Gets the extra light weight.</summary>
    public static FontWeight ExtraLight => FontWeight.FromOpenTypeWeight(ExtraLightWeight);

    /// <summary>Gets the ultra light weight, an alias for extra light.</summary>
    public static FontWeight UltraLight => FontWeight.FromOpenTypeWeight(ExtraLightWeight);

    /// <summary>Gets the light weight.</summary>
    public static FontWeight Light => FontWeight.FromOpenTypeWeight(LightWeight);

    /// <summary>Gets the normal weight.</summary>
    public static FontWeight Normal => FontWeight.FromOpenTypeWeight(FontWeight.NormalWeight);

    /// <summary>Gets the regular weight, an alias for normal.</summary>
    public static FontWeight Regular => FontWeight.FromOpenTypeWeight(FontWeight.NormalWeight);

    /// <summary>Gets the medium weight.</summary>
    public static FontWeight Medium => FontWeight.FromOpenTypeWeight(MediumWeight);

    /// <summary>Gets the demi bold weight, an alias for semibold.</summary>
    public static FontWeight DemiBold => FontWeight.FromOpenTypeWeight(SemiBoldWeight);

    /// <summary>Gets the semibold weight.</summary>
    public static FontWeight SemiBold => FontWeight.FromOpenTypeWeight(SemiBoldWeight);

    /// <summary>Gets the bold weight.</summary>
    public static FontWeight Bold => FontWeight.FromOpenTypeWeight(FontWeight.BoldWeight);

    /// <summary>Gets the extra bold weight.</summary>
    public static FontWeight ExtraBold => FontWeight.FromOpenTypeWeight(ExtraBoldWeight);

    /// <summary>Gets the ultra bold weight, an alias for extra bold.</summary>
    public static FontWeight UltraBold => FontWeight.FromOpenTypeWeight(ExtraBoldWeight);

    /// <summary>Gets the black weight.</summary>
    public static FontWeight Black => FontWeight.FromOpenTypeWeight(BlackWeight);

    /// <summary>Gets the heavy weight, an alias for black.</summary>
    public static FontWeight Heavy => FontWeight.FromOpenTypeWeight(BlackWeight);

    /// <summary>Gets the extra black weight.</summary>
    public static FontWeight ExtraBlack => FontWeight.FromOpenTypeWeight(ExtraBlackWeight);

    /// <summary>Gets the ultra black weight, an alias for extra black.</summary>
    public static FontWeight UltraBlack => FontWeight.FromOpenTypeWeight(ExtraBlackWeight);
}
