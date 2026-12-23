// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <content>Measures the common baseline of lines containing embedded inline visuals.</content>
public partial class RichTextBox
{
    /// <content>Shares the embedded visual baseline with text and list markers.</content>
    private sealed partial class RichLayoutBuilder
    {
        /// <summary>Whether the unpublished line contains a baseline-aligned embedded child.</summary>
        private bool _hasBaselineInline;

        /// <summary>Whether an explicit height constrains natural inline layout.</summary>
        private bool _hasExplicitLineHeight;

        /// <summary>Scaled font baseline for an inline child on a fixed-height line.</summary>
        private double _fixedInlineBaseline;

        /// <summary>Aligns an embedded child to its common line baseline.</summary>
        /// <param name="glyph">The embedded child glyph.</param>
        /// <param name="baseline">The common line baseline.</param>
        private static void AlignInlineChild(RichGlyph glyph, double baseline)
        {
            if (baseline >= 0 && glyph.Element is InlineUIContainer { BaselineAlignment: BaselineAlignment.Baseline, Child: { } child })
            {
                glyph.ShiftVertical(baseline - InlineChildHeight(child));
            }
        }

        /// <summary>Reads the child measured by a pagination stand-in or the live editor.</summary>
        /// <param name="child">The measured child.</param>
        /// <returns>The height of the measured visual.</returns>
        private static double InlineChildHeight(UIElement child) => child is FlowMeasureProxy proxy ? proxy.Target.DesiredSize.Height : child.DesiredSize.Height;

        /// <summary>Captures the first baseline-aligned visual on this line.</summary>
        /// <param name="element">The embedded element.</param>
        /// <param name="face">Its font for fixed-height baseline scaling.</param>
        private void TrackInlineBaseline(InlineUIContainer element, Typeface face)
        {
            if (_hasBaselineInline || element.BaselineAlignment != BaselineAlignment.Baseline || element.Child is null)
            {
                return;
            }

            _hasBaselineInline = true;
            if (_exactLineHeight)
            {
                var height = TextServices.MeasureFormatted("M", element.FontSize, face).Height;
                _fixedInlineBaseline = height > 0 ? TextServices.MeasureBaseline("M", element.FontSize, face) * (_lineHeight / height) : 0;
            }
        }

        /// <summary>Updates the active inline line metrics before publishing glyphs.</summary>
        /// <returns>The shared baseline, or minus one when no inline adjustment is required.</returns>
        private double PrepareInlineBaseline()
        {
            if (!_hasBaselineInline)
            {
                return -1;
            }

            _hasBaselineInline = false;
            var baseline = _exactLineHeight ? _fixedInlineBaseline : InlineObjectBaseline();
            if (baseline >= 0)
            {
                if (!_exactLineHeight)
                {
                    var natural = InlineObjectLineHeight(baseline);
                    _lineHeight = _hasExplicitLineHeight ? Math.Max(_baseLineHeight, natural) : natural;
                }

                if (_y == 0)
                {
                    FirstLineBaseline = baseline;
                }
            }

            return baseline;
        }

        /// <summary>Includes the descent of actual text without imposing a text strut on object-only lines.</summary>
        /// <param name="baseline">The common baseline.</param>
        /// <returns>The natural line height.</returns>
        private double InlineObjectLineHeight(double baseline)
        {
            var descent = 0D;
            for (var index = _chunkLineStart; index < _chunks.Count; index++)
            {
                var chunk = _chunks[index];
                descent = Math.Max(descent, TextServices.MeasureFormatted(chunk.Text, chunk.BaselineFontSize, chunk.Face).Height
                    - TextServices.MeasureBaseline(chunk.Text, chunk.BaselineFontSize, chunk.Face));
            }

            return baseline + descent;
        }

        /// <summary>Gets the common baseline when the active line contains a baseline-aligned embedded visual.</summary>
        /// <returns>The baseline, or minus one when the line has no such visual.</returns>
        private double InlineObjectBaseline()
        {
            var baseline = -1D;
            for (var index = _glyphLineStart; index < _glyphs.Count; index++)
            {
                if (_glyphs[index].Element is InlineUIContainer { BaselineAlignment: BaselineAlignment.Baseline, Child: { } child })
                {
                    baseline = Math.Max(baseline, InlineChildHeight(child));
                }
            }

            if (baseline < 0)
            {
                return baseline;
            }

            for (var index = _chunkLineStart; index < _chunks.Count; index++)
            {
                var chunk = _chunks[index];
                baseline = Math.Max(baseline, TextServices.MeasureBaseline(chunk.Text, chunk.BaselineFontSize, chunk.Face));
            }

            return baseline;
        }
    }
}
