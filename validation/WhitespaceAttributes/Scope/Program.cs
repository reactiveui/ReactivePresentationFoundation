// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

var product = Path.GetFullPath(args[0]);
var pdb = Path.ChangeExtension(product, ".pdb");
using var peStream = File.OpenRead(product);
using var pe = new PEReader(peStream);
var metadata = pe.GetMetadataReader();
using var pdbStream = File.OpenRead(pdb);
using var provider = MetadataReaderProvider.FromPortablePdbStream(pdbStream);
var debug = provider.GetMetadataReader();
var coverage = XDocument.Load(args[1]);
var sources = new List<object>();
foreach (var name in new[] { "XmlLangPropertyAttribute", "TrimSurroundingWhitespaceAttribute", "WhitespaceSignificantCollectionAttribute" })
{
    var source = Path.GetFullPath(Path.Combine(args[2], "src/RPF.System.Xaml/Markup", name + ".cs"));
    var handles = metadata.TypeDefinitions.Where(handle =>
    {
        var type = metadata.GetTypeDefinition(handle);
        return metadata.GetString(type.Name) == name && metadata.GetString(type.Namespace) == "System.Windows.Markup";
    }).ToArray();
    if (handles.Length != 1) throw new InvalidDataException("Expected exactly one product declaration for " + name);
    var methods = new List<object>();
    var sequenceCount = 0;
    foreach (var handle in metadata.GetTypeDefinition(handles[0]).GetMethods())
    {
        var method = metadata.GetMethodDefinition(handle);
        var points = debug.GetMethodDebugInformation(handle).GetSequencePoints().Count(point => !point.IsHidden);
        sequenceCount += points;
        methods.Add(new { name = metadata.GetString(method.Name), sequencePoints = points });
    }

    var reported = coverage.Descendants("class").Where(element => (string?)element.Attribute("filename") == source)
        .SelectMany(element => element.Element("lines")?.Elements("line") ?? []).Select(element => (int)element.Attribute("number")!).Distinct().Count();
    var marker = name != "XmlLangPropertyAttribute";
    if (marker && (methods.Count != 1 || sequenceCount != 0 || reported != 0))
        throw new InvalidDataException("Marker declarations must have only their implicit constructor and no executable source points.");
    if (!marker && (sequenceCount < 2 || reported != 2))
        throw new InvalidDataException($"XmlLang sequence points {sequenceCount}, reported lines {reported}");
    sources.Add(new { source, sha256 = Hash(source), methods, sequencePoints = sequenceCount, reportedExecutableLines = reported,
        coverage = marker ? "N/A: declaration only; implicit constructor has no source sequence points" : "Whole source file selected in the coverage gate; 2 executable lines" });
}

File.WriteAllText(args[3], JsonSerializer.Serialize(new { assembly = product, assemblySha256 = Hash(product), pdb, pdbSha256 = Hash(pdb),
    evidence = "Product metadata and matching portable PDB; genuine assembly implementation bodies were not inspected", sources }, new JsonSerializerOptions { WriteIndented = true }));

static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
