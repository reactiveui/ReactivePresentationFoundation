using System.Windows.Documents;

public static class NullableConsumer
{
    public static void Compile(Inline? child, TextPointer? position)
    {
        _ = new Hyperlink(childInline: null, insertionPosition: null);
        _ = new Hyperlink(childInline: child, insertionPosition: position);
        _ = new Hyperlink(childInline: null);
        _ = new Hyperlink(childInline: child);
    }
}
