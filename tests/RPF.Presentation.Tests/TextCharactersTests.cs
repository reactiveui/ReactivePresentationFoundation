// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks the retained data and validation contract of text-character runs.</summary>
public sealed class TextCharactersTests
{
    /// <summary>The requested segment length and invalid single-character offset.</summary>
    private const int PairLength = 2;

    /// <summary>A requested length exceeding the one-character buffer.</summary>
    private const int LongLength = 3;

    /// <summary>The complete sample word length.</summary>
    private const int WordLength = 5;

    /// <summary>Array data preserves its offset and properties identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArraySegmentRetainsOffsetAndProperties()
    {
        char[] characters = ['x', 'a', 'b', 'c'];
        TestProperties properties = new();
        TextCharacters run = new(characters, 1, PairLength, properties);
        var buffer = ReadBuffer(run);
        var retainedArray = buffer.GetType().GetField("_characterArray", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(buffer);
        await Assert.That(run.Length).IsEqualTo(PairLength);
        await Assert.That(run.Properties).IsSameReferenceAs(properties);
        await Assert.That(ReadOffset(run)).IsEqualTo(1);
        await Assert.That(retainedArray).IsSameReferenceAs(characters);
        await Assert.That(run.CharacterBufferReference).IsEqualTo(run.CharacterBufferReference);
    }

    /// <summary>String overloads retain the complete string or the requested segment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StringOverloadsPreserveData()
    {
        TestProperties properties = new();
        TextCharacters whole = new("hello", properties);
        TextCharacters segment = new("hello", PairLength, PairLength, properties);
        await Assert.That(whole.Length).IsEqualTo(WordLength);
        await Assert.That(ReadOffset(whole)).IsEqualTo(0);
        await Assert.That(segment.Length).IsEqualTo(PairLength);
        await Assert.That(ReadOffset(segment)).IsEqualTo(PairLength);
        await Assert.That(segment.Properties).IsSameReferenceAs(properties);
    }

    /// <summary>Run length and hinting size are not checked against the buffer or rendering size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorDoesNotAddBufferOrHintingValidation()
    {
        TextCharacters run = new("x", 0, LongLength, new TestProperties { HintingSize = -1 });
        await Assert.That(run.Length).IsEqualTo(LongLength);
        await Assert.That(run.Properties.FontHintingEmSize).IsEqualTo(-1);
    }

    /// <summary>Rendering size rejects zero and negative values but permits NaN and positive infinity.</summary>
    /// <param name="size">The test rendering size.</param>
    /// <param name="valid">Whether construction is expected to succeed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(-1, false)]
    [Arguments(double.NaN, true)]
    [Arguments(double.PositiveInfinity, true)]
    public async Task RenderingSizeUsesCanonicalComparison(double size, bool valid)
    {
        Exception? exception = Capture(() => new TextCharacters("x", new TestProperties { RenderingSize = size }));
        await Assert.That(exception is null).IsEqualTo(valid);
        await Assert.That(exception is ArgumentOutOfRangeException).IsEqualTo(!valid);
    }

    /// <summary>Buffer reference construction occurs before property validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidBufferOffsetPrecedesNullProperties()
    {
        Exception? exception = Capture(static () => new TextCharacters("x", PairLength, 1, null!));
        await Assert.That(exception is ArgumentOutOfRangeException).IsTrue();
        await Assert.That(((ArgumentOutOfRangeException)exception!).ParamName).IsEqualTo("offsetToFirstChar");
    }

    /// <summary>Empty runs are rejected before null properties and report their parameter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LengthValidationPrecedesProperties()
    {
        Exception? exception = Capture(static () => new TextCharacters("x", 0, 0, null!));
        await Assert.That(exception is ArgumentOutOfRangeException).IsTrue();
        await Assert.That(((ArgumentOutOfRangeException)exception!).ParamName).IsEqualTo("length");
    }

    /// <summary>Typeface and culture are validated in order with their source property names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RequiredPropertiesAreValidatedInOrder()
    {
        Exception? typeface = Capture(static () => new TextCharacters("x", new TestProperties { Font = null!, Culture = null! }));
        Exception? culture = Capture(static () => new TextCharacters("x", new TestProperties { Culture = null! }));
        await Assert.That(((ArgumentNullException)typeface!).ParamName).IsEqualTo("textRunProperties.Typeface");
        await Assert.That(((ArgumentNullException)culture!).ParamName).IsEqualTo("textRunProperties.CultureInfo");
    }

    /// <summary>Public metadata retains the canonical open class and sealed getter overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicMetadataMatchesTextRunContract()
    {
        var properties = typeof(TextCharacters).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        await Assert.That(typeof(TextCharacters).IsSealed).IsFalse();
        await Assert.That(properties.Length).IsEqualTo(LongLength);
        await Assert.That(typeof(TextCharacters).GetProperty(nameof(TextCharacters.Length))!.GetMethod!.IsFinal).IsTrue();
    }

    /// <summary>Borrowed native buffers preserve their run data and validate before properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativePointerConstructorPreservesContract()
    {
        var valid = ProbeNative(nullPointer: false, empty: false);
        var missing = ProbeNative(nullPointer: true, empty: false);
        var empty = ProbeNative(nullPointer: false, empty: true);
        await Assert.That(valid.Length).IsEqualTo(PairLength);
        await Assert.That(valid.Stable).IsTrue();
        await Assert.That(valid.Failure is null).IsTrue();
        await Assert.That(((ArgumentNullException)missing.Failure!).ParamName).IsEqualTo("characterString");
        await Assert.That(((ArgumentOutOfRangeException)empty.Failure!).ParamName).IsEqualTo("length");
    }

    /// <summary>Reads the internal offset without adding a noncanonical public accessor.</summary>
    /// <param name="run">The run under test.</param>
    /// <returns>The retained offset.</returns>
    private static int ReadOffset(TextRun run) => (int)typeof(CharacterBufferReference)
        .GetProperty("OffsetToFirstChar", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(run.CharacterBufferReference)!;

    /// <summary>Finds the backing wrapper solely to verify no-copy ownership.</summary>
    /// <param name="run">The retained run.</param>
    /// <returns>The internal storage wrapper.</returns>
    private static object ReadBuffer(TextRun run) => typeof(CharacterBufferReference)
        .GetField("_charBuffer", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(run.CharacterBufferReference)!;

    /// <summary>Exercises pointers entirely within their borrowed stack lifetime.</summary>
    /// <param name="nullPointer">Whether to supply a null pointer.</param>
    /// <param name="empty">Whether to supply a zero length.</param>
    /// <returns>Only scalar results and the constructor failure.</returns>
    private static unsafe (int Length, bool Stable, Exception? Failure) ProbeNative(bool nullPointer, bool empty)
    {
        char* buffer = stackalloc char[PairLength];
        var pointer = nullPointer ? null : buffer;
        var length = empty ? 0 : PairLength;
        TestProperties properties = new();
        try
        {
            TextCharacters run = new(pointer, length, nullPointer || empty ? null! : properties);
            var first = run.CharacterBufferReference;
            var second = run.CharacterBufferReference;
            return (run.Length, first == second && ReferenceEquals(run.Properties, properties), null);
        }
        catch (Exception exception)
        {
            return (0, false, exception);
        }
    }

    /// <summary>Captures a synchronous constructor failure.</summary>
    /// <param name="construction">The constructor operation.</param>
    /// <returns>The captured exception or null.</returns>
    private static Exception? Capture(Func<TextCharacters> construction)
    {
        try
        {
            _ = construction();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Provides controllable character properties for contract checks.</summary>
    private sealed class TestProperties : TextRunProperties
    {
        /// <summary>The test font em size.</summary>
        private const double EmSize = 12;

        /// <summary>Gets the configured rendering size.</summary>
        public double RenderingSize { get; init; } = EmSize;

        /// <summary>Gets the configured hinting size.</summary>
        public double HintingSize { get; init; } = EmSize;

        /// <summary>Gets the configured typeface.</summary>
        public Typeface Font { get; init; } = new("Example");

        /// <summary>Gets the configured culture.</summary>
        public CultureInfo Culture { get; init; } = CultureInfo.InvariantCulture;

        /// <inheritdoc/>
        public override Typeface Typeface => Font;

        /// <inheritdoc/>
        public override double FontRenderingEmSize => RenderingSize;

        /// <inheritdoc/>
        public override double FontHintingEmSize => HintingSize;

        /// <inheritdoc/>
        public override TextDecorationCollection TextDecorations => new();

        /// <inheritdoc/>
        public override Brush ForegroundBrush => Brushes.Black;

        /// <inheritdoc/>
        public override Brush BackgroundBrush => Brushes.Transparent;

        /// <inheritdoc/>
        public override CultureInfo CultureInfo => Culture;

        /// <inheritdoc/>
        public override TextEffectCollection TextEffects => new();
    }
}
