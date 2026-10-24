using System.Windows.Documents;

public static class NullableInsertionConsumer
{
    public static void Literals()
    {
        _ = new Span(childInline: null, insertionPosition: null);
        _ = new Bold(childInline: null, insertionPosition: null);
        _ = new Italic(childInline: null, insertionPosition: null);
        _ = new Underline(childInline: null, insertionPosition: null);
        _ = new Run(null, null);
        _ = new LineBreak(null);
        _ = new Run(null);
    }

    public static void Variables(Inline? child, TextPointer? position, string? text)
    {
        _ = new Span(child, position);
        _ = new Bold(child, position);
        _ = new Italic(child, position);
        _ = new Underline(child, position);
        _ = new Run(text, position);
        _ = new LineBreak(position);
        _ = new Run(text);
    }
}
