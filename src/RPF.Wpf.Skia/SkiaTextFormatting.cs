namespace RPF.Wpf.Skia;

/// <summary>Formats printable ASCII left-to-right text using the exact source font and Skia metrics.</summary>
/// <remarks>Unicode text, tabs, justification, nondefault typography features and nonuniform styles are rejected.</remarks>
public sealed class SkiaTextFormatting : IPortableTextFormatting
{
    public IPortableTextParagraph Format(in PortableTextParagraphRequest request)
    {
        if (request.RightToLeft || request.Alignment == PortableTextAlignment.Justify || !DefaultFeatures(request.Features.Span))
            throw new NotSupportedException("Skia's initial text provider supports ASCII left-to-right text without typography features or justification.");
        foreach (char character in request.Text.Span)
            if (character is not ('\r' or '\n') && (character < ' ' || character > '~'))
                throw new NotSupportedException("Skia's initial text provider supports printable ASCII and hard line breaks only.");
        foreach (PortableTextStyle style in request.Styles.Span)
            if (!ReferenceEquals(style.Font, request.Font) || style.FontSize != request.FontSize || !DefaultFeatures(style.Features.Span) || style.DigitZero != 0 || style.ContextualDigits)
                throw new NotSupportedException("Nonuniform font styles and digit substitution require a shaping provider.");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(request.FontSize);
        using SKTypeface face = LoadFont(request.Font);
        using SKFont font = new(face, request.FontSize);
        using SkiaSharp.HarfBuzz.SKShaper shaper = new(face);
        string text = request.Text.ToString();
        SKFontMetrics metrics = font.Metrics;
        float ascent = -metrics.Ascent;
        float height = request.LineHeight > 0 ? request.LineHeight : ascent + metrics.Descent + metrics.Leading;
        List<PortableTextGlyph> glyphs = [];
        List<PortableTextLineInfo> lines = [];
        int start = 0;
        float y = 0;
        while (start < text.Length || lines.Count == 0)
        {
            int end = start;
            int lastSpace = -1;
            float width = 0;
            while (end < text.Length && text[end] is not ('\r' or '\n'))
            {
                float candidateWidth = shaper.Shape(text[start..(end + 1)], font).Width;
                if (request.MaximumWidth > 0 && end > start && candidateWidth > request.MaximumWidth)
                {
                    if (lastSpace >= start) end = lastSpace + 1;
                    else if (request.Wrapping == PortableTextWrapping.WholeWord)
                    {
                        while (end < text.Length && text[end] is not (' ' or '\r' or '\n')) end++;
                    }
                    break;
                }
                width = candidateWidth;
                if (text[end] == ' ') lastSpace = end;
                end++;
            }
            SkiaSharp.HarfBuzz.SKShaper.Result shaped = shaper.Shape(text[start..end], font);
            width = shaped.Width;
            float x = request.Alignment switch
            {
                PortableTextAlignment.Center => Math.Max(0, (request.MaximumWidth - width) / 2),
                PortableTextAlignment.Right => Math.Max(0, request.MaximumWidth - width),
                _ => 0,
            };
            if (!float.IsFinite(x)) x = 0;
            int glyphStart = glyphs.Count;
            for (int i = 0; i < shaped.Codepoints.Length; i++)
            {
                int cluster = start + checked((int)shaped.Clusters[i]);
                int clusterEnd = i + 1 < shaped.Clusters.Length ? start + checked((int)shaped.Clusters[i + 1]) : end;
                float advance = (i + 1 < shaped.Points.Length ? shaped.Points[i + 1].X : width) - shaped.Points[i].X;
                // Plain paragraphs supply baseline-relative Y; source WPF adds the physical font baseline.
                glyphs.Add(new(shaped.Codepoints[i], cluster, clusterEnd, x + shaped.Points[i].X, y + shaped.Points[i].Y, advance, 0));
            }
            int next = end;
            if (next < text.Length && text[next] is '\r' or '\n')
            {
                if (text[next++] == '\r' && next < text.Length && text[next] == '\n') next++;
            }
            lines.Add(new(glyphStart, glyphs.Count - glyphStart, start, next, width, y, height));
            y += height;
            start = next;
        }
        float maximum = 0, minimum = 0;
        foreach (string segment in text.Split(['\r', '\n'])) maximum = Math.Max(maximum, shaper.Shape(segment, font).Width);
        foreach (string word in text.Split([' ', '\r', '\n'])) minimum = Math.Max(minimum, shaper.Shape(word, font).Width);
        return new Paragraph(request.Font, glyphs.ToArray(), lines.ToArray(), new(minimum, maximum));
    }

    internal static SKTypeface LoadFont(PortableTextFont font)
    {
        using SKData data = SKData.CreateCopy(font.Data.Span);
        return SKTypeface.FromData(data, checked((int)font.FaceIndex)) ?? throw new InvalidOperationException("Skia could not load the source font snapshot.");
    }

    private static bool DefaultFeatures(ReadOnlySpan<PortableTextFeature> features)
    {
        foreach (PortableTextFeature feature in features)
        {
            bool enabled = feature.Tag is 0x6c696761 or 0x636c6967 or 0x63616c74 or 0x6b65726e;
            if (feature.Value != (enabled ? 1U : 0U)) return false;
        }
        return true;
    }

    private sealed class Paragraph(PortableTextFont font, PortableTextGlyph[] glyphs, PortableTextLineInfo[] lines, PortableTextIntrinsicWidths intrinsic) : IPortableTextParagraph
    {
        public PortableTextIntrinsicWidths? IntrinsicWidths => intrinsic;
        public object NativeFont => font;
        public ReadOnlyMemory<PortableTextGlyph> Glyphs => glyphs;
        public ReadOnlyMemory<PortableTextLineInfo> Lines => lines;

        public PortableTextHit HitTest(int lineIndex, float distance)
        {
            PortableTextLineInfo line = lines[lineIndex];
            foreach (PortableTextGlyph glyph in glyphs.AsSpan(line.GlyphStart, line.GlyphCount))
                if (distance < glyph.X + glyph.Advance)
                    return new(glyph.Cluster, distance >= glyph.X + glyph.Advance / 2);
            return new(line.InputEnd, false);
        }

        public float GetCaretDistance(int lineIndex, PortableTextHit hit)
        {
            PortableTextLineInfo line = lines[lineIndex];
            foreach (PortableTextGlyph glyph in glyphs.AsSpan(line.GlyphStart, line.GlyphCount))
                if (hit.Position < glyph.ClusterEnd) return glyph.X + (hit.Trailing ? glyph.Advance : 0);
            return line.GlyphCount == 0 ? 0 : glyphs[line.GlyphStart + line.GlyphCount - 1].X + glyphs[line.GlyphStart + line.GlyphCount - 1].Advance;
        }

        public int GetNextLogicalCaret(int lineIndex, int position, bool previous)
        {
            PortableTextLineInfo line = lines[lineIndex];
            int result = previous ? line.InputStart : line.InputEnd;
            foreach (PortableTextGlyph glyph in glyphs.AsSpan(line.GlyphStart, line.GlyphCount))
            {
                if (previous && glyph.Cluster < position) result = Math.Max(result, glyph.Cluster);
                else if (!previous && glyph.ClusterEnd > position) result = Math.Min(result, glyph.ClusterEnd);
            }
            return result;
        }

        public int GetSelection(int lineIndex, int start, int end, Span<PortableRect> rectangles)
        {
            PortableTextLineInfo line = lines[lineIndex];
            start = Math.Max(start, line.InputStart);
            end = Math.Min(end, line.InputEnd);
            if (start >= end) return 0;
            if (!rectangles.IsEmpty)
            {
                float left = GetCaretDistance(lineIndex, new(start, false));
                rectangles[0] = new(left, line.Y, GetCaretDistance(lineIndex, new(end, false)) - left, line.Height);
            }
            return 1;
        }
    }
}
