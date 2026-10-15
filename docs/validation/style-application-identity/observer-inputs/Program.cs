using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

var rows = new List<object>();
string[] cases = ["explicit equal chain", "implicit equal chain", "content equal chain", "explicit throwing hash", "implicit throwing hash"];
var selectedCases = args.Length == 0 ? cases : cases.Where(name => string.Equals(name, args[0], StringComparison.Ordinal)).ToArray();
if (args.Length > 1 || selectedCases.Length == 0)
{
    throw new ArgumentException("Supply exactly one known case name, or omit the argument for the original sequential observer.");
}

foreach (var name in selectedCases)
{
    EqualStyle? inherited = null;
    EqualStyle? derived = null;
    try
    {
        bool passed;
        if (name == "content equal chain")
        {
            inherited = new EqualStyle(typeof(Run));
            inherited.Setters.Add(new Setter(TextElement.FontSizeProperty, 42d));
            inherited.Setters.Add(new Setter(TextElement.ForegroundProperty, Brushes.Red));
            derived = new EqualStyle(typeof(Run)) { BasedOn = inherited };
            derived.Setters.Add(new Setter(TextElement.FontSizeProperty, 56d));
            var content = new Run("identity") { Style = derived };
            passed = content.FontSize == 56d && ReferenceEquals(content.Foreground, Brushes.Red);
        }
        else if (name.Contains("throwing", StringComparison.Ordinal))
        {
            var style = new HashFailureStyle(typeof(Border));
            style.Setters.Add(new Setter(FrameworkElement.WidthProperty, 42d));
            var element = new Border();
            if (name.StartsWith("implicit", StringComparison.Ordinal)) element.Resources[typeof(Border)] = style;
            else element.Style = style;
            passed = element.Width == 42d && style.IsSealed;
        }
        else
        {
            inherited = new EqualStyle(typeof(Border));
            inherited.Setters.Add(new Setter(FrameworkElement.WidthProperty, 42d));
            inherited.Setters.Add(new Setter(FrameworkElement.HeightProperty, 10d));
            derived = new EqualStyle(typeof(Border)) { BasedOn = inherited };
            derived.Setters.Add(new Setter(FrameworkElement.WidthProperty, 56d));
            var element = new Border();
            if (name.StartsWith("implicit", StringComparison.Ordinal)) element.Resources[typeof(Border)] = derived;
            else element.Style = derived;
            passed = element.Width == 56d && element.Height == 10d;
        }

        rows.Add(new { name, passed, hashCalls = (inherited?.HashCalls ?? 0) + (derived?.HashCalls ?? 0), crossStyleEqualityCalls = (inherited?.CrossCalls ?? 0) + (derived?.CrossCalls ?? 0), scope = "Actual public property outcomes; DP self-equality is allowed." });
    }
    catch (Exception failure)
    {
        rows.Add(new { name, passed = false, exceptionType = failure.GetType().FullName, failure.Message, hashCalls = (inherited?.HashCalls ?? 0) + (derived?.HashCalls ?? 0), crossStyleEqualityCalls = (inherited?.CrossCalls ?? 0) + (derived?.CrossCalls ?? 0) });
    }
}

var product = typeof(Style).Assembly.Location;
Console.WriteLine(JsonSerializer.Serialize(new
{
    framework = RuntimeInformation.FrameworkDescription,
    product,
    productSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(product))),
    scope = "Portable behavioral observer, compiled from RPF references; not a genuine WPF fixture or native WPF execution. No performance measurement. Same compiled observer must be reused before/after.",
    rows,
}, new JsonSerializerOptions { WriteIndented = true }));

sealed class EqualStyle(Type type) : Style(type)
{
    internal int HashCalls { get; private set; }
    internal int CrossCalls { get; private set; }
    public override bool Equals(object? other)
    {
        if (other is Style && !ReferenceEquals(this, other)) CrossCalls++;
        return other is Style;
    }
    public override int GetHashCode() { HashCalls++; return 0; }
}

sealed class HashFailureStyle(Type type) : Style(type)
{
    public override int GetHashCode() => throw new InvalidOperationException("User hashing is not style graph identity.");
}
