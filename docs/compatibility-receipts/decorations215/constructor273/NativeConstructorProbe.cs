using System.Windows;
using System.Windows.Documents;

if (args.Length != 1)
{
    Console.Error.WriteLine("Expected owner: Span, Bold, Italic, Underline, or Section.");
    return 2;
}

string owner = args[0];
int failures = 0;
RunCase("null constructor", () =>
{
    if (owner == "Section")
    {
        try
        {
            _ = new Section(null!);
            throw new InvalidOperationException("Section(null) did not throw.");
        }
        catch (ArgumentNullException error)
        {
            Require(error.ParamName == "block", $"Section parameter was '{error.ParamName}', expected 'block'.");
        }
    }
    else
    {
        Span value = CreateInlineOwner(null!);
        Require(value.Inlines.Count == 0, "Null inline constructor was not empty.");
        CheckFormatting(value);
    }
});
RunCase("valid child ownership and formatting", () =>
{
    if (owner == "Section")
    {
        Paragraph child = new(new Run("section text"));
        Section value = new(child);
        Require(value.Blocks.Count == 1 && ReferenceEquals(value.Blocks[0], child), "Section did not retain its block.");
        Require(ReferenceEquals(child.Parent, value), "Section did not parent its block.");
        Require(ReferenceEquals(LogicalTreeHelper.GetParent(child), value), "Section logical parent was not its owner.");
        Require(value.HasTrailingParagraphBreakOnPaste, "Section paste default changed.");
    }
    else
    {
        Run child = new("inline text");
        Span value = CreateInlineOwner(child);
        Require(value.Inlines.Count == 1 && ReferenceEquals(value.Inlines.FirstInline, child), "Inline constructor did not retain its child.");
        Require(ReferenceEquals(child.Parent, value), "Inline constructor did not parent its child.");
        Require(ReferenceEquals(LogicalTreeHelper.GetParent(child), value), "Inline logical parent was not its owner.");
        Require(child.Text == "inline text", "Child content changed.");
        CheckFormatting(value);
    }
});
RunCase("default constructor", () =>
{
    if (owner == "Section")
    {
        Section value = new();
        Require(value.Blocks.Count == 0, "Default Section was not empty.");
        Require(value.HasTrailingParagraphBreakOnPaste, "Default Section paste flag changed.");
    }
    else
    {
        Span value = owner switch
        {
            "Span" => new Span(),
            "Bold" => new Bold(),
            "Italic" => new Italic(),
            "Underline" => new Underline(),
            _ => throw new ArgumentException("Unknown owner.")
        };
        Require(value.Inlines.Count == 0, "Default inline owner was not empty.");
        CheckFormatting(value);
    }
});
Console.WriteLine($"{owner}: {3 - failures}/3 checks passed.");
return failures == 0 ? 0 : 1;

Span CreateInlineOwner(Inline child) => owner switch
{
    "Span" => new Span(child),
    "Bold" => new Bold(child),
    "Italic" => new Italic(child),
    "Underline" => new Underline(child),
    _ => throw new ArgumentException("Unknown inline owner.")
};

void CheckFormatting(Span value)
{
    Require(value.FontWeight == (owner == "Bold" ? FontWeights.Bold : FontWeights.Normal), "FontWeight default changed.");
    Require(value.FontStyle == (owner == "Italic" ? FontStyles.Italic : FontStyles.Normal), "FontStyle default changed.");
    if (owner == "Underline")
    {
        if (value.TextDecorations is not { Count: 1 } decorations)
        {
            throw new InvalidOperationException("Underline decoration count changed.");
        }

        Require(decorations[0].Location == TextDecorationLocation.Underline, "Underline decoration location changed.");
    }
    else
    {
        Require(value.TextDecorations is null || value.TextDecorations.Count == 0, "Unexpected default decoration.");
    }
}

void RunCase(string name, Action action)
{
    try
    {
        action();
        Console.WriteLine($"PASS {owner}: {name}");
    }
    catch (Exception error)
    {
        failures++;
        Console.WriteLine($"FAIL {owner}: {name}: {error.GetType().FullName}: {error.Message}");
    }
}

static void Require(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}
