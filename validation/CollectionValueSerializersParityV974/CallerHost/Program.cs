using System.Text.Json;
var rows = Scenarios.Run();
Console.WriteLine(JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true }));
if (args.Length > 0) File.WriteAllText(args[0], JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true }));
