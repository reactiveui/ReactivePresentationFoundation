// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Text;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace System.Windows.Documents;

/// <summary>Reads and writes bounded RTF flow fragments.</summary>
internal static partial class RichRtfCodec
{
    /// <summary>Converts parsed RTF destinations into a flow document.</summary>
    private sealed partial class Reader
    {
        /// <summary>The byte length of a bitmap file header.</summary>
        private const int BitmapFileHeaderLength = 14;

        /// <summary>The byte length of the smallest device-independent bitmap header.</summary>
        private const int DibHeaderMinimumLength = 40;

        /// <summary>The byte offset of the width in a device-independent bitmap header.</summary>
        private const int DibWidthOffset = 4;

        /// <summary>The byte offset of the height in a device-independent bitmap header.</summary>
        private const int DibHeightOffset = 8;

        /// <summary>The byte offset of the bit count in a device-independent bitmap header.</summary>
        private const int DibBitCountOffset = 14;

        /// <summary>The byte offset of the compression in a device-independent bitmap header.</summary>
        private const int DibCompressionOffset = 16;

        /// <summary>The byte offset of the palette size in a device-independent bitmap header.</summary>
        private const int DibColorsUsedOffset = 32;

        /// <summary>The compression value that appends three color masks.</summary>
        private const int DibBitfieldsCompression = 3;

        /// <summary>The byte length of the color masks that follow a bitfields header.</summary>
        private const int DibBitfieldsMasksLength = 12;

        /// <summary>The largest bit count that uses a palette.</summary>
        private const int DibMaximumPaletteBitCount = 8;

        /// <summary>The byte length of one palette entry.</summary>
        private const int DibPaletteEntryLength = 4;

        /// <summary>The byte offset of the pixel data offset in a bitmap file header.</summary>
        private const int BitmapFileHeaderOffsetField = 10;

        /// <summary>The byte offset of the file size in a bitmap file header.</summary>
        private const int BitmapFileHeaderSizeField = 2;

        /// <summary>The percentage denominator of picture scale controls.</summary>
        private const double PercentDenominator = 100;

        /// <summary>Converts a device-independent bitmap payload into a bitmap file.</summary>
        /// <param name="dib">The payload that starts with a bitmap information header.</param>
        /// <returns>The bitmap file bytes, or null when the header is not recognized.</returns>
        private static byte[]? CreateBitmapFile(byte[] dib)
        {
            if (dib.Length < DibHeaderMinimumLength || BinaryPrimitives.ReadInt32LittleEndian(dib) < DibHeaderMinimumLength)
            {
                return null;
            }

            var headerLength = BinaryPrimitives.ReadInt32LittleEndian(dib);
            var bitCount = BinaryPrimitives.ReadInt16LittleEndian(dib.AsSpan(DibBitCountOffset));
            var colors = BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(DibColorsUsedOffset));
            if (colors == 0 && bitCount is > 0 and <= DibMaximumPaletteBitCount)
            {
                colors = 1 << bitCount;
            }

            var masks = headerLength == DibHeaderMinimumLength && BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(DibCompressionOffset)) == DibBitfieldsCompression
                ? DibBitfieldsMasksLength
                : 0;
            var offset = BitmapFileHeaderLength + headerLength + masks + (Math.Max(colors, 0) * DibPaletteEntryLength);
            var file = new byte[dib.Length + BitmapFileHeaderLength];
            file[0] = (byte)'B';
            file[1] = (byte)'M';
            BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(BitmapFileHeaderSizeField), file.Length);
            BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(BitmapFileHeaderOffsetField), offset);
            dib.CopyTo(file, BitmapFileHeaderLength);
            return file;
        }

        /// <summary>Reads the plain family name of a font table entry, skipping nested destinations.</summary>
        /// <param name="font">The font entry group.</param>
        /// <returns>The family name.</returns>
        private static string FontName(Group font)
        {
            var name = new StringBuilder();
            foreach (var item in font.Items)
            {
                if (item is string text)
                {
                    _ = name.Append(DecodeText(text));
                }
            }

            return name.ToString().Trim().TrimEnd(';').Trim();
        }

        /// <summary>Applies character-level controls that change visibility and baseline.</summary>
        /// <param name="control">The parsed control word.</param>
        /// <param name="state">The current group formatting.</param>
        /// <returns>Whether this control was handled.</returns>
        private static bool ApplyScript(Control control, State state)
        {
            if (control.Name == "sub")
            {
                state.Baseline = BaselineAlignment.Subscript;
                return true;
            }

            if (control.Name == "super")
            {
                state.Baseline = BaselineAlignment.Superscript;
                return true;
            }

            if (control.Name == "nosupersub")
            {
                state.Baseline = BaselineAlignment.Baseline;
                return true;
            }

            if (control.Name != "v")
            {
                return false;
            }

            state.Hidden = (control.Value ?? 1) != 0;
            return true;
        }

        /// <summary>Applies positive display dimensions and scale percentages from picture controls.</summary>
        /// <param name="group">The picture destination.</param>
        /// <param name="image">The newly created image.</param>
        private static void ScalePicture(Group group, Image image)
        {
            image.Width = ScaleLength(group, "picscalex", image.Width);
            image.Height = ScaleLength(group, "picscaley", image.Height);
        }

        /// <summary>Scales a length by the percentage of a picture scale control.</summary>
        /// <param name="group">The picture destination.</param>
        /// <param name="name">The scale control word.</param>
        /// <param name="length">The length before scaling.</param>
        /// <returns>The scaled length, or the length when no scale applies.</returns>
        private static double ScaleLength(Group group, string name, double length)
        {
            var percent = FindControl(group, name)?.Value ?? 0;
            return percent > 0 && !double.IsNaN(length) ? length * percent / PercentDenominator : length;
        }

        /// <summary>Stores a paragraph property control in the formatting state.</summary>
        /// <param name="name">The control word.</param>
        /// <param name="value">The control parameter.</param>
        /// <param name="state">The current group formatting.</param>
        /// <returns>Whether the control word is a paragraph property.</returns>
        private static bool SetParagraphValue(string name, int value, State state)
        {
            if (name == "li")
            {
                state.LeftIndent = value;
                return true;
            }

            if (name == "ri")
            {
                state.RightIndent = value;
                return true;
            }

            if (name == "fi")
            {
                state.FirstIndent = value;
                return true;
            }

            if (name == "sb")
            {
                state.SpaceBefore = value;
                return true;
            }

            if (name == "sa")
            {
                state.SpaceAfter = value;
                return true;
            }

            if (name == "rtlpar")
            {
                state.RightToLeft = true;
                return true;
            }

            if (name != "ltrpar")
            {
                return false;
            }

            state.RightToLeft = false;
            return true;
        }

        /// <summary>Copies indentation, spacing and direction to a paragraph.</summary>
        /// <param name="paragraph">The paragraph.</param>
        /// <param name="state">The current group formatting.</param>
        private static void ApplyParagraphFormat(Paragraph paragraph, State state)
        {
            if (state.ListOverride >= 0 || state.OldMarker is not null)
            {
                return;
            }

            if (state.LeftIndent != 0 || state.RightIndent != 0 || state.SpaceBefore != 0 || state.SpaceAfter != 0)
            {
                paragraph.Margin = new(state.LeftIndent / TwipsPerDip, state.SpaceBefore / TwipsPerDip, state.RightIndent / TwipsPerDip, state.SpaceAfter / TwipsPerDip);
            }

            if (state.FirstIndent != 0)
            {
                paragraph.TextIndent = state.FirstIndent / TwipsPerDip;
            }

            paragraph.FlowDirection = state.RightToLeft ? FlowDirection.RightToLeft : paragraph.FlowDirection;
        }

        /// <summary>Resets the paragraph properties at a paragraph default control.</summary>
        /// <param name="state">The current group formatting.</param>
        private static void ResetParagraph(State state)
        {
            state.Alignment = TextAlignment.Left;
            state.Itap = 0;
            state.ListOverride = -1;
            state.ListLevel = 0;
            state.OldMarker = null;
            state.OldStart = 1;
            state.LeftIndent = 0;
            state.RightIndent = 0;
            state.FirstIndent = 0;
            state.SpaceBefore = 0;
            state.SpaceAfter = 0;
            state.RightToLeft = false;
        }

        /// <summary>Decodes one byte with a stateful decoder or the Windows-1252 table.</summary>
        /// <param name="decoder">The decoder, or null for Windows-1252.</param>
        /// <param name="value">The byte value.</param>
        /// <returns>The characters the byte completes.</returns>
        private static string DecodeByteWith(Decoder? decoder, int value)
        {
            if (decoder is null)
            {
                return DecodeByte(value).ToString();
            }

            Span<byte> bytes = [(byte)value];
            Span<char> chars = stackalloc char[ParagraphBreakLength];
            var count = decoder.GetChars(bytes, chars, false);
            return new(chars[..count]);
        }

        /// <summary>Decodes the bitmap of a picture destination.</summary>
        /// <param name="group">The picture destination.</param>
        /// <returns>The bitmap, or null when the format has no decoder.</returns>
        private static BitmapSource? ReadPictureBitmap(Group group)
        {
            if (FindControl(group, "pngblip") is not null)
            {
                return RichImageCodec.ReadPng(ReadPictureBytes(group));
            }

            if (FindControl(group, "jpegblip") is not null)
            {
                return ReadJpeg(ReadPictureBytes(group));
            }

            if (FindControl(group, "dibitmap") is null)
            {
                return null;
            }

            var dib = ReadPictureBytes(group);
            var file = CreateBitmapFile(dib) ?? throw new FormatException("The RTF bitmap header is invalid.");
            var width = BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(DibWidthOffset));
            var height = Math.Abs(BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(DibHeightOffset)));
            if (width <= 0 || height <= 0 || width > MaximumImageDimension || height > MaximumImageDimension || (long)width * height > MaximumImagePixels)
            {
                throw new FormatException("The RTF bitmap dimensions exceed the limit.");
            }

            return RPF.Presentation.BitmapSourceHost.CreateEncoded(file, width, height);
        }

        /// <summary>Applies paragraph spacing, indentation and direction controls.</summary>
        /// <param name="control">The parsed control word.</param>
        /// <param name="state">The current group formatting.</param>
        /// <returns>Whether this control was handled.</returns>
        private bool ApplyParagraphFormatting(Control control, State state)
        {
            if (ApplyScript(control, state))
            {
                return true;
            }

            var value = control.Value ?? 0;
            if (!SetParagraphValue(control.Name, value, state))
            {
                return false;
            }

            if (_paragraph is null)
            {
                return true;
            }

            ApplyParagraphFormat(_paragraph, state);
            return true;
        }

        /// <summary>Finds the code page that decodes bytes written with the current font.</summary>
        /// <param name="state">The current formatting.</param>
        /// <returns>The Windows code page.</returns>
        private int CodePageOf(State state) => _fontCodePages.TryGetValue(state.Font, out var codePage) ? codePage : _ansiCodePage;

        /// <summary>Gets the stateful decoder of the active code page.</summary>
        /// <param name="state">The current formatting.</param>
        /// <returns>The decoder, or null when the Windows-1252 table applies.</returns>
        private Decoder? DecoderFor(State state)
        {
            var codePage = CodePageOf(state);
            if (codePage == Windows1252CodePage)
            {
                return null;
            }

            if (_decoder is not null && _decoderCodePage == codePage)
            {
                return _decoder;
            }

            _decoderCodePage = codePage;
            _decoder = RtfCodePages.GetEncoding(codePage)?.GetDecoder();
            return _decoder;
        }

        /// <summary>Decodes one escaped byte and appends the characters it completes.</summary>
        /// <param name="value">The byte value.</param>
        /// <param name="state">The current formatting.</param>
        /// <param name="link">The enclosing hyperlink.</param>
        private void AddByte(int value, State state, Hyperlink? link)
        {
            if (_fallback > 0)
            {
                _fallback--;
                return;
            }

            AddText(DecodeByteWith(DecoderFor(state), value), state, link, false);
        }

        /// <summary>Decodes raw text bytes and appends them after consuming Unicode fallback characters.</summary>
        /// <param name="text">The byte-valued characters.</param>
        /// <param name="state">The current formatting.</param>
        /// <param name="link">The enclosing hyperlink.</param>
        private void AddRaw(string text, State state, Hyperlink? link)
        {
            if (_fallback > 0)
            {
                var skip = Math.Min(_fallback, text.Length);
                text = text[skip..];
                _fallback -= skip;
            }

            if (DecoderFor(state) is not { } decoder)
            {
                AddText(DecodeText(text), state, link, false);
                return;
            }

            var decoded = new StringBuilder(text.Length);
            foreach (var character in text)
            {
                _ = decoded.Append(DecodeByteWith(decoder, character));
            }

            AddText(decoded.ToString(), state, link, false);
        }

        /// <summary>Reads the picture of an embedded object and drops its native payload.</summary>
        /// <param name="group">The object destination.</param>
        /// <param name="state">The inherited formatting.</param>
        /// <param name="link">The enclosing hyperlink.</param>
        private void ReadObject(Group group, State state, Hyperlink? link)
        {
            if (FindGroup(group, "result") is not { } result)
            {
                return;
            }

            Visit(result, state.Copy(), link);
        }

        /// <summary>Appends a bounded image destination; formats without a decoder are dropped.</summary>
        /// <param name="group">The parsed group.</param>
        /// <param name="state">The inherited formatting.</param>
        /// <param name="link">The enclosing hyperlink.</param>
        private void ReadPicture(Group group, State state, Hyperlink? link)
        {
            if (ReadPictureBitmap(group) is not { } bitmap)
            {
                return;
            }

            var image = new Image
            {
                Source = bitmap
            };
            SetPictureDimensions(group, image);
            ScalePicture(group, image);
            (link?.Inlines ?? EnsureParagraph(state).Inlines).Add(new InlineUIContainer(image));
            _length++;
        }
    }
}
