// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Shapes a piece of text into clusters with advances.</summary>
internal interface IRunShaper
{
    /// <summary>Shapes text whose characters share one set of properties and one direction.</summary>
    /// <param name="text">The text.</param>
    /// <param name="properties">The properties of the text.</param>
    /// <param name="rightToLeft">Whether the text is right to left.</param>
    /// <param name="units">The unit conversion of the line.</param>
    /// <param name="output">Receives the shaped sub-runs in logical order, which together cover the whole text.</param>
    /// <returns>Whether the shaper could shape the text.</returns>
    bool TryShape(string text, TextRunProperties properties, bool rightToLeft, in LineUnits units, List<ShapedRunData> output);
}
