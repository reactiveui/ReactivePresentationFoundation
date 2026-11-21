// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Media;

namespace System.Windows.Media.TextFormatting;

/// <summary>Chooses the shaper of a line at run time: the registered renderer, then the font file of the typeface, then the measurer.</summary>
internal static class LineShaping
{
    /// <summary>Shapes text with the first shaper that can.</summary>
    /// <param name="text">The text.</param>
    /// <param name="properties">The properties of the text.</param>
    /// <param name="rightToLeft">Whether the text is right to left.</param>
    /// <param name="units">The unit conversion.</param>
    /// <returns>The shaped sub-runs in logical order.</returns>
    internal static List<ShapedRunData> Shape(string text, TextRunProperties properties, bool rightToLeft, in LineUnits units)
    {
        List<ShapedRunData> output = [];
        if (TextServices.Measurer is ITextGlyphProvider && ProviderRunShaper.Instance.TryShape(text, properties, rightToLeft, units, output))
        {
            return output;
        }

        if (FaceRunShaper.Instance.TryShape(text, properties, rightToLeft, units, output))
        {
            return output;
        }

        if (MeasurerRunShaper.Instance.TryShape(text, properties, rightToLeft, units, output))
        {
            return output;
        }

        throw new NotSupportedException("The text could not be measured: no font file resolves for the typeface and the registered measurer returned inconsistent clusters.");
    }
}
