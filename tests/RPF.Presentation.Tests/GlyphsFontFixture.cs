// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using RPF.FontOracle;

namespace RPF.Presentation.Tests;

/// <summary>Provides a small TrueType font written to a temporary file, for tests of <see cref="System.Windows.Documents.Glyphs"/>.</summary>
/// <remarks>The font maps the space and the letters A to E to glyphs 5, 1, 2, 3, 4 and 6; every glyph advances 0.6 em except the space, which advances 0.3 em.</remarks>
internal static class GlyphsFontFixture
{
    /// <summary>The name of the font file.</summary>
    internal const string FileName = "glyphs-fixture.ttf";

    /// <summary>The font source, created on first use.</summary>
    private static readonly Lazy<Uri> Font = new(CreateFont);

    /// <summary>Gets the URI of the font file.</summary>
    internal static Uri Source => Font.Value;

    /// <summary>Writes the font to a temporary file that is deleted when the process exits.</summary>
    /// <returns>The URI of the font file.</returns>
    private static Uri CreateFont()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-glyphs-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, FileName);
        File.WriteAllBytes(path, ControlledTrueTypeFont.Create(curve: new(Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture), null, null)));
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Directory.Delete(directory, true);
        return new(path);
    }
}
