// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.FontOracle;

/// <summary>Builds a nested fixture with independently known singleton and visible contour counts.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Creates a root with ten raw points and four contours, including one omitted contour.</summary>
    /// <param name="reuseAtGreaterDepth">Whether the root also reaches its first child through an extra component edge.</param>
    /// <returns>The complete composite controls with exact profile maxima.</returns>
    internal static CompositeFixture SingletonProfileFixture(bool reuseAtGreaterDepth = false)
    {
        FontPoint[] points = [new(-0x96, -0x32, false), new(0x32, 0, true), new(0xFB, 0x1F5, false), new(0x1C3, 0, true)];
        var innerBounds = new CompositeBounds(-0x96, -0x32, 0x227, 0x259);
        CompositeComponent inner = new(0x03, 0x04, 0, 0, []);
        var glyphs = new Dictionary<int, CompositeGlyph>
        {
            [0x03] = new(new(-0x96, -0x32, 0x28B, 0x2BD), [inner, new(0x03, 0x02, 0xC8, 0xC8, [])]),
            [0x04] = new(innerBounds, [new(0x03, 1, 0, 0, []), new(0x03, 0x02, 0x64, 0x64, [])]),
        };
        if (reuseAtGreaterDepth)
        {
            glyphs[0x03] = new(innerBounds, [inner, new(0x03, 0x06, 0, 0, [])]);
            glyphs[0x06] = new(innerBounds, [inner]);
        }

        return new(glyphs, LeafPoints: points) { LeafEnds = [0, 0x03] };
    }
}
