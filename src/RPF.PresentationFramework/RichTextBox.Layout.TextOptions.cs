// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using MS.Internal.Text;

namespace System.Windows.Controls;

/// <content>Measures the runs of the document with their language, number substitution and metrics mode.</content>
public partial class RichTextBox
{
    /// <summary>Determines whether a property is one of the text options that the runs of the document are measured and drawn with.</summary>
    /// <param name="property">The property.</param>
    /// <returns>True when a change of the property changes the layout of the document.</returns>
    private static bool IsTextOptionProperty(DependencyProperty property) =>
        property == LanguageProperty
        || property == TextOptions.TextFormattingModeProperty
        || property.OwnerType == typeof(NumberSubstitution);

    /// <summary>Captures the text options of the document, which decide whether a retained layout can be used again.</summary>
    /// <param name="document">The document.</param>
    /// <param name="pixelsPerDip">The host's device scale.</param>
    /// <returns>The language, the number substitution and the display scale of the document.</returns>
    private static RichTextOptionsKey CaptureTextOptions(Documents.FlowDocument document, double pixelsPerDip) => new(
        document.Language.IetfLanguageTag,
        BitConverter.DoubleToInt64Bits(DynamicPropertyReader.GetDisplayPixelsPerDip(document, pixelsPerDip)),
        NumberSubstitution.GetCultureSource(document),
        NumberSubstitution.GetCultureOverride(document),
        NumberSubstitution.GetSubstitution(document));

    /// <summary>Gets the device scale the text of this text box is measured at in display mode.</summary>
    /// <returns>The pixels per device-independent unit of the display the text box is on.</returns>
    private double GetHostPixelsPerDip() => VisualTreeHelper.GetDpi(this).PixelsPerDip;

    /// <summary>Holds the text options of a document that its layout was made with.</summary>
    /// <param name="Language">The language tag.</param>
    /// <param name="PixelsPerDipBits">The bits of the display scale, or of zero in ideal mode.</param>
    /// <param name="CultureSource">The culture source of the number substitution.</param>
    /// <param name="CultureOverride">The culture override of the number substitution.</param>
    /// <param name="Substitution">The method of the number substitution.</param>
    private readonly record struct RichTextOptionsKey(
        string Language,
        long PixelsPerDipBits,
        NumberCultureSource CultureSource,
        Globalization.CultureInfo? CultureOverride,
        NumberSubstitutionMethod Substitution);

    /// <content>Reads the text options of the run a token belongs to.</content>
    private sealed partial class RichLayoutBuilder
    {
        /// <summary>Gets the text options of an element, which are read once for the consecutive tokens of the same run.</summary>
        /// <param name="element">The leaf element.</param>
        /// <returns>The language, number substitution and metrics mode of the element.</returns>
        private RunTextOptions OptionsFor(Documents.TextElement element)
        {
            if (!ReferenceEquals(element, _optionsElement))
            {
                _optionsElement = element;
                _options = new(element, _hostPixelsPerDip);
            }

            return _options;
        }

        /// <summary>Measures text or an embedded visual.</summary>
        /// <param name="text">The text element.</param>
        /// <param name="element">The document element.</param>
        /// <param name="face">The font face.</param>
        /// <param name="width">The available width.</param>
        /// <returns>The element size.</returns>
        private Size MeasureGlyph(string text, Documents.TextElement element, Typeface face, double width)
        {
            if (element is not Documents.InlineUIContainer { Child: { } child })
            {
                var options = OptionsFor(element);
                return options.Measure(text, options.ScriptFontSize(text, element.FontSize, face), face);
            }

            // The stand-in of a copy that is laid out again measures its element again, which its own measurement would not.
            if (child is Documents.FlowMeasureProxy standIn)
            {
                return standIn.MeasureInLine(new(width, double.PositiveInfinity));
            }

            child.Measure(new(width, double.PositiveInfinity));
            return child.DesiredSize;
        }
    }
}
