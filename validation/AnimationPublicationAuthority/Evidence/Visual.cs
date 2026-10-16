using System.Text.Json;
using System.Xml.Linq;
internal static class VisualEvidence
{
    internal static int Run(string before, string after, string output)
    {
        var checks = new List<object>(); var success = true;
        void Check(string name, bool valid) { success &= valid; checks.Add(new { name, valid }); }
        foreach (var (epoch, path, total, failed) in new[] { ("before", before, 2, 1), ("after", after, 161, 0) })
        {
            var document = XDocument.Load(path);
            var counters = document.Descendants().Single(x=>x.Name.LocalName == "Counters");
            Check(epoch+"/counts", (int?)counters.Attribute("total") == total && (int?)counters.Attribute("failed") == failed && (int?)counters.Attribute("passed") == total-failed && (int?)counters.Attribute("notExecuted") == 0);
            var rows = document.Descendants().Where(x=>x.Name.LocalName == "StdOut").SelectMany(x=>x.Value.Split('\n')).Select(x=>x.Trim()).Where(x=>x.StartsWith("{\"reject\":", StringComparison.Ordinal)).ToArray();
            Check(epoch+"/two-real-pixel-observations", rows.Length == 2);
            foreach (var row in rows)
            {
                using var observation = JsonDocument.Parse(row); var root = observation.RootElement;
                var reject = root.GetProperty("reject").GetBoolean();
                Check(epoch+"/"+reject+"/values-pixels", root.GetProperty("rejected").GetBoolean() == reject && root.GetProperty("cached").GetDouble() == (reject ? .25 : .8) && root.GetProperty("fresh").GetDouble() == (reject ? .25 : .8) && root.GetProperty("alpha").GetInt32() == (reject ? 64 : 204) && root.GetProperty("red").GetInt32() == 255 && !root.GetProperty("nativeWpfExecuted").GetBoolean());
                var error = root.GetProperty("outerError");
                Check(epoch+"/"+reject+"/exception", epoch == "before" && !reject ? error.GetString() == "Collection was modified; enumeration operation may not execute." : error.ValueKind == JsonValueKind.Null);
            }
        }
        using (var file = new FileStream(output, FileMode.CreateNew)) JsonSerializer.Serialize(file, new { success, scope = "Same frozen actual Skia actor, public DoubleAnimationBase custom callback, SolidColorBrush.Opacity and retained DrawingVisual. Before pixels already reflect the accepted inner producer; the defect is its obsolete outer enumeration exception. No native WPF execution.", checks }, new JsonSerializerOptions { WriteIndented = true });
        Console.WriteLine("Retained actual-opacity pixel proof: success="+success);
        return success ? 0 : 1;
    }
}
