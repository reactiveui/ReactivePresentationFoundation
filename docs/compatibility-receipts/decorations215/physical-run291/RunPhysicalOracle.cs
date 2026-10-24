using System.Windows;
using System.Windows.Documents;

foreach (var cached in new[] { false, true })
{
    FontFailure(cached);
}

RetainedArguments();
foreach (var transform in new[] { false, true })
{
    SplitCoercion(transform);
}

foreach (var cached in new[] { false, true })
{
    foreach (var operation in new[] { 0, 1, 2 })
    {
        PointerCoercion(cached, operation);
    }
}

foreach (var populated in new[] { false, true })
{
    foreach (var operation in new[] { 0, 1, 2, 3, 4 })
    {
        OrdinaryOperation(populated, operation);
    }
}

static string Physical(FlowDocument document) => Escape(new TextRange(document.ContentStart, document.ContentEnd).Text);
static string Escape(string value) => value.Replace("\r", "R", StringComparison.Ordinal).Replace("\n", "N", StringComparison.Ordinal);
static string Local(Run run)
{
    var value = run.ReadLocalValue(Run.TextProperty);
    return ReferenceEquals(value, DependencyProperty.UnsetValue) ? "<unset>" : value?.ToString() ?? "<null>";
}

static void FontFailure(bool cached)
{
    var source = new OracleRun { Text = "abcd" };
    var document = new FlowDocument(new Paragraph(source) { FontSize = 40 });
    OracleRun? child = null;
    var failure = new InvalidOperationException("first-font");
    Exception? actual = null;
    OracleRun.Observe = (owner, args) =>
    {
        if (!ReferenceEquals(owner, source) && args.Property == TextElement.FontSizeProperty)
        {
            child = owner;
            throw failure;
        }
    };
    try
    {
        _ = new Bold(source.ContentStart.GetPositionAtOffset(1)!, source.ContentStart.GetPositionAtOffset(3)!);
    }
    catch (Exception exception)
    {
        actual = exception;
    }
    finally
    {
        OracleRun.Observe = null;
    }

    if (cached)
    {
        _ = source.Text;
    }

    var initialChild = child!.Text;
    child.ContentStart.InsertTextInRun("!");
    var local = Local(source);
    Console.WriteLine($"font/{cached}/same={ReferenceEquals(actual, failure)}/initial-child={initialChild}/local-before-effective={local}/effective={source.Text}/child={child.Text}/parent={ReferenceEquals(child.Parent, source)}/physical={Physical(document)}");
}

static void RetainedArguments()
{
    var source = new OracleRun { Text = "abcd", FontSize = 24 };
    _ = new FlowDocument(new Paragraph(source) { FontSize = 40 });
    List<(bool Source, DependencyPropertyChangedEventArgs Args)> changes = [];
    OracleRun.Observe = (owner, args) =>
    {
        if (args.Property == Run.TextProperty)
        {
            changes.Add((ReferenceEquals(owner, source), args));
        }
    };
    _ = new Bold(source.ContentStart.GetPositionAtOffset(1)!, source.ContentStart.GetPositionAtOffset(3)!);
    OracleRun.Observe = null;
    Console.WriteLine($"args/before={Arguments(changes)}");
    source.Text = "XYZ";
    Console.WriteLine($"args/after={Arguments(changes)}");
}

static string Arguments(List<(bool Source, DependencyPropertyChangedEventArgs Args)> changes)
{
    List<string> values = [];
    foreach (var (source, args) in changes)
    {
        var copy = args;
        values.Add($"{source}:{args.OldValue}>{args.NewValue}:{copy.OldValue}>{copy.NewValue}");
    }

    return string.Join("|", values);
}

static void SplitCoercion(bool transform)
{
    var source = new OracleRun { Text = "abcd", FontSize = 24 };
    var paragraph = new Paragraph(source) { FontSize = 40 };
    var document = new FlowDocument(paragraph);
    List<string> trace = [];
    OracleRun.Coerce = (owner, value) =>
    {
        var result = transform ? $"C{value}" : value;
        trace.Add($"coerce[{ReferenceEquals(owner, source)}:{value}>{result}]");
        return result;
    };
    OracleRun.Observe = (owner, args) =>
    {
        if (args.Property == Run.TextProperty)
        {
            trace.Add($"text[{ReferenceEquals(owner, source)}:{args.OldValue}>{args.NewValue}]");
        }
    };
    _ = new Bold(source.ContentStart.GetPositionAtOffset(1)!, source.ContentStart.GetPositionAtOffset(3)!);
    OracleRun.Coerce = null;
    OracleRun.Observe = null;
    var middle = (Run)((Span)paragraph.Inlines.ElementAt(1)).Inlines.FirstInline!;
    var last = (Run)paragraph.Inlines.LastInline!;
    Console.WriteLine($"split/{transform}/trace={string.Join(",", trace)}/source-local={Local(source)}/source-effective={source.Text}/middle-local={Local(middle)}/middle-effective={middle.Text}/middle-physical={Escape(new TextRange(middle.ContentStart, middle.ContentEnd).Text)}/last-local={Local(last)}/last-effective={last.Text}/physical={Physical(document)}");
}

static void PointerCoercion(bool cached, int operation)
{
    var source = new OracleRun { Text = "abcd" };
    var document = new FlowDocument(new Paragraph(source));
    if (cached)
    {
        _ = source.Text;
    }

    var forward = source.ContentStart.GetPositionAtOffset(2, LogicalDirection.Forward)!;
    var backward = source.ContentStart.GetPositionAtOffset(2, LogicalDirection.Backward)!;
    List<string> trace = [];
    var acted = false;
    OracleRun.Coerce = (_, value) =>
    {
        trace.Add($"coerce[{value}:{Physical(document)}]");
        if (!acted && operation != 0)
        {
            acted = true;
            if (operation == 1)
            {
                source.Text = "WIN";
            }
            else
            {
                source.SetCurrentValue(Run.TextProperty, "WIN");
            }
        }

        return value;
    };
    OracleRun.Observe = (owner, args) =>
    {
        if (ReferenceEquals(owner, source) && args.Property == Run.TextProperty)
        {
            trace.Add($"text[{args.OldValue}>{args.NewValue}:{Physical(document)}]");
        }
    };
    forward.InsertTextInRun("!");
    OracleRun.Coerce = null;
    OracleRun.Observe = null;
    Console.WriteLine($"pointer/{cached}/{operation}/trace={string.Join(",", trace)}/effective={source.Text}/physical={Physical(document)}/F={source.ContentStart.GetOffsetToPosition(forward)}/B={source.ContentStart.GetOffsetToPosition(backward)}");
}

static void OrdinaryOperation(bool populated, int operation)
{
    var initial = populated ? "abcd" : string.Empty;
    var source = new OracleRun(initial);
    var document = new FlowDocument(new Paragraph(source));
    List<string> trace = [];
    OracleRun.Observe = (owner, args) =>
    {
        if (ReferenceEquals(owner, source) && args.Property == Run.TextProperty)
        {
            trace.Add($"{args.OldValue}>{args.NewValue}");
        }
    };
    Action[] edits =
    [
        () => source.Text = string.Empty,
        () => source.Text = initial,
        () => source.Text = "XYZ",
        () => source.ClearValue(Run.TextProperty),
        () => source.SetCurrentValue(Run.TextProperty, "XYZ"),
    ];
    edits[operation]();
    OracleRun.Observe = null;
    Console.WriteLine($"ordinary/{populated}/{operation}/trace={string.Join("|", trace)}/local={Local(source)}/effective={source.Text}/physical={Physical(document)}");
}

public sealed class OracleRun : Run
{
    public static Action<OracleRun, DependencyPropertyChangedEventArgs>? Observe;
    public static Func<OracleRun, object, object>? Coerce;

    static OracleRun()
    {
        FontSizeProperty.OverrideMetadata(typeof(OracleRun), new FrameworkPropertyMetadata(
            FontSizeProperty.GetMetadata(typeof(Run)).DefaultValue,
            FrameworkPropertyMetadataOptions.Inherits,
            static (owner, args) => Observe?.Invoke((OracleRun)owner, args)));
        TextProperty.OverrideMetadata(typeof(OracleRun), new FrameworkPropertyMetadata(
            string.Empty,
            static (owner, args) => Observe?.Invoke((OracleRun)owner, args),
            static (owner, value) => Coerce?.Invoke((OracleRun)owner, value as string ?? string.Empty) ?? value));
    }

    public OracleRun()
    {
    }

    public OracleRun(string text)
        : base(text)
    {
    }
}
