using System.Windows.Documents;

public static class NullableConstructorConsumer
{
    public static void CompileOnly(
        Inline? spanChildInline,
        Inline? boldChildInline,
        Inline? italicChildInline,
        Inline? underlineChildInline,
        Block? block)
    {
        _ = new Span(null);
        _ = new Bold(null);
        _ = new Italic(null);
        _ = new Underline(null);
        _ = new Span(spanChildInline);
        _ = new Bold(boldChildInline);
        _ = new Italic(italicChildInline);
        _ = new Underline(underlineChildInline);
        // Section accepts these calls at compile time but rejects null at run time.
        _ = new Section(null);
        _ = new Section(block);
    }
}
