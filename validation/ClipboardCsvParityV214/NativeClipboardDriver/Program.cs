using System.Text.Json;
using System.Windows;
using RPF.Platform.Rust;

// Root must use a real OS clipboard session and actual native library. No FFI replacement.
if (args.Length != 2 || args[0] is not ("write" or "read")) throw new ArgumentException("Expected write|read and nonce.");
var backend = new RustClipboardBackend();
string[] textFormats = ["UnicodeText", "Rich Text Format", "HTML Format", "Csv", "Xaml"];
var payloads = textFormats.ToDictionary(name => name, name => name switch
{
    "Rich Text Format" => "{\\rtf1 " + args[1] + "}",
    "HTML Format" => "<b>" + args[1] + "</b>",
    "Xaml" => "<FlowDocument>" + args[1] + "</FlowDocument>",
    _ => args[1] + ",世界,😀\r\n \t\r\n",
});
byte[] binary = [0, 1, 128, 255];
if (args[0] == "write")
{
    // Exercises the Text alias's true whitelist path through genuine native publication.
    backend.SetDataObject(new DataObject("Text", args[1]), false);
    var unsupported = new DataObject("application/x-rpf-csv-parity-unsupported", "not a registered text format");
    try { backend.SetDataObject(unsupported, false); throw new InvalidOperationException("Unknown string format unexpectedly accepted."); }
    catch (NotSupportedException) { }
    var data = new DataObject();
    foreach (var pair in payloads) data.SetData(pair.Key, pair.Value, false);
    data.SetData("application/x-rpf-csv-parity-binary", binary, false);
    backend.SetDataObject(data, false);
    Console.WriteLine("READY");
    Console.Out.Flush();
    if (Console.ReadLine() != "RELEASE") throw new InvalidOperationException("Reader must release owner after successful OS transfer.");
}
else
{
    var actual = backend.GetDataObject();
    foreach (var pair in payloads)
    {
        if (actual.GetData(pair.Key, false) is not string text || text != pair.Value)
            throw new InvalidOperationException($"{pair.Key}: expected exact string payload including whitespace and Unicode.");
    }
    if (actual.GetData("application/x-rpf-csv-parity-binary", false) is not byte[] bytes || !bytes.SequenceEqual(binary))
        throw new InvalidOperationException("Unknown binary format must stay byte[].");
    Console.WriteLine(JsonSerializer.Serialize(new { result = "PASS", formats = textFormats, scope = "Actual managed backend -> native FFI -> OS clipboard -> independent reader process" }));
}
