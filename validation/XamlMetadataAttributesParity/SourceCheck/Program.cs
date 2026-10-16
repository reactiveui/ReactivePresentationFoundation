using System.Text.Json;
Console.WriteLine(JsonSerializer.Serialize(Calls.Run(), new JsonSerializerOptions { WriteIndented = true }));
