using System.Text.Json.Nodes;

if (args.Length != 4) throw new ArgumentException("Supply reference metadata, source metadata, oracle observations and source observations.");
var reference = Read(args[0]);
var source = Read(args[1]);
var expected = reference["records"]![0]!.DeepClone();
var actual = source["records"]![0]!.DeepClone();
foreach (var record in new[] { expected, actual })
{
    record.AsObject().Remove("path");
    record.AsObject().Remove("sha256");
}
Require(JsonNode.DeepEquals(expected, actual), "Public/protected declarations differ.");
foreach (var metadata in new[] { reference, source })
{
    foreach (var scope in metadata["scopes"]!.AsArray())
    {
        foreach (var target in new[] { "assemblyAttributes", "moduleAttributes" })
            Require(!scope![target]!.AsArray().Any(a => a!["name"]!.GetValue<string>() is "System.Runtime.CompilerServices.NullableAttribute" or "System.Runtime.CompilerServices.NullableContextAttribute"), "Unexpected nullable context.");
    }
}
var oracle = Read(args[2])["rows"]!;
var observations = Read(args[3])["rows"]!;
// Runtime 10.0.12 is annotated; canonical reference 10.0.13 has oblivious declarations.
foreach (var rows in new[] { oracle, observations })
{
    var declaration = rows.AsArray().Last()!;
    var genuine = ReferenceEquals(rows, oracle);
    Require(declaration["nameNrt"]!.GetValue<string>() == (genuine ? "Nullable" : "Unknown"), "Name nullability differs.");
    Require(declaration["parameterNrt"]!.GetValue<string>() == (genuine ? "Nullable" : "Unknown"), "Parameter nullability differs.");
    Require(declaration["typeIdNrt"]!.GetValue<string>() == (genuine ? "NotNull" : "Unknown"), "TypeId nullability differs.");
    declaration.AsObject().Remove("nameNrt");
    declaration.AsObject().Remove("parameterNrt");
    declaration.AsObject().Remove("typeIdNrt");
}
Require(JsonNode.DeepEquals(oracle, observations), "Observable behavior differs.");
Console.WriteLine("PASS: exact public/protected declaration metadata, effective canonical NRT and managed oracle behavior; runtime/reference NRT version distinction verified.");

static JsonNode Read(string path) => JsonNode.Parse(File.ReadAllText(path))!;
static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}
