using System.Text.Json;
using System.Text.Json.Nodes;

var records = JsonNode.Parse(File.ReadAllText(args[0]))!["records"]!.AsArray();
var differences = new List<object>();
var count = 0;
foreach (var name in new[] { "System.Windows.PointConverter", "System.Windows.Converters.PointValueSerializer" })
{
    var reference = records.Single(record => record!["type"]!.GetValue<string>() == name && record["path"]!.GetValue<string>().Contains("app.ref/", StringComparison.Ordinal))!;
    var product = records.Single(record => record!["type"]!.GetValue<string>() == name && record["assembly"]!.GetValue<string>() == "RPF.WindowsBase")!;
    var expected = Shape(reference);
    var actual = Shape(product);
    if (!JsonNode.DeepEquals(expected, actual)) differences.Add(new { type=name, expected,actual });
    count++;
}
var pointRef = records.Single(record => record!["type"]!.GetValue<string>() == "System.Windows.Point" && record["path"]!.GetValue<string>().Contains("app.ref/", StringComparison.Ordinal))!;
var pointProduct = records.Single(record => record!["type"]!.GetValue<string>() == "System.Windows.Point" && record["assembly"]!.GetValue<string>() == "RPF.WindowsBase")!;
JsonNode Attributes(JsonNode record) => new JsonArray(record["attributes"]!.AsArray().Where(attribute => attribute!["name"]!.GetValue<string>() is "System.ComponentModel.TypeConverterAttribute" or "System.Windows.Markup.ValueSerializerAttribute").Select(attribute=>attribute!.DeepClone()).ToArray());
if (!JsonNode.DeepEquals(Attributes(pointRef),Attributes(pointProduct))) differences.Add(new { type="System.Windows.Point discovery attributes",expected=Attributes(pointRef),actual=Attributes(pointProduct) });
Console.WriteLine(JsonSerializer.Serialize(new { completeConverterSerializerDeclarations=count,pointDiscoveryAttributes=true,passed=differences.Count==0,differences },new JsonSerializerOptions {WriteIndented=true}));
Environment.ExitCode=differences.Count==0 ? 0 : 1;
static JsonNode Shape(JsonNode record)
{
    var methods=record["methods"]!.AsArray().Select(method => { var copy=method!.DeepClone();copy.AsObject().Remove("signature"); return copy; }).OrderBy(method=>method["name"]!.GetValue<string>(),StringComparer.Ordinal).ThenBy(method=>method["decodedSignature"]!.ToJsonString(),StringComparer.Ordinal).ToArray();
    return new JsonObject { ["type"]=record["type"]!.DeepClone(),["baseType"]=record["baseType"]!.DeepClone(),["metadataFlags"]=record["metadataFlags"]!.DeepClone(),["interfaces"]=record["interfaces"]!.DeepClone(),["attributes"]=record["attributes"]!.DeepClone(),["methods"]=new JsonArray(methods) };
}
