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
    var expectedMethods = expected!["methods"]!.AsArray().OrderBy(x => x!["name"]!.ToString()).ToArray();
    var actualMethods = actual["methods"]!.AsArray().OrderBy(x => x!["name"]!.ToString()).ToArray();
    Check(expectedMethods.Length.ToString(), actualMethods.Length.ToString(), "public/protected method count");
    for (var i = 0; i < expectedMethods.Length; i++)
    {
        foreach (var key in new[] { "name", "flags", "decodedSignature", "parameters", "attributes" }) Check(expectedMethods[i]![key]!.ToJsonString(), actualMethods[i]![key]!.ToJsonString(), expected["type"] + ":method:" + key);
    }
    var expectedProperties = expected["properties"]!.AsArray().OrderBy(x => x!["name"]!.ToString()).ToArray();
    var actualProperties = actual["properties"]!.AsArray().OrderBy(x => x!["name"]!.ToString()).ToArray();
    Check(expectedProperties.Length.ToString(), actualProperties.Length.ToString(), "property count");
    for (var i = 0; i < expectedProperties.Length; i++)
    {
        foreach (var key in new[] { "name", "attributes" }) Check(expectedProperties[i]![key]!.ToJsonString(), actualProperties[i]![key]!.ToJsonString(), "property:" + key);
        foreach (var accessor in new[] { "getter", "setter" })
        {
            var e = expectedProperties[i]![accessor]; var a = actualProperties[i]![accessor];
            if (e is null || a is null) Check((e is null).ToString(), (a is null).ToString(), "property:" + accessor);
            else foreach (var key in new[] { "name", "flags", "parameters", "attributes" }) Check(e[key]!.ToJsonString(), a[key]!.ToJsonString(), "property:" + accessor + ":" + key);
        }
    }
    Check(expected["constants"]!.ToJsonString(), actual["constants"]!.ToJsonString(), "public constants");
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
    rows.Add(new { type = expected["type"]!.ToString(), matched = true, methods = expectedMethods.Length, properties = expectedProperties.Length, interfaces = expected["interfaces"]!.AsArray().Count, attributes = expectedAttributes.Count });
}
Console.WriteLine(JsonSerializer.Serialize(new { scope = "Canonical 10.0.13 public/protected members, properties/accessors, interfaces, flags, parameter names, declaration NRT attributes and constructor-aware TypeConverterAttribute identity; no body reads", rows }, new JsonSerializerOptions { WriteIndented = true }));
static void Check(string expected, string actual, string description) { if(expected != actual) throw new InvalidOperationException(description + ": expected " + expected + "; actual " + actual); }
static string ReadType(string hex) { using var stream = new MemoryStream(Convert.FromHexString(hex)); using var reader = new BinaryReader(stream); if (reader.ReadUInt16() != 1) throw new InvalidDataException("Attribute prolog"); var first = reader.ReadByte(); var length = first < 128 ? first : ((first & 0x3f) << 8) | reader.ReadByte(); return System.Text.Encoding.UTF8.GetString(reader.ReadBytes(length)).Split(',')[0]; }
