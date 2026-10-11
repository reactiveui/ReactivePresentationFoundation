// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

#nullable disable annotations

/// <summary>Checks the data contracts of WPF text control runs.</summary>
public sealed class TextControlRunTests
{
    /// <summary>The number of characters used by the valid-run cases.</summary>
    private const int RunLength = 3;

    /// <summary>The number of abstract getters implemented by each control run.</summary>
    private const int GetterCount = 3;

    /// <summary>A valid line-ending run retains its count, optional properties, and empty buffer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LineEndingRetainsRunData()
    {
        TestProperties properties = new();
        TextEndOfLine run = new(RunLength, properties);
        await Assert.That(run.Length).IsEqualTo(RunLength);
        await Assert.That(run.Properties).IsSameReferenceAs(properties);
        await Assert.That(run.CharacterBufferReference).IsEqualTo(default(CharacterBufferReference));
    }

    /// <summary>Line-ending constructors accept null properties and preserve that null value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LineEndingAllowsNullProperties()
    {
        TextEndOfLine withoutProperties = new(RunLength);
        TextEndOfLine withNullProperties = new(RunLength, null);
        await Assert.That(withoutProperties.Properties).IsNull();
        await Assert.That(withNullProperties.Properties).IsNull();
    }

    /// <summary>Every control-run constructor rejects zero and negative character counts.</summary>
    /// <param name="length">The invalid character count.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    public async Task ConstructorsRejectNonPositiveLengths(int length)
    {
        await Assert.That(() => new TextEndOfLine(length)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => new TextEndOfLine(length, null)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => new TextEndOfParagraph(length)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => new TextEndOfParagraph(length, null)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => new TextEndOfSegment(length)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => new TextHidden(length)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Paragraph endings inherit line-ending getters without declaring additional properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParagraphEndingInheritsLineEndingSlots()
    {
        TestProperties properties = new();
        TextEndOfParagraph run = new(RunLength, properties);
        PropertyInfo[] declaredProperties = typeof(TextEndOfParagraph).GetProperties(
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        await Assert.That(typeof(TextEndOfParagraph).BaseType).IsEqualTo(typeof(TextEndOfLine));
        await Assert.That(run.Length).IsEqualTo(RunLength);
        await Assert.That(run.Properties).IsSameReferenceAs(properties);
        await Assert.That(declaredProperties.Length).IsEqualTo(0);
    }

    /// <summary>Segment and hidden runs expose their length, empty buffer, and absent properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SegmentAndHiddenRunsExposeControlData()
    {
        TextEndOfSegment segment = new(RunLength);
        TextHidden hidden = new(RunLength);
        await Assert.That(segment.Length).IsEqualTo(RunLength);
        await Assert.That(segment.Properties).IsNull();
        await Assert.That(segment.CharacterBufferReference).IsEqualTo(default(CharacterBufferReference));
        await Assert.That(hidden.Length).IsEqualTo(RunLength);
        await Assert.That(hidden.Properties).IsNull();
        await Assert.That(hidden.CharacterBufferReference).IsEqualTo(default(CharacterBufferReference));
    }

    /// <summary>Control-run getters are final overrides of the abstract text-run slots.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ControlRunGettersAreSealedOverrides()
    {
        foreach (var runType in new[] { typeof(TextEndOfLine), typeof(TextEndOfSegment), typeof(TextHidden) })
        {
            PropertyInfo[] properties = runType.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            await Assert.That(properties.Length).IsEqualTo(GetterCount);
            foreach (PropertyInfo property in properties)
            {
                await Assert.That(property.GetMethod!.IsFinal).IsTrue();
            }
        }
    }

    /// <summary>Line-ending validation rejects a missing typeface after validating the character count.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LineEndingValidatesTypefaceAfterLength()
    {
        NullTypefaceProperties properties = new();
        await Assert.That(() => new TextEndOfLine(0, properties)).Throws<ArgumentOutOfRangeException>();
        ArgumentNullException error = null;
        try
        {
            _ = new TextEndOfLine(RunLength, properties);
        }
        catch (ArgumentNullException exception)
        {
            error = exception;
        }

        await Assert.That(error?.ParamName).IsEqualTo("textRunProperties.Typeface");
    }

    /// <summary>Provides concrete values for required text-run properties.</summary>
    private class TestProperties : TextRunProperties
    {
        /// <summary>The test font's em size.</summary>
        private const double EmSize = 12;

        /// <inheritdoc/>
        public override Typeface Typeface { get; } = new("Example");

        /// <inheritdoc/>
        public override double FontRenderingEmSize => EmSize;

        /// <inheritdoc/>
        public override double FontHintingEmSize => EmSize;

        /// <inheritdoc/>
        public override TextDecorationCollection TextDecorations { get; } = new();

        /// <inheritdoc/>
        public override Brush ForegroundBrush => Brushes.Black;

        /// <inheritdoc/>
        public override Brush BackgroundBrush => Brushes.Transparent;

        /// <inheritdoc/>
        public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;

        /// <inheritdoc/>
        public override TextEffectCollection TextEffects { get; } = new();
    }

    /// <summary>Provides a missing typeface to test line-ending argument validation.</summary>
    private sealed class NullTypefaceProperties : TestProperties
    {
        /// <inheritdoc/>
        public override Typeface Typeface => null;
    }
}
