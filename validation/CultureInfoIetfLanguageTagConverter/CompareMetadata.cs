#:property PublishAot=false
using System.Text.Json.Nodes;
using System.Text.Json;
var canonical = JsonNode.Parse(File.ReadAllText(args[0]))!;
var candidate = JsonNode.Parse(File.ReadAllText(args[1]))!;
var rows = new List<object>();
foreach (var expected in canonical["records"]!.AsArray())
{
    var actual = candidate["records"]!.AsArray().Single(x => x!["type"]!.ToString() == expected!["type"]!.ToString())!;
    var properties = new[] { "assembly", "baseType", "interfaces", "metadataFlags" };
    foreach (var property in properties) Check(expected![property]!.ToJsonString(), actual[property]!.ToJsonString(), expected["type"] + ":" + property);
    foreach (var empty in new[] { "constants", "properties" }) Check(expected![empty]!.ToJsonString(), actual[empty]!.ToJsonString(), expected["type"] + ":" + empty);
    var expectedMethods = expected!["methods"]!.AsArray().OrderBy(x => x!["name"]!.ToString()).ToArray();
    var actualMethods = actual["methods"]!.AsArray().OrderBy(x => x!["name"]!.ToString()).ToArray();
    Check(expectedMethods.Length.ToString(), actualMethods.Length.ToString(), "public/protected method count");
    for (var i = 0; i < expectedMethods.Length; i++)
    {
        foreach (var key in new[] { "name", "flags", "decodedSignature", "parameters", "attributes" }) Check(expectedMethods[i]![key]!.ToJsonString(), actualMethods[i]![key]!.ToJsonString(), expected["type"] + ":method:" + key);
    }
    var expectedAttributes = expected["attributes"]!.AsArray();
    var actualAttributes = actual["attributes"]!.AsArray();
    Check(expectedAttributes.Count.ToString(), actualAttributes.Count.ToString(), "type attribute count");
    foreach (var attribute in expectedAttributes)
    {
        var name = attribute!["name"]!.ToString();
        var corresponding = actualAttributes.Single(x => x!["name"]!.ToString() == name)!;
        foreach (var key in new[] { "constructor", "TypeConstructor" }) Check(attribute[key]!.ToJsonString(), corresponding[key]!.ToJsonString(), "attribute:" + key);
        if (name != "System.ComponentModel.TypeConverterAttribute") Check(attribute["blobHex"]!.ToString(), corresponding["blobHex"]!.ToString(), "attribute payload");
        else
        {
            var c = ReadType(attribute["blobHex"]!.ToString()); var a = ReadType(corresponding["blobHex"]!.ToString()); Check(c, a, "TypeConstructor converter type");
        }
    }
    rows.Add(new { type = expected["type"]!.ToString(), matched = true, methods = expectedMethods.Length, attributes = expectedAttributes.Count });
}
Console.WriteLine(JsonSerializer.Serialize(new { scope = "Canonical 10.0.13 public/protected members, flags, parameter names, declaration NRT attributes and constructor-aware TypeConverterAttribute identity; no body reads", rows }, new JsonSerializerOptions { WriteIndented = true }));
static void Check(string expected, string actual, string description) { if(expected != actual) throw new InvalidOperationException(description + ": expected " + expected + "; actual " + actual); }
static string ReadType(string hex) { using var stream = new MemoryStream(Convert.FromHexString(hex)); using var reader = new BinaryReader(stream); if (reader.ReadUInt16() != 1) throw new InvalidDataException("Attribute prolog"); var first = reader.ReadByte(); var length = first < 128 ? first : ((first & 0x3f) << 8) | reader.ReadByte(); return System.Text.Encoding.UTF8.GetString(reader.ReadBytes(length)).Split(',')[0]; }
