using System.Xaml;
using System.Text.Json;

public static class Calls
{
    public static string Observe()
    {
        var rows = new List<object>();
        var original = new XamlWriterSettings();
        rows.Add(Describe("default", original));
        rows.Add(Describe("copy", new XamlWriterSettings(original)));
        rows.Add(Describe("copy-of-copy", new XamlWriterSettings(new XamlWriterSettings(original))));
        try
        {
            rows.Add(Describe("null-copy", new XamlWriterSettings(null!)));
        }
        catch (Exception error)
        {
            rows.Add(new { name = "null-copy", error = error.GetType().FullName, parameter = (error as ArgumentException)?.ParamName });
        }

        var derived = new DerivedSettings { Marker = "retained" };
        var copiedBase = new XamlWriterSettings(derived);
        var copiedDerived = new DerivedSettings(derived);
        var nullDerived = new DerivedSettings(null!);
        rows.Add(new { name = "inheritance", baseType = typeof(DerivedSettings).BaseType!.FullName, derived.Marker, baseCopyType = copiedBase.GetType().FullName, derivedCopyMarker = copiedDerived.Marker, nullDerivedMarker = nullDerived.Marker });
        rows.Add(new { name = "identity", copyIsDistinct = !ReferenceEquals(original, new XamlWriterSettings(original)), defaultIsDistinct = !ReferenceEquals(original, new XamlWriterSettings()), baseCopyIsDistinct = !ReferenceEquals(derived, copiedBase), baseCopyRetainsDerived = copiedBase is DerivedSettings });
        return JsonSerializer.Serialize(rows);
    }

    private static object Describe(string name, XamlWriterSettings value) => new { name, type = value.GetType().FullName };

    public sealed class DerivedSettings : XamlWriterSettings
    {
        public DerivedSettings() { }
        public DerivedSettings(XamlWriterSettings settings) : base(settings) { }
        public string? Marker { get; set; }
    }
}
