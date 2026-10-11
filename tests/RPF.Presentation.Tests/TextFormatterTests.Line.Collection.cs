// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media.TextFormatting;
using RPF.FontOracle;
using RPF.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks glyph runs of shaped runs whose font is a face of a font collection.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>The face of the collection the shaped runs name.</summary>
    private const int CollectionFace = 1;

    /// <summary>The private-use character only the collection provider shapes, so that tests running at the same time are not affected.</summary>
    private const string CollectionMarker = "\uE000";

    /// <summary>The fragment of the URI of the second face of a collection.</summary>
    private const string CollectionFragment = "#1";

    /// <summary>A shaped run that names the second face of a collection gets a glyph run of that face.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task ShapedRunOfACollectionFaceGetsAGlyphRunOfThatFace()
    {
        using var scope = new CollectionScope(CollectionFace);
        using var line = FormatTextLine(new ScriptSource().Add(CollectionMarker, new LineRun()).End(), 0, WideParagraph, new());
        var runs = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());

        await Assert.That(runs.Count).IsEqualTo(1);
        await Assert.That(runs[0].GlyphRun.GlyphTypeface.FontUri.Fragment).IsEqualTo(CollectionFragment);
        await Assert.That(runs[0].GlyphRun.GlyphTypeface.FontUri.LocalPath).IsEqualTo(new Uri(scope.Path).LocalPath);
        await Assert.That(runs[0].GlyphRun.GlyphIndices[0]).IsEqualTo(scope.GlyphOfA);
    }

    /// <summary>A shaped run without a face index keeps opening the first face of the file.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task ShapedRunWithoutAFaceIndexOpensTheFirstFace()
    {
        using var scope = new CollectionScope(0);
        using var line = FormatTextLine(new ScriptSource().Add(CollectionMarker, new LineRun()).End(), 0, WideParagraph, new());
        var runs = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());

        await Assert.That(runs.Count).IsEqualTo(1);
        await Assert.That(runs[0].GlyphRun.GlyphTypeface.FontUri.Fragment).IsEqualTo(string.Empty);
    }

    /// <summary>Registers a glyph provider whose shaped run is a face of a two-face collection written to a temporary file.</summary>
    private sealed class CollectionScope : IDisposable
    {
        /// <summary>The directory that holds the collection.</summary>
        private readonly string _directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"rpf-collection-{Guid.NewGuid():N}");

        /// <summary>The measurer that was registered before the scope.</summary>
        private readonly ITextMeasurer? _previous = TextServices.Measurer;

        /// <summary>Initializes a new instance of the <see cref="CollectionScope"/> class.</summary>
        /// <param name="faceIndex">The face of the collection the shaped run names.</param>
        internal CollectionScope(int faceIndex)
        {
            _ = Directory.CreateDirectory(_directory);
            Path = System.IO.Path.Combine(_directory, "pair.ttc");
            File.WriteAllBytes(Path, ControlledTrueTypeFont.CreateCollection(false, Guid.NewGuid().ToString("N")));
            var face = new GlyphTypeface(new Uri(faceIndex == 0 ? Path : $"{new Uri(Path).AbsoluteUri}{CollectionFragment}"));
            GlyphOfA = face.CharacterToGlyphMap['A'];
            TextServices.Measurer = new CollectionProvider(Path, faceIndex, GlyphOfA, face.AdvanceWidths[GlyphOfA] * LineEm);
        }

        /// <summary>Gets the path of the collection.</summary>
        internal string Path { get; }

        /// <summary>Gets the glyph of the letter A in the face the shaped run names.</summary>
        internal ushort GlyphOfA { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            TextServices.Measurer = _previous;
            Directory.Delete(_directory, true);
        }
    }

    /// <summary>A glyph provider that shapes every text as one glyph of a face of a font file.</summary>
    /// <param name="path">The font file.</param>
    /// <param name="faceIndex">The face of the file.</param>
    /// <param name="glyph">The glyph.</param>
    /// <param name="advance">The advance of the glyph.</param>
    private sealed class CollectionProvider(string path, int faceIndex, ushort glyph, double advance) : ITextMeasurer, ITextGlyphProvider
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);

        /// <inheritdoc/>
        public ShapedText? ShapeGlyphs(string text, double fontSize, Typeface? typeface, TextShapingOptions options)
        {
            if (text != CollectionMarker)
            {
                return null;
            }

            ShapedTextRun run = new(0, text.Length, path, null, FontWeights.Normal, FontStyles.Normal, StyleSimulations.None, false, 0, advance, [glyph], [advance], null, [0])
            {
                FaceIndex = faceIndex,
            };
            return new(0, [run]);
        }

        /// <inheritdoc/>
        public Geometry? BuildOutline(string text, double fontSize, Typeface? typeface, TextShapingOptions options) => null;
    }
}
