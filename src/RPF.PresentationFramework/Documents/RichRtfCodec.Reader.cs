// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace System.Windows.Documents;

/// <summary>Reads and writes bounded RTF flow fragments.</summary>
internal static partial class RichRtfCodec
{
    /// <summary>Parses bounded RTF groups, escapes, and binary destinations.</summary>
    /// <param name = "source">The bounded RTF source text.</param>
    private sealed class Grammar(string source)
    {
        /// <summary>Limits nested groups before recursive parsing.</summary>
        private const int MaximumDepth = 128;

        /// <summary>Limits allocated grammar items.</summary>
        private const int MaximumTokens = 2_000_000;

        /// <summary>Tracks the next source character.</summary>
        private int _position;

        /// <summary>Counts allocated grammar items.</summary>
        private int _nodes;

        /// <summary>Parses one complete RTF document and rejects trailing content.</summary>
        /// <returns>The parsed group.</returns>
        internal Group Parse()
        {
            var result = ReadGroup(0);
            while (_position < source.Length && char.IsWhiteSpace(source[_position]))
            {
                _position++;
            }

            if (_position == source.Length)
            {
                return result;
            }

            throw new FormatException("RTF has trailing content.");
        }

        /// <summary>Counts an item before allocating it.</summary>
        private void CountToken()
        {
            _nodes++;
            if (_nodes <= MaximumTokens)
            {
                return;
            }

            throw new FormatException("The RTF exceeds the token limit.");
        }

        /// <summary>Copies a length-delimited binary payload without interpreting escapes.</summary>
        /// <param name = "items">The destination grammar items.</param>
        /// <param name = "number">The declared payload length.</param>
        private void ReadBinary(List<object> items, int? number)
        {
            if (number is null or < 0 || number > source.Length - _position)
            {
                throw new FormatException("Invalid RTF binary length.");
            }

            items.Add(Encoding.Latin1.GetBytes(source.Substring(_position, number.Value)));
            _position += number.Value;
        }

        /// <summary>Reads a symbolic, hexadecimal, or named escape.</summary>
        /// <param name = "items">The destination grammar items.</param>
        private void ReadControl(List<object> items)
        {
            if (_position == source.Length)
            {
                throw new FormatException("Incomplete RTF escape.");
            }

            var character = source[_position];
            _position++;
            if (character == '\'')
            {
                if (_position + HexEscapeDigits > source.Length || !byte.TryParse(source.AsSpan(_position, HexEscapeDigits), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value))
                {
                    throw new FormatException("Invalid RTF hexadecimal escape.");
                }

                _position += HexEscapeDigits;
                items.Add(new Control("byte", value));
                return;
            }

            if (!char.IsAsciiLetter(character))
            {
                items.Add(character is '\\' or '{' or '}' ? character.ToString() : new Control(character.ToString()));
                return;
            }

            ReadNamedControl(items);
        }

        /// <summary>Reads a nested group under the depth and token bounds.</summary>
        /// <param name = "depth">The current nesting depth.</param>
        /// <returns>The parsed group.</returns>
        private Group ReadGroup(int depth)
        {
            if (depth > MaximumDepth || _position >= source.Length || source[_position] != '{')
            {
                throw new FormatException("Invalid RTF group or nesting depth.");
            }

            _position++;
            var items = new List<object>();
            while (_position < source.Length)
            {
                var character = source[_position];
                _position++;
                if (character == '}')
                {
                    return new(items);
                }

                ReadItem(character, items, depth);
            }

            throw new FormatException("An RTF group was not closed.");
        }

        /// <summary>Reads a control word and its optional numeric parameter.</summary>
        /// <param name = "items">The destination grammar items.</param>
        private void ReadNamedControl(List<object> items)
        {
            var start = _position - 1;
            while (_position < source.Length && char.IsAsciiLetter(source[_position]))
            {
                _position++;
            }

            var name = source[start.._position];
            var number = ReadParameter();
            if (_position < source.Length && source[_position] == ' ')
            {
                _position++;
            }

            if (name == "bin")
            {
                ReadBinary(items, number);
            }
            else
            {
                items.Add(new Control(name, number));
            }
        }

        /// <summary>Reads the signed decimal parameter following a control word.</summary>
        /// <returns>The parameter, or null when absent.</returns>
        private int? ReadParameter()
        {
            var start = _position;
            if (_position < source.Length && source[_position] == '-')
            {
                _position++;
            }
            while (_position < source.Length && char.IsAsciiDigit(source[_position]))
            {
                _position++;
            }

            if (_position == start)
            {
                return null;
            }

            if (int.TryParse(source.AsSpan(start, _position - start), CultureInfo.InvariantCulture, out var value))
            {
                return value;
            }

            throw new FormatException("Invalid RTF control parameter.");
        }

        /// <summary>Reads a child group, escape, or contiguous text item.</summary>
        /// <param name = "character">The consumed leading character.</param>
        /// <param name = "items">The destination grammar items.</param>
        /// <param name = "depth">The current nesting depth.</param>
        private void ReadItem(char character, List<object> items, int depth)
        {
            if (character is '\r' or '\n')
            {
                return;
            }

            CountToken();
            if (character == '{')
            {
                _position--;
                items.Add(ReadGroup(depth + 1));
            }
            else if (character == '\\')
            {
                ReadControl(items);
            }
            else
            {
                items.Add(ReadText());
            }
        }

        /// <summary>Reads text until a delimiter or source newline.</summary>
        /// <returns>The contiguous text chunk.</returns>
        private string ReadText()
        {
            var start = _position - 1;
            while (_position < source.Length && source[_position] is not ('{' or '}' or '\\' or '\r' or '\n'))
            {
                _position++;
            }

            return source[start.._position];
        }
    }

    /// <summary>Stores formatting inherited by nested groups.</summary>
    private sealed class State
    {
        /// <summary>Gets or sets the current font identifier.</summary>
        internal int Font { get; set; }

        /// <summary>Gets or sets the font size in device-independent pixels.</summary>
        internal double Size { get; set; } = DefaultFontSize;

        /// <summary>Gets or sets whether bold is enabled.</summary>
        internal bool Bold { get; set; }

        /// <summary>Gets or sets whether italic is enabled.</summary>
        internal bool Italic { get; set; }

        /// <summary>Gets or sets whether underline is enabled.</summary>
        internal bool Underline { get; set; }

        /// <summary>Gets or sets whether strikethrough is enabled.</summary>
        internal bool Strike { get; set; }

        /// <summary>Gets or sets the foreground color-table index.</summary>
        internal int Foreground { get; set; }

        /// <summary>Gets or sets the background color-table index.</summary>
        internal int Background { get; set; }

        /// <summary>Gets or sets fallback characters following a Unicode escape.</summary>
        internal int UnicodeSkip { get; set; } = 1;

        /// <summary>Gets or sets the paragraph alignment.</summary>
        internal TextAlignment Alignment { get; set; }

        /// <summary>Gets or sets the table nesting depth of the current paragraph.</summary>
        internal int Itap { get; set; }

        /// <summary>Gets or sets the list override identifier, or a negative value outside lists.</summary>
        internal int ListOverride { get; set; } = -1;

        /// <summary>Gets or sets the list level of the current paragraph.</summary>
        internal int ListLevel { get; set; }

        /// <summary>Gets or sets the marker of an old-style paragraph numbering definition.</summary>
        internal TextMarkerStyle? OldMarker { get; set; }

        /// <summary>Gets or sets the first number of an old-style paragraph numbering definition.</summary>
        internal int OldStart { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether the text is hidden.</summary>
        internal bool Hidden { get; set; }

        /// <summary>Gets or sets the baseline alignment.</summary>
        internal BaselineAlignment Baseline { get; set; } = BaselineAlignment.Baseline;

        /// <summary>Gets or sets the left indent in twips.</summary>
        internal int LeftIndent { get; set; }

        /// <summary>Gets or sets the right indent in twips.</summary>
        internal int RightIndent { get; set; }

        /// <summary>Gets or sets the first-line indent in twips.</summary>
        internal int FirstIndent { get; set; }

        /// <summary>Gets or sets the space before the paragraph in twips.</summary>
        internal int SpaceBefore { get; set; }

        /// <summary>Gets or sets the space after the paragraph in twips.</summary>
        internal int SpaceAfter { get; set; }

        /// <summary>Gets or sets a value indicating whether the state belongs to a nested table properties group.</summary>
        internal bool InNestedProperties { get; set; }

        /// <summary>Gets or sets a value indicating whether the paragraph is right to left.</summary>
        internal bool RightToLeft { get; set; }

        /// <summary>Copies formatting for a nested group.</summary>
        /// <returns>A copy of the current formatting.</returns>
        internal State Copy() => (State)MemberwiseClone();
    }

    /// <summary>Converts parsed RTF destinations into a flow document.</summary>
    private sealed partial class Reader
    {
        /// <summary>Identifies passive hyperlink field instructions.</summary>
        private const string HyperlinkPrefix = "HYPERLINK ";

        /// <summary>Stores the document being constructed.</summary>
        private readonly FlowDocument _document = new();

        /// <summary>Stores the block collection view that receives top-level blocks.</summary>
        private readonly BlockCollection _root;

        /// <summary>Maps font identifiers to family names.</summary>
        private readonly Dictionary<int, string> _fonts = [];

        /// <summary>Maps font identifiers to the code page of their character set.</summary>
        private readonly Dictionary<int, int> _fontCodePages = [];

        /// <summary>Stores the color table including automatic-color entries.</summary>
        private readonly List<Color?> _colors = [];

        /// <summary>Identifies the code page declared by the document header.</summary>
        private int _ansiCodePage = Windows1252CodePage;

        /// <summary>Holds the stateful decoder of the active multi-byte code page.</summary>
        private Decoder? _decoder;

        /// <summary>Identifies the code page the cached decoder belongs to.</summary>
        private int _decoderCodePage;

        /// <summary>Tracks the paragraph currently receiving content.</summary>
        private Paragraph? _paragraph;

        /// <summary>Counts fallback characters still to skip.</summary>
        private int _fallback;

        /// <summary>Counts fragment UTF-16 units.</summary>
        private int _length;

        /// <summary>Initializes a new instance of the <see cref="Reader"/> class.</summary>
        internal Reader() => _root = _document.Blocks;

        /// <summary>Deserializes a bounded RTF fragment.</summary>
        /// <param name = "root">The root value.</param>
        /// <returns>The decoded flow fragment.</returns>
        internal FlowDocument Read(Group root)
        {
            Visit(root, new(), null);
            FlushTables(0);
            _document.FragmentLength = _length;
            return _document;
        }

        /// <summary>Collects destination text while decoding Unicode and byte escapes.</summary>
        /// <param name = "group">The parsed group.</param>
        /// <param name = "text">The text to process.</param>
        /// <param name = "skip">The skip value.</param>
        /// <param name = "count">The count value.</param>
        private static void AppendPlain(Group group, StringBuilder text, ref int skip, ref int count)
        {
            foreach (var item in group.Items)
            {
                if (item is Group child)
                {
                    var childCount = count;
                    AppendPlain(child, text, ref skip, ref childCount);
                }
                else if (item is string value)
                {
                    var skipped = Math.Min(skip, value.Length);
                    skip -= skipped;
                    _ = text.Append(DecodeText(value[skipped..]));
                }
                else if (item is Control { Name: "byte", Value: { } byteValue })
                {
                    if (skip > 0)
                    {
                        skip--;
                    }
                    else
                    {
                        _ = text.Append(DecodeByte(byteValue));
                    }
                }
                else if (item is Control { Name: "uc", Value: { } fallback })
                {
                    count = fallback;
                }
                else if (item is Control { Name: "u", Value: { } unicode })
                {
                    _ = text.Append((char)unchecked((ushort)unicode));
                    skip = count;
                }
            }
        }

        /// <summary>Decodes one Windows-1252 byte into Unicode.</summary>
        /// <param name = "value">The control parameter.</param>
        /// <returns>The decoded Unicode character.</returns>
        private static char DecodeByte(int value)
        {
            const string high = "\u20ac\u0081\u201a\u0192\u201e\u2026\u2020\u2021\u02c6\u2030\u0160\u2039\u0152\u008d\u017d\u008f"
                + "\u0090\u2018\u2019\u201c\u201d\u2022\u2013\u2014\u02dc\u2122\u0161\u203a\u0153\u009d\u017e\u0178";
            return value is >= Windows1252FirstSpecialByte and <= Windows1252LastSpecialByte ? high[value - Windows1252FirstSpecialByte] : (char)value;
        }

        /// <summary>Decodes text bytes from Windows-1252.</summary>
        /// <param name = "text">The byte-valued characters.</param>
        /// <returns>The Unicode text.</returns>
        private static string DecodeText(string text)
        {
            return string.Create(text.Length, text, static (result, source) =>
            {
                for (var index = 0; index < source.Length; index++)
                {
                    result[index] = DecodeByte(source[index]);
                }
            });
        }

        /// <summary>Finds the first nonspecial control identifying a destination.</summary>
        /// <param name = "group">The parsed group.</param>
        /// <returns>The decoded destination text.</returns>
        private static string Destination(Group group)
        {
            foreach (var item in group.Items)
            {
                if (item is Control { Name: not "*" } control)
                {
                    return control.Name;
                }
            }

            return string.Empty;
        }

        /// <summary>Finds a control in a group.</summary>
        /// <param name = "group">The containing group.</param>
        /// <param name = "name">The control name.</param>
        /// <returns>The matching control, or null.</returns>
        private static Control? FindControl(Group group, string name)
        {
            foreach (var item in group.Items)
            {
                if (item is Control control && control.Name == name)
                {
                    return control;
                }
            }

            return null;
        }

        /// <summary>Finds a nested group with the requested destination.</summary>
        /// <param name = "group">The parent group.</param>
        /// <param name = "name">The destination name.</param>
        /// <returns>The matching group, or null.</returns>
        private static Group? FindGroup(Group group, string name)
        {
            foreach (var item in group.Items)
            {
                if (item is Group child && Destination(child) == name)
                {
                    return child;
                }
            }

            return null;
        }

        /// <summary>Identifies JPEG start-of-frame markers.</summary>
        /// <param name = "marker">The marker byte.</param>
        /// <returns>Whether the marker contains dimensions.</returns>
        private static bool IsJpegFrame(byte marker) => marker is >= JpegFirstFrame and <= JpegLastFrame and not (JpegHuffmanTable or JpegExtension or JpegArithmeticTable);

        /// <summary>Decodes the text of a destination including nested groups.</summary>
        /// <param name = "group">The parsed group.</param>
        /// <returns>The decoded destination text.</returns>
        private static string Plain(Group group)
        {
            var text = new StringBuilder();
            var skip = 0;
            var count = 1;
            AppendPlain(group, text, ref skip, ref count);
            return text.ToString();
        }

        /// <summary>Reads a network-order unsigned word.</summary>
        /// <param name = "bytes">The image payload.</param>
        /// <param name = "position">The first byte offset.</param>
        /// <returns>The unsigned word.</returns>
        private static int ReadBigEndianWord(byte[] bytes, int position) => (bytes[position] << BitsPerByte) | bytes[position + 1];

        /// <summary>Reads the first quoted or space-delimited field argument.</summary>
        /// <param name = "value">The hyperlink arguments.</param>
        /// <returns>The navigation URI text.</returns>
        private static string ReadFieldUri(string value)
        {
            if (!value.StartsWith('"'))
            {
                var space = value.IndexOf(' ');
                return space < 0 ? value : value[..space];
            }

            var end = value.IndexOf('"', 1);
            if (end >= 1)
            {
                return value[1..end];
            }

            throw new FormatException("Unclosed hyperlink URI.");
        }

        /// <summary>Reads bounded dimensions from a JPEG frame header.</summary>
        /// <param name = "bytes">The encoded image bytes.</param>
        /// <returns>The bounded bitmap metadata.</returns>
        private static BitmapSource ReadJpeg(byte[] bytes)
        {
            if (bytes.Length < JpegMinimumSignatureLength || bytes[0] != JpegMarkerPrefix || bytes[1] != JpegStartOfImage)
            {
                throw new FormatException("Invalid JPEG signature.");
            }

            var position = JpegWordLength;
            while (position < bytes.Length)
            {
                var marker = ReadJpegMarker(bytes, ref position);
                if (marker is JpegEndOfImage or JpegStartOfScan)
                {
                    break;
                }

                if (IsStandaloneJpegMarker(marker))
                {
                    continue;
                }

                var length = ReadJpegSegmentLength(bytes, position);
                if (IsJpegFrame(marker))
                {
                    return ReadJpegFrame(bytes, position, length);
                }

                position += length;
            }

            throw new FormatException("The JPEG frame header is invalid.");
        }

        /// <summary>Identifies JPEG markers without a following length or payload.</summary>
        /// <param name = "marker">The marker identifier.</param>
        /// <returns>Whether the marker stands alone.</returns>
        private static bool IsStandaloneJpegMarker(byte marker) => marker is 1 or (>= JpegFirstRestart and <= JpegLastRestart);

        /// <summary>Validates dimensions in a JPEG frame header.</summary>
        /// <param name = "bytes">The complete image payload.</param>
        /// <param name = "position">The segment length offset.</param>
        /// <param name = "length">The declared segment length.</param>
        /// <returns>The bounded bitmap metadata.</returns>
        private static BitmapSource ReadJpegFrame(byte[] bytes, int position, int length)
        {
            if (length < JpegMinimumFrameLength)
            {
                throw new FormatException("The JPEG frame header is invalid.");
            }

            var height = ReadBigEndianWord(bytes, position + JpegHeightOffset);
            var width = ReadBigEndianWord(bytes, position + JpegWidthOffset);
            if (!(width <= 0 || height <= 0 || width > MaximumImageDimension || height > MaximumImageDimension || (long)width * height > MaximumImagePixels))
            {
                return RPF.Presentation.BitmapSourceHost.CreateEncoded(bytes, width, height);
            }

            throw new FormatException("The JPEG dimensions exceed the limit.");
        }

        /// <summary>Reads one binary image payload or concatenated hexadecimal text.</summary>
        /// <param name = "group">The picture destination.</param>
        /// <returns>The encoded image bytes.</returns>
        private static byte[] ReadPictureBytes(Group group)
        {
            byte[]? binary = null;
            var hex = new StringBuilder();
            foreach (var item in group.Items)
            {
                if (item is byte[] payload)
                {
                    if (binary is not null)
                    {
                        throw new FormatException("Multiple RTF image payloads are unsupported.");
                    }

                    binary = payload;
                }
                else if (item is string text)
                {
                    _ = hex.Append(text);
                }
            }

            try
            {
                return binary ?? Convert.FromHexString(hex.ToString().Replace(" ", string.Empty, StringComparison.Ordinal).Replace("\t", string.Empty, StringComparison.Ordinal));
            }
            catch (FormatException exception)
            {
                throw new FormatException("The RTF image data is invalid.", exception);
            }
        }

        /// <summary>Applies decoration controls.</summary>
        /// <param name = "control">The parsed control word.</param>
        /// <param name = "state">The current group formatting.</param>
        /// <returns>Whether this control was handled.</returns>
        private static bool ApplyDecoration(Control control, State state)
        {
            var value = control.Value ?? 1;
            if (control.Name is "b")
            {
                state.Bold = value != 0;
                return true;
            }

            if (control.Name is "i")
            {
                state.Italic = value != 0;
                return true;
            }

            if (control.Name is "ul")
            {
                state.Underline = value != 0;
                return true;
            }

            if (control.Name is "ulnone")
            {
                state.Underline = false;
                return true;
            }

            if (control.Name is not "strike")
            {
                return false;
            }

            state.Strike = value != 0;
            return true;
        }

        /// <summary>Resets character formatting.</summary>
        /// <param name = "control">The parsed control word.</param>
        /// <param name = "state">The current group formatting.</param>
        /// <returns>Whether this control was handled.</returns>
        private static bool ApplyReset(Control control, State state)
        {
            if (control.Name is not "plain")
            {
                return false;
            }

            state.Bold = false;
            state.Italic = false;
            state.Underline = false;
            state.Strike = false;
            state.Size = DefaultFontSize;
            state.Foreground = 0;
            state.Background = 0;
            state.Hidden = false;
            state.Baseline = BaselineAlignment.Baseline;
            return true;
        }

        /// <summary>Consumes one JPEG marker including prefix fill bytes.</summary>
        /// <param name = "bytes">The encoded image bytes.</param>
        /// <param name = "position">The current byte offset.</param>
        /// <returns>The marker identifier.</returns>
        private static byte ReadJpegMarker(byte[] bytes, ref int position)
        {
            if (bytes[position] != JpegMarkerPrefix)
            {
                throw new FormatException("Invalid JPEG marker.");
            }

            do
            {
                position++;
            }
            while (position < bytes.Length && bytes[position] == JpegMarkerPrefix);
            if (position >= bytes.Length)
            {
                throw new FormatException("Incomplete JPEG marker.");
            }

            var marker = bytes[position];
            position++;
            return marker;
        }

        /// <summary>Validates a JPEG segment length before accessing its contents.</summary>
        /// <param name = "bytes">The encoded image bytes.</param>
        /// <param name = "position">The segment length offset.</param>
        /// <returns>The bounded segment length.</returns>
        private static int ReadJpegSegmentLength(byte[] bytes, int position)
        {
            if (position + JpegWordLength > bytes.Length)
            {
                throw new FormatException("Incomplete JPEG segment.");
            }

            var length = ReadBigEndianWord(bytes, position);
            if (!(length < JpegWordLength || length > bytes.Length - position))
            {
                return length;
            }

            throw new FormatException("Invalid JPEG segment length.");
        }

        /// <summary>Builds enabled underline and strikethrough decorations.</summary>
        /// <param name = "state">The current formatting.</param>
        /// <returns>The text decorations.</returns>
        private static TextDecorationCollection Decorations(State state)
        {
            var decorations = new TextDecorationCollection();
            if (state.Underline)
            {
                decorations.Add(new TextDecoration { Location = TextDecorationLocation.Underline });
            }

            if (!state.Strike)
            {
                return decorations;
            }

            decorations.Add(new TextDecoration { Location = TextDecorationLocation.Strikethrough });
            return decorations;
        }

        /// <summary>Validates and assigns one color-table component.</summary>
        /// <param name = "control">The component control.</param>
        /// <param name = "red">The red component.</param>
        /// <param name = "green">The green component.</param>
        /// <param name = "blue">The blue component.</param>
        private static void ReadColorComponent(Control control, ref int red, ref int green, ref int blue)
        {
            if (control.Value is not (>= 0 and <= ByteMaximum))
            {
                throw new FormatException("Invalid RTF color.");
            }

            if (control.Name is "red")
            {
                red = control.Value.Value;
                return;
            }

            if (control.Name is "green")
            {
                green = control.Value.Value;
                return;
            }

            if (control.Name is not "blue")
            {
                return;
            }

            blue = control.Value.Value;
        }

        /// <summary>Applies positive display dimensions from picture controls.</summary>
        /// <param name = "group">The picture destination.</param>
        /// <param name = "image">The newly created image.</param>
        private static void SetPictureDimensions(Group group, Image image)
        {
            foreach (var item in group.Items)
            {
                if (item is Control { Name: "picwgoal" or "pichgoal" } control)
                {
                    if (control.Value is not > 0)
                    {
                        throw new FormatException("The RTF image dimensions are invalid.");
                    }

                    if (control.Name == "picwgoal")
                    {
                        image.Width = control.Value.Value / TwipsPerDip;
                    }
                    else
                    {
                        image.Height = control.Value.Value / TwipsPerDip;
                    }
                }
            }
        }

        /// <summary>Identifies destinations omitted from the visible flow fragment.</summary>
        /// <param name = "destination">The destination name.</param>
        /// <returns>Whether the destination is metadata or an alternate image.</returns>
        private static bool IsMetadataDestination(string destination)
        {
            return destination is "stylesheet" or "info" or "generator" or "header" or "footer" or "nonshppict";
        }

        /// <summary>Applies foreground and background color controls.</summary>
        /// <param name = "control">The parsed control word.</param>
        /// <param name = "state">The current group formatting.</param>
        /// <returns>Whether this control was handled.</returns>
        private static bool ApplyColorAndUnicode(Control control, State state)
        {
            var value = control.Value ?? 1;
            if (control.Name is "cf")
            {
                state.Foreground = value;
                return true;
            }

            if (control.Name is not ("highlight" or "cb"))
            {
                return false;
            }

            state.Background = value;
            return true;
        }

        /// <summary>Applies font controls.</summary>
        /// <param name = "control">The parsed control word.</param>
        /// <param name = "state">The current group formatting.</param>
        /// <returns>Whether this control was handled.</returns>
        private bool ApplyFont(Control control, State state)
        {
            var value = control.Value ?? 1;
            if (control.Name is "ansicpg")
            {
                _ansiCodePage = value;
                return true;
            }

            if (RtfCodePages.TryGetHeaderCodePage(control.Name, out var headerCodePage))
            {
                _ansiCodePage = headerCodePage;
                return true;
            }

            if (control.Name is "f" or "deff")
            {
                state.Font = value;
                return true;
            }

            if (control.Name is not "fs")
            {
                return false;
            }

            if (value <= 0)
            {
                throw new FormatException("Invalid RTF font size.");
            }

            state.Size = value / HalfPointsPerDip;
            return true;
        }

        /// <summary>Appends styled text after consuming Unicode fallback characters.</summary>
        /// <param name = "text">The text to process.</param>
        /// <param name = "state">The current group formatting.</param>
        /// <param name = "link">The enclosing hyperlink.</param>
        /// <param name = "fallback">The fallback value.</param>
        private void AddText(string text, State state, Hyperlink? link, bool fallback)
        {
            if (state.Hidden)
            {
                return;
            }

            if (fallback && _fallback > 0)
            {
                var skip = Math.Min(_fallback, text.Length);
                text = text[skip..];
                _fallback -= skip;
            }

            if (text.Length == 0)
            {
                return;
            }

            var run = new Run(text)
            {
                FontFamily = new(_fonts.GetValueOrDefault(state.Font, "Segoe UI")),
                FontSize = state.Size,
                FontWeight = state.Bold ? FontWeights.Bold : FontWeights.Normal,
                FontStyle = state.Italic ? FontStyles.Italic : FontStyles.Normal,
            };
            if (state.Baseline != BaselineAlignment.Baseline)
            {
                run.BaselineAlignment = state.Baseline;
            }

            ConfigureRun(run, state);
            run.SetValue(TextElement.TextDecorationsProperty, Decorations(state));
            (link?.Inlines ?? EnsureParagraph(state).Inlines).Add(run);
            _length += text.Length;
        }

        /// <summary>Applies referenced foreground and background colors.</summary>
        /// <param name = "run">The newly constructed text run.</param>
        /// <param name = "state">The current formatting.</param>
        private void ConfigureRun(Run run, State state)
        {
            if (state.Foreground >= 0 && state.Foreground < _colors.Count && _colors[state.Foreground] is not null)
            {
                run.Foreground = BrushAt(state.Foreground);
            }

            if (state.Background == 0)
            {
                return;
            }

            run.Background = BrushAt(state.Background);
        }

        /// <summary>Applies recognized controls to formatting and content.</summary>
        /// <param name = "control">The control value.</param>
        /// <param name = "state">The current group formatting.</param>
        /// <param name = "link">The enclosing hyperlink.</param>
        private void Apply(Control control, State state, Hyperlink? link)
        {
            if (ApplyFont(control, state) || ApplyDecoration(control, state) || ApplyColorAndUnicode(control, state) || ApplyUnicode(control, state, link))
            {
                return;
            }

            if (ApplySpacingSymbol(control, state, link) || ApplyPunctuation(control, state, link) || ApplyParagraph(control, state))
            {
                return;
            }

            if (ApplyParagraphFormatting(control, state) || ApplyStructure(control, state))
            {
                return;
            }

            _ = ApplyReset(control, state);
        }

        /// <summary>Applies paragraph controls.</summary>
        /// <param name = "control">The parsed control word.</param>
        /// <param name = "state">The current group formatting.</param>
        /// <returns>Whether this control was handled.</returns>
        private bool ApplyParagraph(Control control, State state)
        {
            if (control.Name is "line")
            {
                EnsureParagraph(state).Inlines.Add(new LineBreak());
                _length += ParagraphBreakLength;
                return true;
            }

            if (control.Name is "par")
            {
                _ = EnsureParagraph(state);
                _paragraph = null;
                _length += ParagraphBreakLength;
                return true;
            }

            if (control.Name is "pard")
            {
                ResetParagraph(state);
                SetAlignment(state);
                return true;
            }

            if (control.Name is "ql")
            {
                state.Alignment = TextAlignment.Left;
                SetAlignment(state);
                return true;
            }

            if (control.Name is "qr")
            {
                state.Alignment = TextAlignment.Right;
                SetAlignment(state);
                return true;
            }

            if (control.Name is "qc")
            {
                state.Alignment = TextAlignment.Center;
                SetAlignment(state);
                return true;
            }

            if (control.Name is not "qj")
            {
                return false;
            }

            state.Alignment = TextAlignment.Justify;
            SetAlignment(state);
            return true;
        }

        /// <summary>Applies punctuation controls.</summary>
        /// <param name = "control">The parsed control word.</param>
        /// <param name = "state">The current group formatting.</param>
        /// <param name = "link">The enclosing hyperlink, when present.</param>
        /// <returns>Whether this control was handled.</returns>
        private bool ApplyPunctuation(Control control, State state, Hyperlink? link)
        {
            if (control.Name is "bullet")
            {
                AddText("\u2022", state, link, true);
                return true;
            }

            if (control.Name is "lquote")
            {
                AddText("\u2018", state, link, true);
                return true;
            }

            if (control.Name is "rquote")
            {
                AddText("\u2019", state, link, true);
                return true;
            }

            if (control.Name is "ldblquote")
            {
                AddText("\u201c", state, link, true);
                return true;
            }

            if (control.Name is not "rdblquote")
            {
                return false;
            }

            AddText("\u201d", state, link, true);
            return true;
        }

        /// <summary>Applies spacing and dash symbols.</summary>
        /// <param name = "control">The parsed control word.</param>
        /// <param name = "state">The current group formatting.</param>
        /// <param name = "link">The enclosing hyperlink, when present.</param>
        /// <returns>Whether this control was handled.</returns>
        private bool ApplySpacingSymbol(Control control, State state, Hyperlink? link)
        {
            if (control.Name is "~")
            {
                AddText("\u00a0", state, link, true);
                return true;
            }

            if (control.Name is "_")
            {
                AddText("\u2011", state, link, true);
                return true;
            }

            if (control.Name is "-")
            {
                AddText("\u00ad", state, link, true);
                return true;
            }

            if (control.Name is "tab")
            {
                AddText("\t", state, link, true);
                return true;
            }

            if (control.Name is "emdash")
            {
                AddText("\u2014", state, link, true);
                return true;
            }

            if (control.Name is not "endash")
            {
                return false;
            }

            AddText("\u2013", state, link, true);
            return true;
        }

        /// <summary>Resolves a color-table entry and rejects invalid references.</summary>
        /// <param name = "index">The index value.</param>
        /// <returns>The resolved solid color brush.</returns>
        private SolidColorBrush BrushAt(int index)
        {
            if (!(index < 0 || index >= _colors.Count || _colors[index] is not { } color))
            {
                return new(color);
            }

            throw new FormatException("Invalid RTF color reference.");
        }

        /// <summary>Creates the current paragraph when needed.</summary>
        /// <param name = "state">The current group formatting.</param>
        /// <returns>The parsed value.</returns>
        private Paragraph EnsureParagraph(State state)
        {
            if (_paragraph is not null)
            {
                return _paragraph;
            }

            var paragraph = new Paragraph
            {
                TextAlignment = state.Alignment
            };
            PlaceParagraph(paragraph, state);
            _paragraph = paragraph;
            ApplyParagraphFormat(paragraph, state);
            return paragraph;
        }

        /// <summary>Reads color components and automatic-color entries.</summary>
        /// <param name = "group">The parsed group.</param>
        private void ReadColors(Group group)
        {
            var red = 0;
            var green = 0;
            var blue = 0;
            var specified = false;
            foreach (var item in group.Items)
            {
                if (item is Control { Name: "red" or "green" or "blue" } control)
                {
                    specified = true;
                    ReadColorComponent(control, ref red, ref green, ref blue);
                }
                else if (item is string text)
                {
                    ReadColorText(text, ref red, ref green, ref blue, ref specified);
                }
            }
        }

        /// <summary>Commits color-table entries at semicolon separators.</summary>
        /// <param name = "text">The color-table text chunk.</param>
        /// <param name = "red">The accumulated red component.</param>
        /// <param name = "green">The accumulated green component.</param>
        /// <param name = "blue">The accumulated blue component.</param>
        /// <param name = "specified">Whether any component was specified.</param>
        private void ReadColorText(string text, ref int red, ref int green, ref int blue, ref bool specified)
        {
            foreach (var character in text)
            {
                if (character != ';')
                {
                    continue;
                }

                _colors.Add(specified ? Color.FromRgb((byte)red, (byte)green, (byte)blue) : null);
                red = 0;
                green = 0;
                blue = 0;
                specified = false;
            }
        }

        /// <summary>Reads a field result and preserves safe hyperlink navigation.</summary>
        /// <param name = "group">The parsed group.</param>
        /// <param name = "state">The current group formatting.</param>
        /// <param name = "parent">The enclosing hyperlink.</param>
        private void ReadField(Group group, State state, Hyperlink? parent)
        {
            var instruction = FindGroup(group, "fldinst");
            var result = FindGroup(group, "fldrslt");
            if (instruction is null || result is null)
            {
                throw new FormatException("An RTF field is incomplete.");
            }

            var value = Plain(instruction).Trim();
            if (!value.StartsWith(HyperlinkPrefix, StringComparison.OrdinalIgnoreCase))
            {
                Visit(result, state, parent);
                return;
            }

            value = value[HyperlinkPrefix.Length..].Trim();
            var uri = ReadFieldUri(value);
            var link = new Hyperlink
            {
                NavigateUri = RichXamlCodec.ReadNavigationUri(uri)
            };
            (parent?.Inlines ?? EnsureParagraph(state).Inlines).Add(link);
            Visit(result, state, link);
        }

        /// <summary>Reads font identifiers and display names.</summary>
        /// <param name = "group">The font table.</param>
        private void ReadFonts(Group group)
        {
            foreach (var item in group.Items)
            {
                if (item is Group font && FindControl(font, "f")?.Value is { } fontId)
                {
                    _fonts[fontId] = FontName(font);
                    if (FindControl(font, "fcharset")?.Value is { } charset && RtfCodePages.TryGetCharsetCodePage(charset, out var codePage))
                    {
                        _fontCodePages[fontId] = codePage;
                    }
                }
            }
        }

        /// <summary>Updates the current paragraph alignment.</summary>
        /// <param name = "state">The current group formatting.</param>
        private void SetAlignment(State state)
        {
            if (_paragraph is not { } paragraph)
            {
                return;
            }

            paragraph.TextAlignment = state.Alignment;
        }

        /// <summary>Visits supported destinations with scoped character formatting.</summary>
        /// <param name = "group">The parsed group.</param>
        /// <param name = "state">The current group formatting.</param>
        /// <param name = "link">The enclosing hyperlink.</param>
        private void Visit(Group group, State state, Hyperlink? link)
        {
            var destination = Destination(group);
            if (ReadDestination(group, destination, state, link))
            {
                return;
            }

            if (FindControl(group, "*")is not null && destination is not ("fldrslt" or "shppict"))
            {
                return;
            }

            foreach (var item in group.Items)
            {
                ReadContent(item, state, link);
            }
        }

        /// <summary>Reads specialized destinations or skips metadata groups.</summary>
        /// <param name = "group">The destination group.</param>
        /// <param name = "destination">The destination control name.</param>
        /// <param name = "state">The inherited formatting.</param>
        /// <param name = "link">The enclosing hyperlink.</param>
        /// <returns>Whether the destination was handled.</returns>
        private bool ReadDestination(Group group, string destination, State state, Hyperlink? link)
        {
            if (IsMetadataDestination(destination))
            {
                return true;
            }

            if (destination is "fonttbl")
            {
                ReadFonts(group);
                return true;
            }

            if (destination is "colortbl")
            {
                ReadColors(group);
                return true;
            }

            if (ReadListDestination(group, destination))
            {
                return true;
            }

            if (destination is "pict")
            {
                ReadPicture(group, state, link);
                return true;
            }

            if (destination is "field")
            {
                ReadField(group, state, link);
                return true;
            }

            if (destination is "nesttableprops")
            {
                ReadNestedTableProperties(group, state);
                return true;
            }

            if (destination is not "object")
            {
                return false;
            }

            ReadObject(group, state, link);
            return true;
        }

        /// <summary>Appends a child group, text item, or formatting control.</summary>
        /// <param name = "item">The parsed grammar item.</param>
        /// <param name = "state">The current formatting.</param>
        /// <param name = "link">The enclosing hyperlink.</param>
        private void ReadContent(object item, State state, Hyperlink? link)
        {
            if (item is Group { Items.Count: > 0 } child && Destination(child) == "pn")
            {
                ReadOldNumbering(child, state);
            }
            else if (item is Group group)
            {
                Visit(group, state.Copy(), link);
            }
            else if (item is string text)
            {
                AddRaw(text, state, link);
            }
            else if (item is Control control)
            {
                Apply(control, state, link);
            }
        }

        /// <summary>Applies Unicode characters, byte escapes, and fallback counts.</summary>
        /// <param name = "control">The character control.</param>
        /// <param name = "state">The current formatting.</param>
        /// <param name = "link">The enclosing hyperlink.</param>
        /// <returns>Whether the control was handled.</returns>
        private bool ApplyUnicode(Control control, State state, Hyperlink? link)
        {
            var value = control.Value ?? 1;
            if (control.Name is "uc")
            {
                if (value is < 0 or > MaximumUnicodeFallback)
                {
                    throw new FormatException("Invalid RTF Unicode fallback count.");
                }

                state.UnicodeSkip = value;
                return true;
            }

            if (control.Name is "u")
            {
                if (value is < short.MinValue or > ushort.MaxValue)
                {
                    throw new FormatException("Invalid RTF Unicode character.");
                }

                AddText(((char)unchecked((ushort)value)).ToString(), state, link, false);
                _fallback = state.UnicodeSkip;
                return true;
            }

            if (control.Name is not "byte")
            {
                return false;
            }

            AddByte(value, state, link);
            return true;
        }
    }

    /// <summary>Stores a parsed control word and optional integer parameter.</summary>
    /// <param name = "Name">The Name value.</param>
    /// <param name = "Value">The optional integer parameter.</param>
    private sealed record Control(string Name, int? Value = null);

    /// <summary>Stores the ordered contents of one RTF group.</summary>
    /// <param name = "Items">The Items value.</param>
    private sealed record Group(List<object> Items);
}
