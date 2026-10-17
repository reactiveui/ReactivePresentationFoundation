using System.Text.Json;
File.WriteAllText(args[0], JsonSerializer.Serialize(Scenarios.Run(), new JsonSerializerOptions { WriteIndented = true }));
