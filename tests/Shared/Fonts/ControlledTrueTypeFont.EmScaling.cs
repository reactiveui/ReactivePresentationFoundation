// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.FontOracle;

/// <summary>Builds the font used to observe outline scaling precision.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Builds a quadratic with opposing control and endpoint coordinates followed by a line.</summary>
    /// <param name="units">The design units per em.</param>
    /// <param name="direction">The sign of the curve endpoints.</param>
    /// <returns>The complete TrueType font.</returns>
    internal static byte[] CreateEmScaling(int units, int direction)
    {
        const short extent = 2;
        var endpoint = direction * extent;
        FontPoint[] points = [new(endpoint, -endpoint, true), new(-direction, direction, false), new(endpoint, -endpoint, true), new(-endpoint, endpoint, true)];
        return CreateComposite(new(new Dictionary<int, CompositeGlyph>(), Units: units, LeafBearing: -extent, Identity: Guid.NewGuid().ToString("N"), LeafPoints: points));
    }
}
