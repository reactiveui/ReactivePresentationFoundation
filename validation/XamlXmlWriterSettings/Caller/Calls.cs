using System.Text.Json;
using System.Xaml;

public static class Calls
{
    public static string Observe()
    {
        var rows = new List<object>();
        var original = new XamlXmlWriterSettings();
        rows.Add(Describe("default", original));
        rows.Add(Describe("default-copy", original.Copy()));
        foreach (var assumeValidInput in new[] { false, true })
        {
            foreach (var closeOutput in new[] { false, true })
            {
                original.AssumeValidInput = assumeValidInput;
                original.CloseOutput = closeOutput;
                rows.Add(Describe("set", original));
                rows.Add(Describe("set-copy", original.Copy()));
            }
        }

        original.AssumeValidInput = false;
        original.CloseOutput = false;
        rows.Add(Describe("reset", original));
        original.AssumeValidInput = true;
        original.CloseOutput = true;
        rows.Add(Describe("fresh-after-mutating-other", new XamlXmlWriterSettings()));
        var derived = new DerivedSettings { AssumeValidInput = true, CloseOutput = true, Marker = "derived" };
        rows.Add(Describe("derived", derived));
        var derivedCopy = derived.Copy();
        rows.Add(Describe("derived-copy", derivedCopy));
        rows.Add(new { name = "copy-derived-state", marker = (derivedCopy as DerivedSettings)?.Marker, distinct = !ReferenceEquals(derived, derivedCopy), sharedItems = ReferenceEquals(derived.Items, (derivedCopy as DerivedSettings)?.Items) });
        var originalCopy = original.Copy();
        original.AssumeValidInput = false;
        original.CloseOutput = false;
        rows.Add(Describe("copy-after-mutating-source", originalCopy));
        originalCopy.AssumeValidInput = false;
        originalCopy.CloseOutput = false;
        rows.Add(Describe("copy-after-mutating-copy", originalCopy));
        rows.Add(Describe("source-after-mutating-copy", original));
        rows.Add(new { name = "base-copy", type = new XamlWriterSettings(original).GetType().FullName, nullType = new XamlWriterSettings(null!).GetType().FullName, derivedBaseCopyType = new XamlWriterSettings(derived).GetType().FullName, derived.Marker });
        XamlWriterSettings baseReference = original;
        rows.Add(new { name = "identity", assignable = ReferenceEquals(baseReference, original), distinct = !ReferenceEquals(original, new XamlXmlWriterSettings()), baseType = typeof(XamlXmlWriterSettings).BaseType!.FullName });
        XamlXmlWriterSettings? nullSettings = null;
        try
        {
            rows.Add(new { name = "null-property", value = nullSettings!.CloseOutput });
        }
        catch (Exception error)
        {
            rows.Add(new { name = "null-property", error = error.GetType().FullName });
        }

        try
        {
            _ = nullSettings!.Copy();
        }
        catch (Exception error)
        {
            rows.Add(new { name = "null-copy", error = error.GetType().FullName });
        }

        return JsonSerializer.Serialize(rows);
    }

    private static object Describe(string name, XamlXmlWriterSettings value) => new { name, type = value.GetType().FullName, value.AssumeValidInput, value.CloseOutput };

    public sealed class DerivedSettings : XamlXmlWriterSettings
    {
        public string? Marker { get; set; }
        public List<int> Items { get; } = [1];
    }
}
