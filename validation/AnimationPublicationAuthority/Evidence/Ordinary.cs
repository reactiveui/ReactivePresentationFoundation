using System.Text.Json;
internal static class OrdinaryEvidence
{
    internal static int Run(string before, string after, string output)
    {
        var checks = new List<object>(); var success = true;
        void Check(string name, bool valid) { success &= valid; checks.Add(new { name, valid }); }
        foreach (var (mode, expected) in new[] { ("construction",120), ("get-value",0), ("coerce",48), ("current",104), ("depth-64",3072), ("allocation-control",4120) })
        {
            foreach (var (epoch, directory) in new[] { ("before",before), ("after",after) })
            {
                using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory,mode+".json")));
                var root = document.RootElement.GetProperty("result");
                Check(epoch+"/"+mode, root.GetProperty("bytesPerOperation").GetDouble() == expected && root.GetProperty("sameThread").GetBoolean() && root.GetProperty("publicationStackBytes").GetInt32() == 88 && root.GetProperty("frameShallowBytes").GetInt64() == 48 && root.GetProperty("currentRequestShallowBytes").GetInt64() == 56 && root.GetProperty("sourceStampStackBytes").GetInt32() == 24 && File.ReadAllText(Path.Combine(directory,mode+".exit")).Trim() == "0");
            }
        }
        using (var file = new FileStream(output, FileMode.CreateNew)) JsonSerializer.Serialize(file, new { success, checks }, new JsonSerializerOptions { WriteIndented = true });
        Console.WriteLine("Unchanged ordinary DO costs/frame/layout gates: success="+success);
        return success ? 0 : 1;
    }
}
