// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/PrintConfig/PrtCap_Public_Simple.cs.
using System.Globalization;
using System.Text;

namespace System.Printing;

#nullable disable annotations

/// <summary>Describes the range of page scaling percentages a printer supports.</summary>
public sealed class PageScalingFactorRange
{
    /// <summary>The format of the text form: minimum and maximum as a pair.</summary>
    private static readonly CompositeFormat TextFormat = CompositeFormat.Parse("({0}, {1})");

    /// <summary>Initializes a new instance of the <see cref="PageScalingFactorRange"/> class.</summary>
    /// <param name="minimumScale">The smallest supported percentage.</param>
    /// <param name="maximumScale">The largest supported percentage.</param>
    internal PageScalingFactorRange(int minimumScale, int maximumScale)
    {
        MinimumScale = minimumScale;
        MaximumScale = maximumScale;
    }

    /// <summary>Gets the largest supported percentage.</summary>
    public int MaximumScale { get; }

    /// <summary>Gets the smallest supported percentage.</summary>
    public int MinimumScale { get; }

    /// <summary>Formats the range for the current culture.</summary>
    /// <returns>The smallest and the largest percentage as a pair in parentheses.</returns>
    public override string ToString() => string.Format(CultureInfo.CurrentCulture, TextFormat, MinimumScale, MaximumScale);
}
