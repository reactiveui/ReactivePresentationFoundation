// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks both complete GlyphRun constructors against the native WPF contract.</summary>
public sealed class GlyphRunFullConstructorContractTests
{
    /// <summary>The advance-width argument name.</summary>
    private const string AdvanceWidthsParameter = "advanceWidths";

    /// <summary>The legacy overload parameter count.</summary>
    private const int OldConstructorLength = 13;

    /// <summary>The scale-aware overload parameter count.</summary>
    private const int NewConstructorLength = 14;

    /// <summary>A negative even bidi level.</summary>
    private const int EvenBidi = -2;

    /// <summary>A second glyph index.</summary>
    private const int SecondGlyph = 2;

    /// <summary>The fixture rendering size.</summary>
    private const double FixtureSize = 10;

    /// <summary>Both overloads expose the expected parameter types and oblivious reference metadata.</summary>
    /// <param name="withScale">Whether the overload includes the display scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConstructorSignatures(bool withScale)
    {
        var parameters = GetConstructor(withScale).GetParameters();
        await Assert.That(GetConstructor(withScale).IsDefined(typeof(ObsoleteAttribute), false)).IsEqualTo(!withScale);
        var expected = new List<Type> { typeof(GlyphTypeface), typeof(int), typeof(bool), typeof(double) };
        if (withScale)
        {
            expected.Add(typeof(float));
        }

        expected.AddRange([typeof(IList<ushort>), typeof(Point), typeof(IList<double>), typeof(IList<Point>), typeof(IList<char>), typeof(string),
            typeof(IList<ushort>), typeof(IList<bool>), typeof(XmlLanguage)]);
        await Assert.That(parameters.Length).IsEqualTo(expected.Count);
        var nullability = new NullabilityInfoContext();
        for (var i = 0; i < parameters.Length; i++)
        {
            var parameter = parameters[i];
            await Assert.That(parameter.ParameterType).IsEqualTo(expected[i]);
            if (!parameter.ParameterType.IsValueType)
            {
                await Assert.That(nullability.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
            }
        }
    }

    /// <summary>The constructor retains caller lists and metadata and exposes its positioning inputs.</summary>
    /// <param name="withScale">Whether to use the overload with display scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConstructorRetainsInputs(bool withScale)
    {
        var data = new Inputs();
        var run = Create(withScale, data);
        await Assert.That(run.GlyphTypeface).IsSameReferenceAs(data.Face);
        await Assert.That(run.GlyphIndices).IsSameReferenceAs(data.Glyphs);
        await Assert.That(run.AdvanceWidths).IsSameReferenceAs(data.Advances);
        await Assert.That(run.GlyphOffsets).IsSameReferenceAs(data.Offsets);
        await Assert.That(run.Characters).IsSameReferenceAs(data.Characters);
        await Assert.That(run.ClusterMap).IsSameReferenceAs(data.Clusters);
        await Assert.That(run.CaretStops).IsSameReferenceAs(data.Carets);
        await Assert.That(run.Language).IsSameReferenceAs(data.Language);
        await Assert.That(run.DeviceFontName).IsSameReferenceAs(data.DeviceName);
        await Assert.That(run.BaselineOrigin).IsEqualTo(data.Origin);
        await Assert.That(run.FontRenderingEmSize).IsEqualTo(data.EmSize);
        await Assert.That(run.PixelsPerDip).IsEqualTo(withScale ? data.Scale : 1F);
    }

    /// <summary>Constructor validation checks size, face, glyphs, advances and offsets in order.</summary>
    /// <param name="withScale">Whether to use the overload with display scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConstructorValidatesRequiredArgumentsInOrder(bool withScale)
    {
        var data = new Inputs { EmSize = double.NaN, Face = null!, Glyphs = null!, Advances = null! };
        var size = await Assert.That(() => Create(withScale, data)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(size!.ParamName).IsEqualTo("renderingEmSize");
        data.EmSize = FixtureSize;
        var face = await Assert.That(() => Create(withScale, data)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(face!.ParamName).IsEqualTo("glyphTypeface");
        data.Face = new(new GlyphTypefaceContractTests.FontFixture().Uri);
        var glyphs = await Assert.That(() => Create(withScale, data)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(glyphs!.ParamName).IsEqualTo("glyphIndices");
        data.Glyphs = [1];
        var advances = await Assert.That(() => Create(withScale, data)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(advances!.ParamName).IsEqualTo(AdvanceWidthsParameter);
        data.Advances = [1, SecondGlyph];
        var count = await Assert.That(() => Create(withScale, data)).ThrowsExactly<ArgumentException>();
        await Assert.That(count!.ParamName).IsEqualTo(AdvanceWidthsParameter);
    }

    /// <summary>Direction validation runs after argument validation and rejects odd sideways levels.</summary>
    /// <param name="withScale">Whether to use the overload with display scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConstructorValidatesSidewaysAfterLists(bool withScale)
    {
        var data = new Inputs { BidiLevel = 1, Sideways = true, Advances = [1, SecondGlyph] };
        var count = await Assert.That(() => Create(withScale, data)).ThrowsExactly<ArgumentException>();
        await Assert.That(count!.ParamName).IsEqualTo(AdvanceWidthsParameter);
        data.Advances = [1];
        var direction = await Assert.That(() => Create(withScale, data)).ThrowsExactly<ArgumentException>();
        await Assert.That(direction!.ParamName).IsNull();
        data.BidiLevel = EvenBidi;
        var run = Create(withScale, data);
        await Assert.That(run.BidiLevel).IsEqualTo(EvenBidi);
        await Assert.That(run.IsSideways).IsTrue();
    }

    /// <summary>Negative zero is accepted by the fast path but rejected before a missing face on the slow path.</summary>
    /// <param name="withScale">Whether to use the overload with display scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConstructorNegativeZeroValidation(bool withScale)
    {
        var data = new Inputs { EmSize = BitConverter.Int64BitsToDouble(long.MinValue) };
        var run = Create(withScale, data);
        await Assert.That(BitConverter.DoubleToInt64Bits(run.FontRenderingEmSize)).IsEqualTo(long.MinValue);
        data.Face = null!;
        var error = await Assert.That(() => Create(withScale, data)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(error!.ParamName).IsEqualTo("renderingEmSize");
    }

    /// <summary>Empty glyph indices are rejected before later mismatched lists.</summary>
    /// <param name="withScale">Whether to use the overload with display scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConstructorRejectsEmptyGlyphIndices(bool withScale)
    {
        var data = new Inputs { Glyphs = [], Advances = [1, SecondGlyph] };
        var error = await Assert.That(() => Create(withScale, data)).ThrowsExactly<ArgumentException>();
        await Assert.That(error!.ParamName).IsEqualTo("glyphIndices");
    }

    /// <summary>Offset and text-list count checks run before the sideways direction check.</summary>
    /// <param name="withScale">Whether to use the overload with display scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConstructorValidatesOptionalListCounts(bool withScale)
    {
        var data = new Inputs { Sideways = true, BidiLevel = 1, Offsets = [default, default], Clusters = [0, 0], Carets = [true] };
        var offsets = await Assert.That(() => Create(withScale, data)).ThrowsExactly<ArgumentException>();
        await Assert.That(offsets!.ParamName).IsEqualTo("glyphOffsets");
        data.Offsets = [default];
        var clusters = await Assert.That(() => Create(withScale, data)).ThrowsExactly<ArgumentException>();
        await Assert.That(clusters!.ParamName).IsEqualTo("clusterMap");
        data.Clusters = [0];
        var carets = await Assert.That(() => Create(withScale, data)).ThrowsExactly<ArgumentException>();
        await Assert.That(carets!.ParamName).IsEqualTo("caretStops");
        data.Carets = [true, true];
        var direction = await Assert.That(() => Create(withScale, data)).ThrowsExactly<ArgumentException>();
        await Assert.That(direction!.ParamName).IsNull();
    }

    /// <summary>Null optional metadata survives full construction.</summary>
    /// <param name="withScale">Whether to use the overload with display scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConstructorRetainsNullMetadata(bool withScale)
    {
        var run = Create(withScale, new Inputs { Language = null!, DeviceName = null! });
        await Assert.That(run.Language).IsNull();
        await Assert.That(run.DeviceFontName).IsNull();
    }

    /// <summary>The first ink result remains cached after mutation, including an empty result.</summary>
    /// <param name="withScale">Whether to use the overload with display scale.</param>
    /// <param name="emptyFirst">Whether the first glyph has an empty outline.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ConstructorCachesInkBounds(bool withScale, bool emptyFirst)
    {
        var data = new Inputs();
        var run = Create(withScale, data);
        data.Glyphs[0] = emptyFirst ? (ushort)0 : (ushort)1;
        var first = run.ComputeInkBoundingBox();
        await Assert.That(first.IsEmpty).IsEqualTo(emptyFirst);
        data.Glyphs[0] = emptyFirst ? (ushort)1 : (ushort)0;
        data.Offsets[0] = new(0, 0);
        await Assert.That(run.ComputeInkBoundingBox()).IsEqualTo(first);
    }

    /// <summary>The scale-aware overload retains display scales without validating them.</summary>
    /// <param name="scale">The supplied scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0F)]
    [Arguments(-1F)]
    [Arguments(float.NaN)]
    public async Task ConstructorRetainsScale(float scale)
    {
        var run = Create(true, new Inputs { Scale = scale });
        await Assert.That(run.PixelsPerDip).IsEqualTo(scale);
    }

    /// <summary>Obtains the requested overload without invoking the legacy obsolete constructor directly.</summary>
    /// <param name="withScale">Whether the overload takes a scale.</param>
    /// <returns>The matching constructor.</returns>
    private static ConstructorInfo GetConstructor(bool withScale)
    {
        foreach (var constructor in typeof(GlyphRun).GetConstructors())
        {
            if (constructor.GetParameters().Length == (withScale ? NewConstructorLength : OldConstructorLength))
            {
                return constructor;
            }
        }

        throw new InvalidOperationException("The full constructor was not found.");
    }

    /// <summary>Invokes a full constructor while preserving its original exception.</summary>
    /// <param name="withScale">Whether the overload takes a scale.</param>
    /// <param name="data">The constructor inputs.</param>
    /// <returns>The constructed run.</returns>
    private static GlyphRun Create(bool withScale, Inputs data)
    {
        var args = new List<object?> { data.Face, data.BidiLevel, data.Sideways, data.EmSize };
        if (withScale)
        {
            args.Add(data.Scale);
        }

        args.AddRange([data.Glyphs, data.Origin, data.Advances, data.Offsets, data.Characters, data.DeviceName, data.Clusters, data.Carets, data.Language]);
        try
        {
            return (GlyphRun)GetConstructor(withScale).Invoke(args.ToArray());
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            throw;
        }
    }

    /// <summary>Contains safe, valid constructor inputs which tests may override.</summary>
    private sealed class Inputs
    {
        /// <summary>Gets or sets the face.</summary>
        public GlyphTypeface Face { get; set; } = new(new GlyphTypefaceContractTests.FontFixture().Uri);

        /// <summary>Gets or sets the bidi level.</summary>
        public int BidiLevel { get; set; }

        /// <summary>Gets or sets a value indicating whether the run is sideways.</summary>
        public bool Sideways { get; set; }

        /// <summary>Gets or sets the rendering size.</summary>
        public double EmSize { get; set; } = FixtureSize;

        /// <summary>Gets or sets the display scale.</summary>
        public float Scale { get; set; } = 1.5F;

        /// <summary>Gets or sets the glyphs.</summary>
        public ushort[] Glyphs { get; set; } = [1];

        /// <summary>Gets or sets the baseline origin.</summary>
        public Point Origin { get; set; } = new(1, -1);

        /// <summary>Gets or sets the advances.</summary>
        public double[] Advances { get; set; } = [1];

        /// <summary>Gets or sets the offsets.</summary>
        public Point[] Offsets { get; set; } = [new(1, 1)];

        /// <summary>Gets or sets the text.</summary>
        public char[] Characters { get; } = ['a'];

        /// <summary>Gets or sets the device font name.</summary>
        public string DeviceName { get; set; } = new(['F', 'o', 'n', 't']);

        /// <summary>Gets or sets the cluster map.</summary>
        public ushort[] Clusters { get; set; } = [0];

        /// <summary>Gets or sets the caret stops.</summary>
        public bool[] Carets { get; set; } = [true, true];

        /// <summary>Gets or sets the language.</summary>
        public XmlLanguage Language { get; set; } = XmlLanguage.GetLanguage("en-US");
    }
}
