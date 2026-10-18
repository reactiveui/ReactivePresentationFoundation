using System.Text.Json.Nodes;

if (args.Length != 2)
{
    Console.Error.WriteLine("Use: VerifyReferenceProjection reference.json candidate-reference.json");
    return 2;
}

var reference = JsonNode.Parse(File.ReadAllText(args[0]))!["contract"]!;
var candidate = JsonNode.Parse(File.ReadAllText(args[1]))!["contract"]!.DeepClone();
var expectedNames = new HashSet<string>(StringComparer.Ordinal)
{
    "get_TargetKeyTipScope",
    "set_TargetKeyTipScope",
};
var removedRows = 0;
var observedNames = new HashSet<string>(StringComparer.Ordinal);

void VerifyAndRemove(JsonNode method)
{
    var name = method["Name"]!.GetValue<string>();
    if (!expectedNames.Contains(name))
    {
        return;
    }

    var attributes = method["attributes"]!.AsArray();
    if (attributes.Count != 1 ||
        attributes[0]!["type"]!.GetValue<string>() != "System.Runtime.CompilerServices.CompilerGeneratedAttribute" ||
        attributes[0]!["constructor"]!.GetValue<string>() != "System.Void .ctor()" ||
        attributes[0]!["arguments"]!.AsArray().Count != 0 ||
        attributes[0]!["named"]!.AsArray().Count != 0)
    {
        throw new InvalidDataException($"Unexpected candidate attribute payload on {name}.");
    }

    attributes.Clear();
    observedNames.Add(name);
    removedRows++;
}

foreach (var method in candidate["methods"]!.AsArray())
{
    VerifyAndRemove(method!);
}

foreach (var property in candidate["properties"]!.AsArray())
{
    foreach (var accessor in property!["accessors"]!.AsArray())
    {
        VerifyAndRemove(accessor!);
    }
}

var normalizedEqual = JsonNode.DeepEquals(reference, candidate);
var passed = removedRows == 4 && observedNames.SetEquals(expectedNames) && normalizedEqual;
Console.WriteLine($$"""
{
  "passed": {{passed.ToString().ToLowerInvariant()}},
  "rawEqual": false,
  "normalizedEqual": {{normalizedEqual.ToString().ToLowerInvariant()}},
  "expectedDistinctAccessorDifferences": {{expectedNames.Count}},
  "duplicatedExtractionRowsRemoved": {{removedRows}},
  "accessors": ["get_TargetKeyTipScope", "set_TargetKeyTipScope"],
  "scope": "Diagnostic only: preserves the raw failure and removes exactly the two compiler-generated accessor attributes duplicated in method and property views."
}
""");
return passed ? 0 : 1;
