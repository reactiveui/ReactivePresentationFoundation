using ClipboardCsvParityV214;
using System.Text.Json;
using System.Windows;

var backend = new RecordingBackend();
Clipboard.Backend = backend;
var rows = new List<object>();
Check("canonical field binds and returns Csv", CanonicalCsvCalls.CsvName() == "Csv");
string[] names = ["Text", "UnicodeText", "Rich Text Format", "HTML Format", "Csv", "Xaml"];
for (var format = 0; format < names.Length; format++)
{
    foreach (var payload in new[] { "", "a,b\r\n世界,😀", " ", "\t\r\n" })
    {
        backend.Clear();
        Check($"{format}: absent returns empty", CanonicalCsvCalls.Get(format) == string.Empty);
        Check($"{format}: absent is false", !CanonicalCsvCalls.Contains(format));
        CanonicalCsvCalls.Set(payload, format);
        Check($"{format}: exact canonical format", backend.Snapshot.GetFormats(false).SequenceEqual([names[format]]));
        Check($"{format}: preserves payload", Equals(backend.Snapshot.GetData(names[format], false), payload));
        Check($"{format}: available", CanonicalCsvCalls.Contains(format));
        Check($"{format}: exact public roundtrip", CanonicalCsvCalls.Get(format) == payload);
        if (format is 4 or 5)
            Check($"{format}: CSV and Xaml are distinct", !backend.Snapshot.GetDataPresent(names[format == 4 ? 5 : 4], false));
        if (format == 4)
        {
            Check("CSV never aliases plain text", !backend.Snapshot.GetDataPresent("Text") && !backend.Snapshot.GetDataPresent("UnicodeText"));
            Check("CSV remains independent in converted format listing", backend.Snapshot.GetFormats(true).SequenceEqual(["Csv"]));
        }
    }
}
foreach (var invalid in new[] { -1, 6, int.MinValue, int.MaxValue })
{
    ExpectInvalid("SetText invalid", () => CanonicalCsvCalls.Set("payload", invalid));
    ExpectInvalid("SetText empty invalid", () => CanonicalCsvCalls.Set("", invalid));
    ExpectInvalid("GetText invalid", () => _ = CanonicalCsvCalls.Get(invalid));
    ExpectInvalid("ContainsText invalid", () => _ = CanonicalCsvCalls.Contains(invalid));
    ExpectNull("SetText null wins over invalid", () => CanonicalCsvCalls.Set(null!, invalid));
}
ExpectNull("SetText null valid CSV", () => CanonicalCsvCalls.Set(null!, 4));
Console.WriteLine(JsonSerializer.Serialize(new { result = "PASS", scope = "Source public backend injection plus frozen canonical public text calls; no native transport parity claim", rows }, new JsonSerializerOptions { WriteIndented = true }));
void ExpectInvalid(string label, Action call)
{
    var before = backend.Accesses;
    try { call(); throw new InvalidOperationException(label + ": no exception"); }
    catch (System.ComponentModel.InvalidEnumArgumentException error) { Check(label, error.ParamName == "format" && backend.Accesses == before); }
}
void ExpectNull(string label, Action call)
{
    var before = backend.Accesses;
    try { call(); throw new InvalidOperationException(label + ": no exception"); }
    catch (ArgumentNullException error) { Check(label, error.ParamName == "text" && backend.Accesses == before); }
}
void Check(string label, bool pass)
{
    rows.Add(new { label, pass });
    if (!pass) throw new InvalidOperationException(label);
}
sealed class RecordingBackend : IClipboardBackend
{
    public DataObject Snapshot { get; private set; } = new();
    public int Accesses { get; private set; }
    public IDataObject GetDataObject() { Accesses++; return new DataObject(Snapshot); }
    public void SetDataObject(IDataObject data, bool copy)
    {
        Accesses++;
        if (copy) throw new InvalidOperationException("Text setter must use transient publication.");
        Snapshot = new DataObject(data);
    }
    public void Clear() => Snapshot = new();
}
