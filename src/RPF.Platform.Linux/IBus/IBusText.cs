// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Presentation;
using Tmds.DBus.Protocol;

namespace RPF.Platform.Linux;

/// <summary>
/// Reads and writes the serialized <c>IBusText</c> of the IBus D-Bus interface, the variant <c>(sa{sv}sv)</c> whose last member is the
/// <c>IBusAttrList</c> <c>(sa{sv}av)</c> of <c>IBusAttribute</c> <c>(sa{sv}uuuu)</c> values, and converts the character positions of IBus,
/// which count Unicode scalars, to UTF-16 indices.
/// </summary>
internal static class IBusText
{
    /// <summary>The signature of a serialized text.</summary>
    internal const string TextSignature = "(sa{sv}sv)";

    /// <summary>The signature of a serialized attribute list.</summary>
    internal const string AttributeListSignature = "(sa{sv}av)";

    /// <summary>The signature of a serialized attribute.</summary>
    internal const string AttributeSignature = "(sa{sv}uuuu)";

    /// <summary>The attribute type of an underline.</summary>
    internal const uint UnderlineAttribute = 1;

    /// <summary>The attribute type of a foreground colour.</summary>
    internal const uint ForegroundAttribute = 2;

    /// <summary>The attribute type of a background colour.</summary>
    internal const uint BackgroundAttribute = 3;

    /// <summary>The underline value that marks an error.</summary>
    internal const uint ErrorUnderline = 4;

    /// <summary>The underline value of no line.</summary>
    internal const uint NoUnderline = 0;

    /// <summary>The type name of a serialized text.</summary>
    private const string TextTypeName = "IBusText";

    /// <summary>The type name of a serialized attribute list.</summary>
    private const string AttributeListTypeName = "IBusAttrList";

    /// <summary>The largest number of clauses that a preedit text is cut into; IBus engines mark at most a few.</summary>
    private const int MaxRuns = 64;

    /// <summary>The number of UTF-16 code units of a surrogate pair.</summary>
    private const int SurrogatePairLength = 2;

    /// <summary>Reads a serialized text from a variant.</summary>
    /// <param name="reader">The reader, positioned at the variant.</param>
    /// <param name="runs">The clause styles of the text, or null when it has no attributes.</param>
    /// <returns>The text.</returns>
    /// <exception cref="DBusUnexpectedValueException">The variant is not a text.</exception>
    internal static string Read(ref Reader reader, out ImePreeditRun[]? runs)
    {
        runs = null;
        if (!reader.ReadSignatureAsSpan().SequenceEqual("(sa{sv}sv)"u8))
        {
            throw new DBusUnexpectedValueException("The variant is not an IBusText.");
        }

        reader.AlignStruct();
        _ = reader.ReadStringAsSpan();
        reader.SkipTo(reader.ReadDictionaryStart());
        var text = reader.ReadString();
        if (!reader.ReadSignatureAsSpan().SequenceEqual("(sa{sv}av)"u8))
        {
            return text;
        }

        reader.AlignStruct();
        _ = reader.ReadStringAsSpan();
        reader.SkipTo(reader.ReadDictionaryStart());
        var attributes = reader.ReadArrayStart(DBusType.Variant);
        Span<ImePreeditStyle> styles = stackalloc ImePreeditStyle[MaxRuns];
        Span<int> bounds = stackalloc int[MaxRuns + 1];
        var count = 0;
        while (reader.HasNext(attributes))
        {
            if (!reader.ReadSignatureAsSpan().SequenceEqual("(sa{sv}uuuu)"u8))
            {
                throw new DBusUnexpectedValueException("The attribute is not an IBusAttribute.");
            }

            reader.AlignStruct();
            _ = reader.ReadStringAsSpan();
            reader.SkipTo(reader.ReadDictionaryStart());
            var type = reader.ReadUInt32();
            var value = reader.ReadUInt32();
            var start = Utf16Index(text, reader.ReadUInt32());
            var end = Utf16Index(text, reader.ReadUInt32());
            if (StyleOf(type, value) is { } style && end > start)
            {
                count = Mark(text.Length, styles, bounds, count, start, end, style);
            }
        }

        runs = count == 0 ? null : ToRuns(styles, bounds, count);
        return text;
    }

    /// <summary>Writes a text as a serialized text without attributes, the value of a variant.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="text">The text.</param>
    internal static void Write(ref MessageWriter writer, string text)
    {
        writer.WriteSignature(TextSignature);
        writer.WriteStructureStart();
        writer.WriteString(TextTypeName);
        writer.WriteDictionaryEnd(writer.WriteDictionaryStart());
        writer.WriteString(text);
        writer.WriteSignature(AttributeListSignature);
        writer.WriteStructureStart();
        writer.WriteString(AttributeListTypeName);
        writer.WriteDictionaryEnd(writer.WriteDictionaryStart());
        writer.WriteArrayEnd(writer.WriteArrayStart(DBusType.Variant));
    }

    /// <summary>Converts a position that counts Unicode scalars to a UTF-16 index.</summary>
    /// <param name="text">The text.</param>
    /// <param name="scalars">The number of scalars before the position.</param>
    /// <returns>The UTF-16 index, at most the length of the text.</returns>
    internal static int Utf16Index(string text, uint scalars)
    {
        var index = 0;
        for (var counted = 0U; counted < scalars && index < text.Length; counted++)
        {
            index += IsPairAt(text, index) ? SurrogatePairLength : 1;
        }

        return index;
    }

    /// <summary>Counts the Unicode scalars before a UTF-16 index.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The UTF-16 index, which is clamped to the text.</param>
    /// <returns>The number of scalars.</returns>
    internal static uint ScalarCount(string text, int index)
    {
        var end = Math.Clamp(index, 0, text.Length);
        var count = 0U;
        var position = 0;
        while (position < end)
        {
            position += IsPairAt(text, position) ? SurrogatePairLength : 1;
            count++;
        }

        return count;
    }

    /// <summary>Counts the UTF-16 code units of a number of Unicode scalars next to a position, walking backward or forward.</summary>
    /// <param name="text">The text.</param>
    /// <param name="from">The position.</param>
    /// <param name="scalars">The number of scalars.</param>
    /// <param name="backward">Whether to walk toward the start.</param>
    /// <returns>The number of code units, which stops at the edge of the text.</returns>
    internal static int CodeUnits(string text, int from, uint scalars, bool backward)
    {
        var position = Math.Clamp(from, 0, text.Length);
        return backward ? UnitsBefore(text, position, scalars) : UnitsAfter(text, position, scalars);
    }

    /// <summary>Counts the UTF-16 code units of a number of Unicode scalars before a position.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The position, inside the text.</param>
    /// <param name="scalars">The number of scalars.</param>
    /// <returns>The number of code units, which stops at the start of the text.</returns>
    private static int UnitsBefore(string text, int position, uint scalars)
    {
        var units = 0;
        for (var counted = 0U; counted < scalars && units < position; counted++)
        {
            var last = position - units - 1;
            units += last > 0 && char.IsLowSurrogate(text[last]) && char.IsHighSurrogate(text[last - 1]) ? SurrogatePairLength : 1;
        }

        return units;
    }

    /// <summary>Counts the UTF-16 code units of a number of Unicode scalars after a position.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The position, inside the text.</param>
    /// <param name="scalars">The number of scalars.</param>
    /// <returns>The number of code units, which stops at the end of the text.</returns>
    private static int UnitsAfter(string text, int position, uint scalars)
    {
        var units = 0;
        for (var counted = 0U; counted < scalars && position + units < text.Length; counted++)
        {
            units += IsPairAt(text, position + units) ? SurrogatePairLength : 1;
        }

        return units;
    }

    /// <summary>Maps an attribute to the clause style it gives its characters.</summary>
    /// <param name="type">The attribute type.</param>
    /// <param name="value">The attribute value.</param>
    /// <returns>The style, or null for an attribute that leaves the style of its characters as they are.</returns>
    /// <remarks>
    /// IBus engines underline the text that is typed and highlight the clause that is being converted with a background or foreground colour, as GTK draws
    /// them. A highlighted clause is the target clause, an error underline marks an error, and any other underline is text being input.
    /// </remarks>
    private static ImePreeditStyle? StyleOf(uint type, uint value) => type switch
    {
        BackgroundAttribute or ForegroundAttribute => ImePreeditStyle.TargetConverted,
        UnderlineAttribute when value == ErrorUnderline => ImePreeditStyle.InputError,
        UnderlineAttribute when value != NoUnderline => ImePreeditStyle.Input,
        _ => null,
    };

    /// <summary>Gives a range of the text a style. The runs cover the text without gaps; a later attribute wins where it overlaps one before.</summary>
    /// <param name="length">The length of the text.</param>
    /// <param name="styles">The style of each run.</param>
    /// <param name="bounds">The start of each run, and the end of the last.</param>
    /// <param name="count">The number of runs.</param>
    /// <param name="start">The start of the range.</param>
    /// <param name="end">The end of the range.</param>
    /// <param name="style">The style.</param>
    /// <returns>The number of runs after the range is marked.</returns>
    private static int Mark(int length, Span<ImePreeditStyle> styles, Span<int> bounds, int count, int start, int end, ImePreeditStyle style)
    {
        if (count == 0)
        {
            styles[0] = ImePreeditStyle.Input;
            bounds[0] = 0;
            bounds[1] = length;
            count = 1;
        }

        count = Split(styles, bounds, count, start);
        count = Split(styles, bounds, count, end);
        for (var index = 0; index < count; index++)
        {
            if (bounds[index] >= start && bounds[index + 1] <= end && (style != ImePreeditStyle.Input || styles[index] == ImePreeditStyle.Input))
            {
                styles[index] = style;
            }
        }

        return count;
    }

    /// <summary>Splits the run that contains a position so that a run starts there.</summary>
    /// <param name="styles">The style of each run.</param>
    /// <param name="bounds">The start of each run, and the end of the last.</param>
    /// <param name="count">The number of runs.</param>
    /// <param name="position">The position.</param>
    /// <returns>The number of runs after the split.</returns>
    private static int Split(Span<ImePreeditStyle> styles, Span<int> bounds, int count, int position)
    {
        if (count >= MaxRuns)
        {
            return count;
        }

        for (var index = 0; index < count; index++)
        {
            if (position <= bounds[index] || position >= bounds[index + 1])
            {
                continue;
            }

            for (var move = count; move > index; move--)
            {
                styles[move] = styles[move - 1];
                bounds[move + 1] = bounds[move];
            }

            bounds[index + 1] = position;
            return count + 1;
        }

        return count;
    }

    /// <summary>Copies the runs, joining neighbours that have the same style.</summary>
    /// <param name="styles">The style of each run.</param>
    /// <param name="bounds">The start of each run, and the end of the last.</param>
    /// <param name="count">The number of runs.</param>
    /// <returns>The runs.</returns>
    private static ImePreeditRun[] ToRuns(ReadOnlySpan<ImePreeditStyle> styles, ReadOnlySpan<int> bounds, int count)
    {
        var joined = 1;
        for (var index = 1; index < count; index++)
        {
            joined += styles[index] == styles[index - 1] ? 0 : 1;
        }

        var runs = new ImePreeditRun[joined];
        var target = 0;
        var start = bounds[0];
        for (var index = 1; index <= count; index++)
        {
            if (index < count && styles[index] == styles[index - 1])
            {
                continue;
            }

            runs[target] = new(start, bounds[index] - start, styles[index - 1]);
            target++;
            start = bounds[index];
        }

        return runs;
    }

    /// <summary>Tells whether a surrogate pair starts at an index.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index.</param>
    /// <returns>Whether the index holds a high surrogate followed by a low surrogate.</returns>
    private static bool IsPairAt(string text, int index) =>
        index + 1 < text.Length && char.IsHighSurrogate(text[index]) && char.IsLowSurrogate(text[index + 1]);
}
