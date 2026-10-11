using System.Text.Json;
using RPF.Designer.Host;

// Line-delimited JSON protocol: one request object per stdin line, one response object per stdout line.
// All work runs on this thread so UI objects keep a single thread affinity.
var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = false };
var output = new StreamWriter(Console.OpenStandardOutput(), new System.Text.UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
System.Windows.Media.TextServices.Measurer = new RPF.Wpf.Skia.SkiaTextMeasurer();
var imageDecoder = new RPF.Wpf.Skia.SkiaImageDecoder();
System.Windows.Media.ImageServices.Decoder = imageDecoder;
System.Windows.Media.ImageServices.PngEncoder = imageDecoder;
var session = new DesignerSession();
var capabilities = Metadata.GetCapabilities();
output.WriteLine(JsonSerializer.Serialize(new { ready = true, version = "1.1", platform = capabilities.Platform, supported = capabilities.Supported }, options));

while (Console.In.ReadLine() is { } line)
{
    if (string.IsNullOrWhiteSpace(line))
    {
        continue;
    }

    RenderResponse response;
    try
    {
        var request = JsonSerializer.Deserialize<RenderRequest>(line, options)
            ?? throw new InvalidDataException("Empty request.");
        if (request.Command == "shutdown")
        {
            break;
        }

        response = session.Handle(request);
    }
    catch (Exception error)
    {
        response = new RenderResponse { Ok = false, Diagnostics = [new Diagnostic("error", error.Message, 1, 1)] };
    }

    output.WriteLine(JsonSerializer.Serialize(response, options));
}
