using System.Text.Json;
var actual = Calls.Run();
Console.WriteLine(JsonSerializer.Serialize(actual, new JsonSerializerOptions { WriteIndented = true }));
if (args.Length > 0)
{
    var expected = JsonSerializer.Deserialize<string[]>(File.ReadAllText(args[0]))!;
    var receipt = ObservationComparison.Compare(expected, actual);
    if (args.Length > 1) File.WriteAllText(args[1], JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true }));
}
if (args.Length > 2)
{
    var expected = JsonSerializer.Deserialize<string[]>(File.ReadAllText(args[2]))!;
    var inheritance = InheritanceCalls.Run();
    if (args.Length > 3) File.WriteAllText(args[3], JsonSerializer.Serialize(inheritance, new JsonSerializerOptions { WriteIndented = true }));
    if (!expected.SequenceEqual(inheritance)) throw new InvalidOperationException(string.Join("\n", expected.Zip(inheritance).Where(pair => pair.First != pair.Second).Select(pair => "Expected " + pair.First + "\nActual " + pair.Second)));
}
