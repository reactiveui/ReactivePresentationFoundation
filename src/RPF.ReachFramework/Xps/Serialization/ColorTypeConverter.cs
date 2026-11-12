// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Media;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>Represents the color type converter.</summary>
public class ColorTypeConverter : ExpandableObjectConverter
{
    /// <summary>Performs the serialize color context operation.</summary>
    /// <param name="context">The context.</param>
    /// <param name="colorContext">The color context.</param>
    /// <returns>The string.</returns>
    public static string SerializeColorContext(IServiceProvider context, ColorContext colorContext) =>
        throw new NotSupportedException("ColorTypeConverter.SerializeColorContext is not implemented by RPF yet.");
}
