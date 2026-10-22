// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks collapsing-property carrier metadata and constructor behavior.</summary>
public sealed class TextCollapsingPropertiesTests
{
    /// <summary>The canonical single-character ellipsis symbol.</summary>
    private const string Ellipsis = "\u2026";

    /// <summary>The canonical formatting argument name.</summary>
    private const string PropertiesParameter = "textRunProperties";

    /// <summary>A width that distinguishes retained values from defaults.</summary>
    private const double SampleWidth = 17.25;

    /// <summary>A negative width retained without validation.</summary>
    private const double NegativeWidth = -1.5;

    /// <summary>The symbol's expected character count.</summary>
    private const int SymbolLength = 1;

    /// <summary>Both ellipsis types retain their width, style, and formatted symbol.</summary>
    /// <param name="wordMode">Whether to construct word-level collapsing properties.</param>
    /// <param name="expectedStyle">The expected collapsing style.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, TextCollapsingStyle.TrailingCharacter)]
    [Arguments(true, TextCollapsingStyle.TrailingWord)]
    public async Task EllipsisPropertiesRetainCanonicalData(bool wordMode, TextCollapsingStyle expectedStyle)
    {
        TestProperties properties = new();
        TextCollapsingProperties collapsing = Create(wordMode, SampleWidth, properties);
        TextRun symbol = collapsing.Symbol;
        await Assert.That(collapsing.Width).IsEqualTo(SampleWidth);
        await Assert.That(collapsing.Style).IsEqualTo(expectedStyle);
        await Assert.That(symbol).IsTypeOf<TextCharacters>();
        await Assert.That(symbol.Length).IsEqualTo(SymbolLength);
        await Assert.That(symbol.Properties).IsSameReferenceAs(properties);
        await Assert.That(ReadSymbol((TextCharacters)symbol)).IsEqualTo(Ellipsis);
    }

    /// <summary>Width retains arbitrary doubles because the constructor directly stores them.</summary>
    /// <param name="width">The unnormalized requested width.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(NegativeWidth)]
    [Arguments(0)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    public async Task WidthHasNoAdditionalValidation(double width)
    {
        TextTrailingCharacterEllipsis collapsing = new(width, new TestProperties());
        await Assert.That(BitConverter.DoubleToInt64Bits(collapsing.Width))
            .IsEqualTo(BitConverter.DoubleToInt64Bits(width));
    }

    /// <summary>Required symbol formatting is validated by the retained TextCharacters constructor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullPropertiesUsesTextCharactersValidation()
    {
        Exception? exception = Capture(static () => new TextTrailingWordEllipsis(SampleWidth, null!));
        await Assert.That(exception).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)exception!).ParamName).IsEqualTo(PropertiesParameter);
    }

    /// <summary>Public metadata matches the abstract base and sealed overrides in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicTypeFlagsAndOverrideSlotsMatchContract()
    {
        Type baseType = typeof(TextCollapsingProperties);
        Type characterType = typeof(TextTrailingCharacterEllipsis);
        Type wordType = typeof(TextTrailingWordEllipsis);
        await Assert.That(baseType.IsAbstract).IsTrue();
        await Assert.That(baseType.IsSealed).IsFalse();
        await Assert.That(characterType.IsSealed).IsFalse();
        await Assert.That(wordType.IsSealed).IsFalse();
        await Assert.That(typeof(TextCollapsingStyle).IsEnum).IsTrue();
        await Assert.That(Enum.GetUnderlyingType(typeof(TextCollapsingStyle))).IsEqualTo(typeof(int));
        await Assert.That((int)Enum.Parse<TextCollapsingStyle>("TrailingCharacter")).IsEqualTo(0);
        await Assert.That((int)Enum.Parse<TextCollapsingStyle>("TrailingWord")).IsEqualTo(1);
        await Assert.That(GetConstructor(characterType).GetParameters()[0].Name).IsEqualTo("width");
        await Assert.That(GetConstructor(characterType).GetParameters()[1].Name).IsEqualTo(PropertiesParameter);
        await Assert.That(GetConstructor(wordType).GetParameters()[0].Name).IsEqualTo("width");
        await Assert.That(GetConstructor(wordType).GetParameters()[1].Name).IsEqualTo(PropertiesParameter);
        await Assert.That(GetOverride(characterType, nameof(TextCollapsingProperties.Width)).IsFinal).IsTrue();
        await Assert.That(GetOverride(characterType, nameof(TextCollapsingProperties.Symbol)).IsFinal).IsTrue();
        await Assert.That(GetOverride(characterType, nameof(TextCollapsingProperties.Style)).IsFinal).IsTrue();
        await Assert.That(GetOverride(wordType, nameof(TextCollapsingProperties.Width)).IsFinal).IsTrue();
        await Assert.That(GetOverride(wordType, nameof(TextCollapsingProperties.Symbol)).IsFinal).IsTrue();
        await Assert.That(GetOverride(wordType, nameof(TextCollapsingProperties.Style)).IsFinal).IsTrue();
    }

    /// <summary>Constructs the matching public ellipsis implementation.</summary>
    /// <param name="wordMode">Whether word-level collapse is requested.</param>
    /// <param name="width">The collapse width.</param>
    /// <param name="properties">The symbol's formatting properties.</param>
    /// <returns>The corresponding public collapsing properties.</returns>
    private static TextCollapsingProperties Create(bool wordMode, double width, TextRunProperties properties) =>
        wordMode ? new TextTrailingWordEllipsis(width, properties) : new TextTrailingCharacterEllipsis(width, properties);

    /// <summary>Reads the retained immutable symbol string through private buffer metadata.</summary>
    /// <param name="symbol">The ellipsis character run.</param>
    /// <returns>The retained string content.</returns>
    private static string ReadSymbol(TextCharacters symbol)
    {
        CharacterBufferReference reference = symbol.CharacterBufferReference;
        object buffer = typeof(CharacterBufferReference).GetProperty("CharacterBuffer", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(reference)!;
        return (string)buffer.GetType().GetField("_string", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(buffer)!;
    }

    /// <summary>Finds the public two-argument ellipsis constructor.</summary>
    /// <param name="type">The concrete ellipsis type.</param>
    /// <returns>The public constructor.</returns>
    private static ConstructorInfo GetConstructor(Type type) =>
        type.GetConstructor([typeof(double), typeof(TextRunProperties)])!;

    /// <summary>Finds a sealed override declared by the concrete ellipsis class.</summary>
    /// <param name="type">The concrete ellipsis type.</param>
    /// <param name="name">The inherited property name.</param>
    /// <returns>The public getter method.</returns>
    private static MethodInfo GetOverride(Type type, string name) =>
        type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!.GetMethod!;

    /// <summary>Captures synchronous constructor validation.</summary>
    /// <param name="construction">The constructor operation.</param>
    /// <returns>The captured exception, or null.</returns>
    private static Exception? Capture(Func<TextTrailingWordEllipsis> construction)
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

    /// <summary>Provides valid symbol formatting properties.</summary>
    private sealed class TestProperties : TextRunProperties
    {
        /// <summary>The sample em size.</summary>
        private const double EmSize = 12;

        /// <inheritdoc />
        public override Typeface Typeface { get; } = new("Example");

        /// <inheritdoc />
        public override double FontRenderingEmSize => EmSize;

        /// <inheritdoc />
        public override double FontHintingEmSize => EmSize;

        /// <inheritdoc />
        public override TextDecorationCollection TextDecorations { get; } = new();

        /// <inheritdoc />
        public override Brush ForegroundBrush => Brushes.Black;

        /// <inheritdoc />
        public override Brush BackgroundBrush => Brushes.Transparent;

        /// <inheritdoc />
        public override System.Globalization.CultureInfo CultureInfo => System.Globalization.CultureInfo.InvariantCulture;

        /// <inheritdoc />
        public override TextEffectCollection TextEffects { get; } = new();
    }
}
