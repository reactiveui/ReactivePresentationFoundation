using System.IO;
using System.Text.Json;

string output = args.Length > 0 ? args[0] : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "genuine-observations.json"));
File.WriteAllText(output, JsonSerializer.Serialize(Scenarios.Run(), new JsonSerializerOptions { WriteIndented = true }));
