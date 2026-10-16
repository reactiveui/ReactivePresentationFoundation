using System.Text.Json;
var expected = JsonSerializer.Deserialize<string[]>(File.ReadAllText(args[0]))!;
var actual = Calls.Run();
Console.WriteLine(JsonSerializer.Serialize(actual, new JsonSerializerOptions { WriteIndented = true }));
if (!expected.SequenceEqual(actual))
{
    foreach (var pair in expected.Zip(actual).Where(p => p.First != p.Second)) Console.Error.WriteLine(pair.First + "\n" + pair.Second);
    Environment.ExitCode = 1;
}
