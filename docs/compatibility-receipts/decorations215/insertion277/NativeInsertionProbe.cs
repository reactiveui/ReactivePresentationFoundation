using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

if (args.Length != 1 || args[0] is not ("Span" or "Bold" or "Italic" or "Underline" or "Run" or "LineBreak" or "InlineUIContainer"))
{
    Console.Error.WriteLine("Expected Span, Bold, Italic, Underline, Run, LineBreak, or InlineUIContainer.");
    return 2;
}

string kind = args[0];
int failures = 0;
RunCase("detached and null arguments", () =>
{
    Inline empty = Create(null, false);
    Require(empty.Parent is null, "Null position attached the inline.");
    CheckPayload(empty, false);
    Inline populated = Create(null, true);
    Require(populated.Parent is null, "Populated null-position inline was attached.");
    CheckPayload(populated, true);
});
RunCase("attached null payload", () =>
{
    Paragraph paragraph = new();
    FlowDocument document = new(paragraph);
    Inline value = Create(paragraph.ContentStart, false);
    Require(paragraph.Inlines.Count == 1 && ReferenceEquals(paragraph.Inlines[0], value), "Null-payload inline was not inserted.");
    CheckParent(value, paragraph);
    CheckPayload(value, false);
    GC.KeepAlive(document);
});
RunCase("interior run split, formatting and live anchors", () =>
{
    Run original = new("abcd") { FontSize = 29, FontWeight = FontWeights.Bold, FontStyle = FontStyles.Italic };
    Paragraph paragraph = new(original);
    FlowDocument document = new(paragraph);
    TextPointer left = At(original.ContentStart, 1);
    TextPointer right = At(original.ContentStart, 3);
    TextPointer insertion = At(original.ContentStart, 2);
    Inline value = Create(insertion, true);
    Require(paragraph.Inlines.Count == 3, "Interior insertion did not produce three siblings.");
    Require(ReferenceEquals(paragraph.Inlines[0], original) && ReferenceEquals(paragraph.Inlines[1], value), "Left run or inserted identity changed.");
    Require(paragraph.Inlines[2] is Run, "Missing right run.");
    Run tail = (Run)paragraph.Inlines[2];
    Require(original.Text == "ab" && tail.Text == "cd", "Run text split at the wrong offset.");
    Require(tail.FontSize == 29 && tail.FontWeight == FontWeights.Bold && tail.FontStyle == FontStyles.Italic, "Right run lost formatting.");
    Require(left.GetTextInRun(LogicalDirection.Backward) == "a", "Left anchor moved away from its original character.");
    Require(right.GetTextInRun(LogicalDirection.Forward) == "d", "Right anchor did not migrate into split tail.");
    right.InsertTextInRun("!");
    Require(tail.Text == "c!d" && original.Text == "ab", "Live right anchor edited the wrong run.");
    CheckParent(value, paragraph);
    CheckPayload(value, true);
    GC.KeepAlive(document);
});
foreach (string edge in new[] { "ContentStart", "ElementStart", "ContentEnd", "ElementEnd" })
{
    RunCase("Span." + edge + " owner and order", () =>
    {
        Run before = new("L");
        Run child = new("M");
        Span span = new(child);
        Run after = new("R");
        Paragraph paragraph = new();
        paragraph.Inlines.Add(before);
        paragraph.Inlines.Add(span);
        paragraph.Inlines.Add(after);
        FlowDocument document = new(paragraph);
        TextPointer pointer = edge switch
        {
            "ContentStart" => span.ContentStart,
            "ElementStart" => span.ElementStart,
            "ContentEnd" => span.ContentEnd,
            _ => span.ElementEnd
        };
        Inline value = Create(pointer, true);
        bool inside = edge.StartsWith("Content", StringComparison.Ordinal);
        bool start = edge.EndsWith("Start", StringComparison.Ordinal);
        if (inside)
        {
            Require(paragraph.Inlines.Count == 3 && span.Inlines.Count == 2, "Content edge changed outer siblings.");
            Require(ReferenceEquals(span.Inlines[start ? 0 : 1], value) && ReferenceEquals(span.Inlines[start ? 1 : 0], child), "Content edge inserted at the wrong child index.");
            CheckParent(value, span);
        }
        else
        {
            Require(paragraph.Inlines.Count == 4 && span.Inlines.Count == 1, "Element edge changed span children.");
            Require(ReferenceEquals(paragraph.Inlines[start ? 1 : 2], value) && ReferenceEquals(paragraph.Inlines[start ? 2 : 1], span), "Element edge inserted at the wrong outer index.");
            CheckParent(value, paragraph);
        }

        Require(ReferenceEquals(paragraph.Inlines[0], before) && ReferenceEquals(paragraph.Inlines[paragraph.Inlines.Count - 1], after), "Unrelated siblings changed.");
        CheckPayload(value, true);
        GC.KeepAlive(document);
    });
}

Console.WriteLine($"{kind}: {7 - failures}/7 cases passed.");
return failures == 0 ? 0 : 1;

Inline Create(TextPointer? position, bool payload)
{
    Inline? child = payload ? new Run("new") : null;
    return kind switch
    {
        "Span" => new Span(child!, position!),
        "Bold" => new Bold(child!, position!),
        "Italic" => new Italic(child!, position!),
        "Underline" => new Underline(child!, position!),
        "Run" => new Run(payload ? "new" : null!, position!),
        "LineBreak" => new LineBreak(position!),
        _ => new InlineUIContainer(payload ? new Border() : null!, position!)
    };
}

static void CheckPayload(Inline value, bool payload)
{
    switch (value)
    {
        case Span span:
            Require(span.Inlines.Count == (payload ? 1 : 0), "Wrong span child count.");
            if (payload)
            {
                Require(span.Inlines[0] is Run run && run.Text == "new", "Wrong inserted child text.");
                CheckParent(span.Inlines[0], span);
            }

            break;
        case Run run:
            Require(run.Text == (payload ? "new" : string.Empty), "Wrong inserted run text.");
            break;
        case InlineUIContainer container:
            Require(payload ? container.Child is Border : container.Child is null, "Wrong embedded child.");
            if (payload)
            {
                Require(ReferenceEquals(LogicalTreeHelper.GetParent(container.Child), container), "Wrong embedded logical owner.");
            }

            break;
    }
}

static TextPointer At(TextPointer start, int offset) => start.GetPositionAtOffset(offset, LogicalDirection.Backward) ?? throw new InvalidOperationException("Missing pointer.");

static void CheckParent(Inline value, TextElement expected)
{
    Require(ReferenceEquals(value.Parent, expected), "Wrong inline parent.");
    Require(ReferenceEquals(LogicalTreeHelper.GetParent(value), expected), "Wrong inline logical parent.");
}

void RunCase(string name, Action action)
{
    try
    {
        action();
        Console.WriteLine($"PASS {kind}: {name}");
    }
    catch (Exception error)
    {
        failures++;
        Console.WriteLine($"FAIL {kind}: {name}: {error.GetType().FullName}: {error.Message}");
    }
}

static void Require(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}
