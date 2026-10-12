// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides standard font weights.</summary>
public static class FontWeights
{
    /// <summary>Defines thin weight.</summary>
    private const int ThinWeight = 100;

    /// <summary>Defines light weight.</summary>
    private const int LightWeight = 300;

    /// <summary>Defines medium weight.</summary>
    private const int MediumWeight = 500;

    /// <summary>Defines semibold weight.</summary>
    private const int SemiBoldWeight = 600;

    /// <summary>Defines black weight.</summary>
    private const int BlackWeight = 900;

    /// <summary>Gets the thin weight.</summary>
    public static FontWeight Thin => FontWeight.FromOpenTypeWeight(ThinWeight);

    /// <summary>Gets the light weight.</summary>
    public static FontWeight Light => FontWeight.FromOpenTypeWeight(LightWeight);

    /// <summary>Gets the normal weight.</summary>
    public static FontWeight Normal => FontWeight.FromOpenTypeWeight(FontWeight.NormalWeight);

    /// <summary>Gets the medium weight.</summary>
    public static FontWeight Medium => FontWeight.FromOpenTypeWeight(MediumWeight);

    /// <summary>Gets the semibold weight.</summary>
    public static FontWeight SemiBold => FontWeight.FromOpenTypeWeight(SemiBoldWeight);

    /// <summary>Gets the bold weight.</summary>
    public static FontWeight Bold => FontWeight.FromOpenTypeWeight(FontWeight.BoldWeight);

    /// <summary>Gets the black weight.</summary>
    public static FontWeight Black => FontWeight.FromOpenTypeWeight(BlackWeight);
}
