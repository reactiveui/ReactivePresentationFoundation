using System.Windows;
using System.Windows.Documents;
using Span = System.Windows.Documents.Span;

int failures = 0;
RunCase("paragraph split publishes complete connected topology and live anchors", Direct);
RunCase("nested formatting splits preserve connected topology, identities and anchors", Nested);
RunCase("paragraph callback failure attempts remaining notifications and preserves later edits", DirectFailure);
RunCase("inner span callback failure commits that split and preserves later edits", NestedFailure);
Console.WriteLine($"AtomicSplit: {4 - failures}/4 cases passed.");
return failures == 0 ? 0 : 1;

static void Direct()
{
    Run lead = new("L");
    ObserverRun first = new("alpha");
    ObserverRun last = new("beta");
    Paragraph original = new() { FontSize = 29, FontWeight = FontWeights.Bold, FontStyle = FontStyles.Italic };
    original.Inlines.Add(lead);
    original.Inlines.Add(first);
    original.Inlines.Add(last);
    FlowDocument document = new(original);
    TextPointer firstAnchor = At(first, 2);
    TextPointer lastAnchor = At(last, 1);
    List<string> issues = [];
    int firstCalls = 0, lastCalls = 0, changed = 0;
    Action<ObserverRun> inspect = run =>
    {
        // Read anchors even if this callback observes a detached child. The old
        // remove/add implementation otherwise hides the anchor collapse.
        Observe(issues, firstAnchor.GetTextInRun(LogicalDirection.Forward) == "pha", "first callback anchor no longer points into alpha");
        Observe(issues, lastAnchor.GetTextInRun(LogicalDirection.Forward) == "eta", "last callback anchor no longer points into beta");
        Observe(issues, document.Blocks.Count == 2 && document.Blocks[1] is Paragraph, "second paragraph not attached before child callback");
        if (document.Blocks.Count == 2 && document.Blocks[1] is Paragraph target)
        {
            Observe(issues, original.Inlines.Count == 1 && ReferenceEquals(original.Inlines[0], lead), "old child list not final before callback");
            Observe(issues, target.Inlines.Count == 2 && ReferenceEquals(target.Inlines[0], first) && ReferenceEquals(target.Inlines[1], last), "new child list not complete before callback");
            Observe(issues, ReferenceEquals(first.Parent, target) && ReferenceEquals(last.Parent, target), "all moved parents not final before first callback");
            Observe(issues, run.FontSize == 29 && run.FontWeight == FontWeights.Bold && run.FontStyle == FontStyles.Italic, "inherited formatting unavailable during callback");
        }
        ObserveConnected(document, issues);
    };
    first.Observation = run => { firstCalls++; inspect(run); };
    last.Observation = run => { lastCalls++; inspect(run); };
    document.Changed += (_, _) => changed++;
    TextPointer result = first.ElementStart.InsertParagraphBreak();
    Require(issues.Count == 0, string.Join("; ", issues));
    Require(firstCalls == 1 && lastCalls == 1 && changed == 1, $"notification counts {firstCalls}/{lastCalls}/{changed}");
    Require(ReferenceEquals(result.Paragraph, document.Blocks[1]), "returned insertion pointer has wrong paragraph");
    firstAnchor.InsertTextInRun("!");
    Require(first.Text == "al!pha" && last.Text == "beta", "moved live anchor edited wrong content");
}

static void Nested()
{
    Run head = new("H");
    ObserverRun first = new("alpha"), last = new("beta"), outerTail = new("tail"), paragraphTail = new("R");
    Bold inner = new();
    inner.Inlines.Add(head);
    inner.Inlines.Add(first);
    inner.Inlines.Add(last);
    Span outer = new() { FontSize = 31, FontStyle = FontStyles.Italic };
    Run prefix = new("P");
    outer.Inlines.Add(prefix);
    outer.Inlines.Add(inner);
    outer.Inlines.Add(outerTail);
    Paragraph paragraph = new();
    Run lead = new("L");
    paragraph.Inlines.Add(lead);
    paragraph.Inlines.Add(outer);
    paragraph.Inlines.Add(paragraphTail);
    FlowDocument document = new(paragraph);
    TextPointer anchor = At(first, 2);
    List<string> issues = [];
    int firstCalls = 0, lastCalls = 0, outerCalls = 0, paragraphCalls = 0, changed = 0;
    Action inspect = () =>
    {
        Observe(issues, anchor.GetTextInRun(LogicalDirection.Forward) == "pha", "nested callback anchor collapsed");
        ObserveConnected(document, issues);
    };
    first.Observation = run =>
    {
        firstCalls++;
        inspect();
        Observe(issues, run.Parent is Bold target && !ReferenceEquals(target, inner) && target.Inlines.Count == 2 && ReferenceEquals(target.Inlines[0], first) && ReferenceEquals(target.Inlines[1], last) && ReferenceEquals(last.Parent, target), "inner moved siblings not committed together");
        Observe(issues, run.FontSize == 31 && run.FontStyle == FontStyles.Italic && run.FontWeight == FontWeights.Bold, "nested inherited formatting changed during callback");
    };
    last.Observation = _ => { lastCalls++; inspect(); };
    outerTail.Observation = run =>
    {
        outerCalls++;
        inspect();
        Observe(issues, run.Parent is Span target && !ReferenceEquals(target, outer) && target.Inlines.Count == 2 && target.Inlines[0] is Bold bold && ReferenceEquals(bold.Inlines[0], first) && ReferenceEquals(target.Inlines[1], run), "outer moved siblings not committed together");
    };
    paragraphTail.Observation = run =>
    {
        paragraphCalls++;
        inspect();
        Observe(issues, run.Parent is Paragraph target && !ReferenceEquals(target, paragraph) && target.Inlines.Count == 2 && target.Inlines[0] is Span && ReferenceEquals(target.Inlines[1], run), "paragraph moved siblings not committed together");
    };
    document.Changed += (_, _) => changed++;
    _ = first.ElementStart.InsertParagraphBreak();
    Require(issues.Count == 0, string.Join("; ", issues));
    Require(firstCalls == 1 && lastCalls == 1 && outerCalls == 1 && paragraphCalls == 1 && changed == 1, $"nested counts {firstCalls}/{lastCalls}/{outerCalls}/{paragraphCalls}/{changed}");
    Require(document.Blocks.Count == 2 && paragraph.Inlines.Count == 2 && outer.Inlines.Count == 2 && inner.Inlines.Count == 1 && ReferenceEquals(inner.Inlines[0], head), "original nested identities or prefix lists changed");
    Require(first.Parent is Bold finalBold && finalBold.Parent is Span finalSpan && finalSpan.Parent is Paragraph finalParagraph && ReferenceEquals(finalParagraph, document.Blocks[1]), "nested moved identities lost final ancestry");
    anchor.InsertTextInRun("!");
    Require(first.Text == "al!pha", "nested live anchor edited wrong content");
}

static void DirectFailure()
{
    Run lead = new("L");
    ObserverRun first = new("alpha"), last = new("beta");
    Paragraph original = new();
    original.Inlines.Add(lead);
    original.Inlines.Add(first);
    original.Inlines.Add(last);
    FlowDocument document = new(original);
    TextPointer anchor = At(last, 1);
    List<string> issues = [];
    int firstCalls = 0, lastCalls = 0, changed = 0;
    InvalidOperationException sentinel = new("first-parent-callback");
    first.Observation = _ =>
    {
        firstCalls++;
        Observe(issues, anchor.GetTextInRun(LogicalDirection.Forward) == "eta", "failure callback anchor collapsed");
        ObserveConnected(document, issues);
        throw sentinel;
    };
    last.Observation = _ =>
    {
        lastCalls++;
        ObserveConnected(document, issues);
        throw new InvalidOperationException("later-parent-callback");
    };
    bool throwChanged = true;
    document.Changed += (_, _) =>
    {
        changed++;
        if (throwChanged) { throw new InvalidOperationException("later-document-callback"); }
    };
    Exception? actual = null;
    try { _ = first.ElementStart.InsertParagraphBreak(); }
    catch (Exception exception) { actual = exception; }
    Require(ReferenceEquals(actual, sentinel), "first callback exception was not preserved");
    Require(document.Blocks.Count == 2 && document.Blocks[1] is Paragraph target && target.Inlines.Count == 2 && ReferenceEquals(target.Inlines[0], first) && ReferenceEquals(target.Inlines[1], last) && ReferenceEquals(first.Parent, target) && ReferenceEquals(last.Parent, target) && original.Inlines.Count == 1, "failure did not leave complete paragraph split committed");
    Require(issues.Count == 0, string.Join("; ", issues));
    Require(firstCalls == 1 && lastCalls == 1 && changed == 1, $"failure notification counts {firstCalls}/{lastCalls}/{changed}");
    throwChanged = false;
    first.Observation = null;
    last.Observation = null;
    anchor.InsertTextInRun("!");
    Require(last.Text == "b!eta" && changed == 2, "later edit failed or document scope remained unbalanced");
}

static void NestedFailure()
{
    Run head = new("H");
    ObserverRun first = new("alpha"), last = new("beta");
    Bold inner = new();
    inner.Inlines.Add(head);
    inner.Inlines.Add(first);
    inner.Inlines.Add(last);
    Span outer = new(inner) { FontSize = 33 };
    Paragraph paragraph = new(outer);
    FlowDocument document = new(paragraph);
    TextPointer anchor = At(last, 1);
    List<string> issues = [];
    int firstCalls = 0, lastCalls = 0, changed = 0;
    InvalidOperationException sentinel = new("first-inner-parent-callback");
    first.Observation = _ =>
    {
        firstCalls++;
        Observe(issues, anchor.GetTextInRun(LogicalDirection.Forward) == "eta", "inner failure callback anchor collapsed");
        ObserveConnected(document, issues);
        throw sentinel;
    };
    last.Observation = _ =>
    {
        lastCalls++;
        ObserveConnected(document, issues);
        throw new InvalidOperationException("later-parent-callback");
    };
    bool throwChanged = true;
    document.Changed += (_, _) =>
    {
        changed++;
        if (throwChanged) { throw new InvalidOperationException("later-document-callback"); }
    };
    Exception? actual = null;
    try { _ = first.ElementStart.InsertParagraphBreak(); }
    catch (Exception exception) { actual = exception; }
    Require(ReferenceEquals(actual, sentinel), "inner first exception was not preserved");
    // An exception from the inner split stops the subsequent outer and paragraph
    // splits. The already completed inner split remains connected and committed.
    Require(document.Blocks.Count == 1 && outer.Inlines.Count == 2 && ReferenceEquals(outer.Inlines[0], inner) && outer.Inlines[1] is Bold target && target.Inlines.Count == 2 && ReferenceEquals(target.Inlines[0], first) && ReferenceEquals(target.Inlines[1], last) && ReferenceEquals(first.Parent, target) && ReferenceEquals(last.Parent, target) && inner.Inlines.Count == 1, "inner failure did not commit the completed inner split");
    Require(issues.Count == 0, string.Join("; ", issues));
    Require(firstCalls == 1 && lastCalls == 1 && changed == 1, $"inner failure notification counts {firstCalls}/{lastCalls}/{changed}");
    throwChanged = false;
    first.Observation = null;
    last.Observation = null;
    anchor.InsertTextInRun("!");
    Require(last.Text == "b!eta" && changed == 2, "later nested edit failed or document scope remained unbalanced");
}

static TextPointer At(Run run, int offset) => run.ContentStart.GetPositionAtOffset(offset, LogicalDirection.Backward) ?? throw new InvalidOperationException("Missing text pointer.");

static void ObserveConnected(FlowDocument document, List<string> issues)
{
    HashSet<TextElement> seen = [];
    foreach (Block block in document.Blocks)
    {
        Observe(issues, ReferenceEquals(block.Parent, document) && ReferenceEquals(LogicalTreeHelper.GetParent(block), document), "block detached or wrong logical owner");
        Visit(block);
    }
    void Visit(TextElement element)
    {
        Observe(issues, seen.Add(element), "duplicate element in connected graph");
        InlineCollection? children = element switch { Paragraph paragraph => paragraph.Inlines, Span span => span.Inlines, _ => null };
        if (children is null) { return; }
        foreach (Inline child in children)
        {
            Observe(issues, ReferenceEquals(child.Parent, element) && ReferenceEquals(LogicalTreeHelper.GetParent(child), element), "inline child list and logical parent disagree");
            Visit(child);
        }
    }
}

static void Observe(List<string> issues, bool condition, string message)
{
    if (!condition) { issues.Add(message); }
}

static void Require(bool condition, string message)
{
    if (!condition) { throw new InvalidOperationException(message); }
}

void RunCase(string name, Action action)
{
    try { action(); Console.WriteLine($"PASS AtomicSplit: {name}"); }
    catch (Exception exception) { failures++; Console.WriteLine($"FAIL AtomicSplit: {name}: {exception.GetType().FullName}: {exception.Message}"); }
}

sealed class ObserverRun(string text) : Run(text)
{
    public Action<ObserverRun>? Observation { get; set; }
    protected override void OnParentChanged()
    {
        base.OnParentChanged();
        Observation?.Invoke(this);
    }
}
