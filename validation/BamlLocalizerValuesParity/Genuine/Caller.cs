using System.Text.Json;
using System.Windows;
using System.Windows.Markup.Localizer;

public static class Caller
{
    public static string Observe()
    {
        var rows = new List<object>();
        Record(rows, "resource-default", () => Snapshot(new BamlLocalizableResource()));
        var resources = new List<BamlLocalizableResource>();
        foreach (var content in new string?[] { null, "", "text", "Text", "a\0b", "😀" })
        foreach (var comments in new string?[] { null, "", "comment" })
        foreach (var category in new[] { -1, 0, 1, 15, 17, int.MaxValue })
        foreach (var modifiable in new[] { false, true })
        foreach (var readable in new[] { false, true })
        {
            var c = content; var m = comments; var cat = category; var mod = modifiable; var read = readable;
            Record(rows, $"resource-ctor:{resources.Count}:{JsonSerializer.Serialize(new object?[] { c, m, cat, mod, read })}", () =>
            {
                var resource = new BamlLocalizableResource(c!, m!, (LocalizationCategory)cat, mod, read);
                resources.Add(resource);
                return Snapshot(resource);
            });
        }
        BamlLocalizableResource[] values = [new(), new(), new(null!, null!, LocalizationCategory.None, true, true), new("", "", LocalizationCategory.None, true, true), new("text", "comment", LocalizationCategory.Text, true, false), new("text", "comment", LocalizationCategory.Text, true, false), new DerivedResource("text", "comment", LocalizationCategory.Text, true, false), new("other", "comment", LocalizationCategory.Text, true, false), new("text", "other", LocalizationCategory.Text, true, false), new("text", "comment", LocalizationCategory.Title, true, false), new("text", "comment", LocalizationCategory.Text, false, false), new("text", "comment", LocalizationCategory.Text, true, true)];
        for (var i = 0; i < values.Length; i++)
        {
            var r = values[i];
            Record(rows, $"resource-special:{i}", () => new { nullEqual = r!.Equals(null), wrongEqual = r!.Equals(new object()), self = r!.Equals(r), snapshot = Snapshot(r!) });
            for (var j = 0; j < values.Length; j++)
            {
                var other = values[j];
                Record(rows, $"resource-equality:{i}:{j}", () => new { equal = r!.Equals(other), reverse = other!.Equals(r), hashEqual = r.GetHashCode() == other.GetHashCode() });
            }
        }
        var mutable = new BamlLocalizableResource();
        Record(rows, "resource-mutate", () => { mutable.Content = "changed"; mutable.Comments = "note"; mutable.Category = (LocalizationCategory)(-3); mutable.Modifiable = false; mutable.Readable = false; return Snapshot(mutable); });
        Record(rows, "resource-mutate-null", () => { mutable.Content = null!; mutable.Comments = null!; return Snapshot(mutable); });
        Record(rows, "resource-dictionary", () => { var d = new Dictionary<BamlLocalizableResource, int> { [values[4]] = 7 }; return new { d.Count, duplicate = d[values[5]], derived = d[values[6]] }; });
        Record(rows, "element-pure-default", () => new { new ElementLocalizability().FormattingTag });
        Record(rows, "element-pure-null-constructor", () => new { new ElementLocalizability(null!, null!).FormattingTag });
        Record(rows, "resolver-pure", () => { BamlLocalizabilityResolver r = new Resolver(); return new { assembly = r.ResolveAssemblyFromClass(null!), formatting = r.ResolveFormattingTagToClass("b") }; });
        Record(rows, "element-default", () => ElementSnapshot(new ElementLocalizability()));
        Record(rows, "element-null-null", () => ElementSnapshot(new ElementLocalizability(null!, null!)));
        Record(rows, "element-values", () => { var attr = new LocalizabilityAttribute(LocalizationCategory.Text); var e = new ElementLocalizability("b", attr); var before = ElementSnapshot(e); e.FormattingTag = null!; e.Attribute = null!; return new { before, after = ElementSnapshot(e), same = ReferenceEquals(attr, new ElementLocalizability("", attr).Attribute) }; });
        Record(rows, "element-derived", () => ElementSnapshot(new DerivedElement()));
        Record(rows, "resolver", () => { BamlLocalizabilityResolver r = new Resolver(); return new { element = ElementSnapshot(r.GetElementLocalizability(null!, "Class")), property = r.GetPropertyLocalizability("asm", null!, "prop").Category, assembly = r.ResolveAssemblyFromClass(null!), formatting = r.ResolveFormattingTagToClass("b") }; });
        return JsonSerializer.Serialize(rows);
    }
    static object Snapshot(BamlLocalizableResource r) => new { r.Content, r.Comments, category = (int)r.Category, r.Modifiable, r.Readable, hash = r.GetHashCode(), stable = r.GetHashCode() == r.GetHashCode(), contentHash = r.Content?.GetHashCode(), commentsHash = r.Comments?.GetHashCode() };
    static object ElementSnapshot(ElementLocalizability e) => new { e.FormattingTag, category = e.Attribute is null ? (int?)null : (int)e.Attribute.Category, readability = e.Attribute is null ? (int?)null : (int)e.Attribute.Readability, modifiability = e.Attribute is null ? (int?)null : (int)e.Attribute.Modifiability };
    static void Record(List<object> rows, string key, Func<object> action)
    {
        try { rows.Add(new { key, result = action() }); }
        catch (Exception e) { var causes = new List<object>(); for (Exception? current = e; current is not null; current = current.InnerException) causes.Add(new { exception = current.GetType().FullName, parameter = (current as ArgumentException)?.ParamName, current.Message }); rows.Add(new { key, failure = causes }); }
    }
    sealed class DerivedResource(string content, string comments, LocalizationCategory category, bool modifiable, bool readable) : BamlLocalizableResource(content, comments, category, modifiable, readable);
    sealed class DerivedElement : ElementLocalizability;
    sealed class Resolver : BamlLocalizabilityResolver
    {
        public override ElementLocalizability GetElementLocalizability(string assembly, string className) => new("b", new LocalizabilityAttribute(LocalizationCategory.Text));
        public override LocalizabilityAttribute GetPropertyLocalizability(string assembly, string className, string property) => new(LocalizationCategory.Label);
        public override string ResolveAssemblyFromClass(string className) => "assembly";
        public override string ResolveFormattingTagToClass(string formattingTag) => "Class";
    }
}
