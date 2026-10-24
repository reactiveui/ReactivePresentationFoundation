using System.Windows.Documents;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        foreach (var kind in new[] { "LockedSpan", "InheritedLockedSpan", "Hyperlink", "LockedBold", "MergeableSpan", "MergeableLink", "LockedRun", "MergeableRun", "Run" })
        foreach (var nested in new[] { false, true })
        foreach (var scenario in new[] { "middle", "content", "left", "right", "outer", "same", "directions", "sibling", "inside-to-outside", "outside-to-inside" })
        {
            if (nested && kind is "LockedRun" or "MergeableRun" or "Run") continue;
            Run run = kind switch { "LockedRun" => new LockedRun { Text = "abcd" }, "MergeableRun" => new MergeableRun { Text = "abcd" }, _ => new Run("abcd") };
            Span? owner = kind switch
            {
                "LockedSpan" => new LockedSpan(), "InheritedLockedSpan" => new InheritedLockedSpan(),
                "Hyperlink" => new Hyperlink(), "LockedBold" => new LockedBold(),
                "MergeableSpan" => new MergeableSpan(), "MergeableLink" => new MergeableLink(), _ => null,
            };
            if (owner is not null)
            {
                owner.Inlines.Add(nested ? new Italic(run) : run);
                if (scenario == "sibling") owner.Inlines.Add(new Run("tail"));
            }
            Run before = new("left"), after = new("right");
            Paragraph paragraph = new(before); paragraph.Inlines.Add(owner is null ? run : owner); paragraph.Inlines.Add(after);
            _ = new FlowDocument(paragraph);
            var start = run.ContentStart; var end = run.ContentEnd;
            switch (scenario)
            {
                case "middle": start = start.GetPositionAtOffset(1)!; end = end.GetPositionAtOffset(-1)!; break;
                case "left": end = end.GetPositionAtOffset(-1)!; break;
                case "right": start = start.GetPositionAtOffset(1)!; break;
                case "outer": start = owner is null ? run.ElementStart : owner.ElementStart; end = owner is null ? run.ElementEnd : owner.ElementEnd; break;
                case "same": start = start.GetPositionAtOffset(1)!; end = start; break;
                case "directions": start = start.GetPositionAtOffset(0, LogicalDirection.Forward)!; end = end.GetPositionAtOffset(0, LogicalDirection.Backward)!; break;
                case "inside-to-outside": start = start.GetPositionAtOffset(1)!; end = after.ContentStart.GetPositionAtOffset(1)!; break;
                case "outside-to-inside": start = before.ContentStart.GetPositionAtOffset(1)!; end = end.GetPositionAtOffset(-1)!; break;
            }
            var result = "OK";
            try { _ = new Bold(start, end); }
            catch (Exception exception) { result = exception.GetType().Name + ":" + exception.Message; }
            Console.WriteLine($"{kind}/{nested}/{scenario}:{result}:{Tree(paragraph)}");
        }
    }

    private static string Tree(TextElement element) => element switch
    {
        Run run => $"{run.GetType().Name}({run.Text})",
        Paragraph paragraph => $"P[{string.Join(",", paragraph.Inlines.Select(Tree))}]",
        Span span => $"{span.GetType().Name}[{string.Join(",", span.Inlines.Select(Tree))}]", _ => element.GetType().Name,
    };
}

[TextElementEditingBehavior(IsMergeable = false)] internal class LockedSpan : Span;
internal sealed class InheritedLockedSpan : LockedSpan;
[TextElementEditingBehavior(IsMergeable = true)] internal sealed class MergeableSpan : LockedSpan;
[TextElementEditingBehavior(IsMergeable = true)] internal sealed class MergeableLink : Hyperlink;
[TextElementEditingBehavior(IsMergeable = false)] internal sealed class LockedBold : Bold;
[TextElementEditingBehavior(IsMergeable = false)] internal sealed class LockedRun : Run;
internal sealed class MergeableRun : Run;
