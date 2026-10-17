using RPF.Platform.Rust;
using System.Windows;

internal static class NativePayload
{
    internal static readonly string[] Names = ["UnicodeText", "Rich Text Format", "HTML Format", "Csv", "Xaml"];
    internal static Dictionary<string, string> Text(string nonce) => Names.ToDictionary(name => name, name => name switch
    {
        "Rich Text Format" => "{\\rtf1 " + nonce + "}",
        "HTML Format" => "<b>" + nonce + "</b>",
        "Xaml" => "<FlowDocument>" + nonce + "</FlowDocument>",
        _ => nonce + ",世界,😀\r\n \t\r\n",
    });
    internal static void Write(RustClipboardBackend backend, string nonce)
    {
        // Each public call crosses actual FFI. Text covers the first true short-circuit path.
        backend.SetDataObject(new DataObject("Text", nonce), false);
        try { backend.SetDataObject(new DataObject("application/x-rpf-csv-unsupported", "unsupported string"), false); throw new InvalidOperationException("Unknown strings must reject."); }
        catch (NotSupportedException) { }
        var data = new DataObject();
        foreach (var pair in Text(nonce)) data.SetData(pair.Key, pair.Value, false);
        data.SetData("application/x-rpf-csv-binary", new byte[] { 0, 1, 128, 255 }, false);
        backend.SetDataObject(data, false);
    }
    internal static void Read(RustClipboardBackend backend, string nonce)
    {
        var actual = backend.GetDataObject();
        foreach (var pair in Text(nonce)) Guard.Require(actual.GetData(pair.Key, false) is string text && text == pair.Value, pair.Key + ": exact Unicode/whitespace string required after actual FFI decode.");
        Guard.Require(actual.GetData("application/x-rpf-csv-binary", false) is byte[] bytes && bytes.SequenceEqual(new byte[] { 0, 1, 128, 255 }), "Unknown binary must remain exact byte[].");
    }
}
