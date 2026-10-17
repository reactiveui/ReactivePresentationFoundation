using System.Text.Json;
using System.Text.Json.Nodes;
using System.Security.Cryptography;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Xml.Linq;
var root="/workspace/ReactivePresentationFoundation";
var folder=root+"/validation/PresentationEnumCompleteAuditV209";
var source=root+"/validation/NextEnumContractsParityV201";
var json=new JsonSerializerOptions {WriteIndented=true};
string Hash(string p)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)));
void Write(string p,object o)=>File.WriteAllText(p,JsonSerializer.Serialize(o,json)+"\n");
if(args[0]=="prepare") {
 Directory.CreateDirectory(folder+"/profiles"); Directory.CreateDirectory(folder+"/records/profiles");
 var path="/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationCore.dll";
 using var pe=new PEReader(File.OpenRead(path),PEStreamOptions.PrefetchMetadata); var reader=pe.GetMetadataReader();
 var types=reader.TypeDefinitions.Select(reader.GetTypeDefinition).Where(t=>(t.Attributes&TypeAttributes.VisibilityMask)==TypeAttributes.Public && t.BaseType.Kind==HandleKind.TypeReference && reader.GetString(reader.GetTypeReference((TypeReferenceHandle)t.BaseType).Name)=="Enum").Select(t=>new {type=reader.GetString(t.Namespace)+"."+reader.GetString(t.Name),rows=t.GetFields().Count,methods=t.GetMethods().Count,constructors=t.GetMethods().Count(h=>reader.GetString(reader.GetMethodDefinition(h).Name) is ".ctor" or ".cctor")}).ToArray();
 Write(folder+"/inventory.json",types);
 if(!JsonNode.DeepEquals(JsonNode.Parse(File.ReadAllText(folder+"/inventory.json")),JsonNode.Parse(File.ReadAllText(source+"/inventory.json")))) throw new InvalidDataException("Inventory differs");
 Write(folder+"/records/physical-inventory-receipt.json",new {canonicalPe=path,canonicalPeSha256=Hash(path),typeCount=types.Length,fieldRows=types.Sum(t=>t.rows),sameAsPriorPhysicalInventory=true});
 Write(folder+"/profiles/presentation-enums-v209.scope.json",new {profile="presentation-enums-v209",types=types.Select(t=>new {t.type,t.rows}),typeCount=types.Length,rowCount=types.Sum(t=>t.rows),referenceVersion="10.0.13",status="Complete immutable physical public PresentationCore enum inventory; actual acceptance requires all rows."});
 File.Copy(folder+"/profiles/presentation-enums-v209.scope.json",folder+"/records/profiles/presentation-enums-v209.scope.json",true);
 var program=File.ReadAllText(source+"/Program.cs").Replace("NextEnumContractsParityV201","PresentationEnumCompleteAuditV209").Replace("next-enums-v201","presentation-enums-v209").Replace("next-enum-v201","presentation-enum-v209").Replace("NextEnumV201SourceProbe","PresentationEnumV209SourceProbe").Replace("1b43239d5e4f43be296a2b2da325628b65bc6ed2e8dcbbc0c7f6e3ecc49f3c0a",Hash(folder+"/profiles/presentation-enums-v209.scope.json"));
 int start=program.IndexOf("            Inventory = [",StringComparison.Ordinal),end=program.IndexOf(';',start);
 program=program[..start]+"            Inventory = ["+string.Join(", ",types.Select(t=>"(\""+t.type+"\", "+t.rows+")"))+"]"+program[end..];
 program=program.Replace("d[\"rows\"]![2]![\"attributes\"]","d[\"rows\"]!["+Array.FindIndex(types,t=>t.type=="System.Windows.DragDropEffects")+"]![\"attributes\"]").Replace("d[\"rows\"]![2]![\"metadataSignatures\"]","d[\"rows\"]!["+Array.FindIndex(types,t=>t.type=="System.Windows.DragDropEffects")+"]![\"metadataSignatures\"]").Replace("System.Windows.Diagnostics.VisualTreeChangeType",types[0].type);
 // Partial extraction is explicitly audit-only, bypasses no final comparison validation.
 program=program.Replace("            if (args.Length > 1 ||", "            bool audit = args.Length == 2 && args[0] == \"--audit-extract\";\n            if (audit) args = args[1..];\n            if (args.Length > 1 ||");
 program=program.Replace("Names.Select(n => Row(assembly.GetType(n, true)!, mappings)).ToArray()", "Names.Where(n => !audit || assembly.GetType(n, false) is not null).Select(n => Row(assembly.GetType(n, true)!, mappings)).ToArray()");
 program=program.Replace("            Validate(output);","            if (audit) { output[\"format\"] = \"audit-only-presentation-enum-v209\"; output[\"auditOnly\"] = true; output[\"missingTypes\"] = Node(Names.Where(n => assembly.GetType(n, false) is null).ToArray()); } else Validate(output);");
 program=program.Replace("            if (args.Length > 0 && args[0] == \"--negative-fixtures\")", "            if (args.Length == 3 && args[0] == \"--audit-compare\") return AuditCompare(args[1], args[2]);\n            if (args.Length > 0 && args[0] == \"--negative-fixtures\")");
 program=program.Replace("    static object Row(", """
    static int AuditCompare(string expectedFile, string actualFile)
    {
        if (Hash(expectedFile) != CanonicalJsonHash) throw new InvalidDataException("Audit requires hash-pinned canonical JSON.");
        var expected = JsonNode.Parse(File.ReadAllText(expectedFile))!;
        var actual = JsonNode.Parse(File.ReadAllText(actualFile))!;
        Validate(expected);
        if (actual["format"]?.GetValue<string>() != "audit-only-presentation-enum-v209" || actual["scopeSha256"]?.GetValue<string>() != ScopeHash) throw new InvalidDataException("Explicit audit extraction required.");
        var found = actual["rows"]!.AsArray();
        if (found.Select(r => r!["type"]!.GetValue<string>()).Distinct().Count() != found.Count) throw new InvalidDataException("Duplicate audit rows.");
        var results = new List<object>();
        int errors = 0, missing = 0;
        foreach (var row in expected["rows"]!.AsArray())
        {
            string name = row!["type"]!.GetValue<string>();
            var candidate = found.SingleOrDefault(r => r!["type"]!.GetValue<string>() == name);
            var differences = new List<object>();
            if (candidate is null) { missing++; results.Add(new { type = name, result = "MISSING", expectedFieldRows = row["fields"]!.AsArray().Count, differences }); continue; }
            var e = row.DeepClone(); var a = candidate.DeepClone(); Normalize(e); Normalize(a);
            Diff(e, a, "$[" + name + "]", differences);
            if (differences.Count > 0) errors++;
            results.Add(new { type = name, result = differences.Count == 0 ? "EXACT_PRESENT" : "SHAPE_ERROR", expectedFieldRows = row["fields"]!.AsArray().Count, actualFieldRows = candidate["fields"]!.AsArray().Count, differences });
        }
        Console.WriteLine(Node(new { mode = "AUDIT_ONLY_NOT_ACCEPTANCE", result = missing == 0 && errors == 0 ? "AUDIT_COMPLETE_REQUIRES_STRICT_COMPARE" : "FAIL", sourceDeclaredOwnerExempt = false, expectedTypes = Inventory.Length, expectedFieldRows = Inventory.Sum(t => t.Rows), presentTypes = found.Count, missingTypes = missing, shapeErrorTypes = errors, rows = results }).ToJsonString(Json));
        return missing == 0 && errors == 0 ? 0 : 1;
    }

    static object Row(
""");
 program=program.Replace("(\"System.Windows.BaselineAlignment\", 3)", "(\"System.Windows.Diagnostics.VisualTreeChangeType\", 3)");
 File.WriteAllText(folder+"/Program.cs",program);
 File.Copy(source+"/Metadata.csproj",folder+"/Metadata.csproj",true);
 Directory.CreateDirectory(folder+"/DeclarationProof"); File.Copy(source+"/DeclarationProof/Proof.csproj",folder+"/DeclarationProof/Proof.csproj",true);
 var proof=File.ReadAllText(source+"/DeclarationProof/Program.cs").Replace("1b43239d5e4f43be296a2b2da325628b65bc6ed2e8dcbbc0c7f6e3ecc49f3c0a",Hash(folder+"/profiles/presentation-enums-v209.scope.json")).Replace("20","109");
 // Scope methods are the only sequence-point owner association; document names are provenance, not a broad method ownership substitute.
 int ps=proof.IndexOf("    int points = symbols.MethodDebugInformation",StringComparison.Ordinal),pe2=proof.IndexOf("    return new { type = name",ps,StringComparison.Ordinal);
 proof=proof[..ps]+"    int points = definition.GetMethods().SelectMany(h => symbols.GetMethodDebugInformation(System.Reflection.Metadata.Ecma335.MetadataTokens.MethodDebugInformationHandle(System.Reflection.Metadata.Ecma335.MetadataTokens.GetRowNumber(h))).GetSequencePoints()).Count();\n"+proof[pe2..];
 proof=proof.Replace(".EndsWith(\"/src/RPF.PresentationCore/\" + file, StringComparison.Ordinal)",".Replace('\\\\', '/').Contains(\"/src/RPF.PresentationCore/\", StringComparison.Ordinal) && symbols.GetString(symbols.GetDocument(h).Name).Replace('\\\\', '/').EndsWith(\"/\" + file, StringComparison.Ordinal)");
 File.WriteAllText(folder+"/DeclarationProof/Program.cs",proof);
 Console.WriteLine($"Prepared {types.Length} types / {types.Sum(t=>t.rows)} field rows");
}
else if(args[0]=="finalize") {
 var canonical=folder+"/records/canonical-presentation-enums-v209.json";
 File.WriteAllText(folder+"/Program.cs",File.ReadAllText(folder+"/Program.cs").Replace("eb70d599314ac0eb4836fa56f8371a3dfbb04b6fb1dbf803de3ebeecf0928cf5",Hash(canonical)));
 var rows=JsonNode.Parse(File.ReadAllText(canonical))!["rows"]!.AsArray();
 var docs=XDocument.Load("/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationCore.xml");
 Directory.CreateDirectory(folder+"/ProductDraft");
 string Doc(string key) { var e=docs.Descendants("member").Single(x=>(string?)x.Attribute("name")==key); return string.Join("\n",e.Elements().Select(x=>"/// "+x.ToString(SaveOptions.DisableFormatting))); }
 foreach(var row in rows.Where(r=>r!["type"]!.GetValue<string>() is "System.Windows.Ink.ApplicationGesture" or "System.Windows.Automation.IsOffscreenBehavior")) {
 var full=row!["type"]!.GetValue<string>(); int split=full.LastIndexOf('.');var name=full[(split+1)..];
 if(row["enumUnderlyingType"]!["name"]!.GetValue<string>()!="System.Int32" || row["attributes"]!.AsArray().Count!=0) throw new InvalidDataException("Review attributes/underlying "+full);
 var text="// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.\n// Chris Pulman and contributors licenses this file to you under the MIT license.\n// See the LICENSE file in the project root for full license information.\nnamespace "+full[..split]+";\n\n"+Doc("T:"+full)+"\npublic enum "+name+"\n{\n";
 foreach(var f in row["fields"]!.AsArray().Where(f=>f!["constant"] is not null)) {
 if(f!["attributes"]!.AsArray().Count!=0) throw new InvalidDataException("Review field attrs");
 text+=string.Join("\n",Doc("F:"+full+"."+f["Name"]).Split('\n').Select(l=>"    "+l))+"\n    "+f["Name"]+" = "+f["constant"]!.ToJsonString()+",\n\n";
 }
 File.WriteAllText(folder+"/ProductDraft/"+name+".cs",text+"}\n");
 }
 Console.WriteLine("Drafts written from canonical metadata and canonical XML docs");
}
else if(args[0]=="receipt") {
 var expectedPath=folder+"/records/canonical-presentation-enums-v209.json";
 var repeatPath=folder+"/records/canonical-repeat.json";
 var expected=JsonNode.Parse(File.ReadAllText(expectedPath))!;
 var actual=JsonNode.Parse(File.ReadAllText(folder+"/records/metadata-actual-v206-audit.json"))!;
 var rows=expected["rows"]!.AsArray(); var found=actual["rows"]!.AsArray();
 if(!File.ReadAllBytes(expectedPath).SequenceEqual(File.ReadAllBytes(repeatPath)))throw new InvalidDataException("Repeat not byte-identical");
 Write(folder+"/records/preparation-receipt.json",new {status="FAIL: v206 missing two enums and four present enum shape errors; root repair/build/strict all109 acceptance and paired PE/PDB proof pending",canonicalTypeCount=rows.Count,canonicalFieldRows=rows.Sum(r=>r!["fields"]!.AsArray().Count),canonicalLiterals=rows.Sum(r=>r!["fields"]!.AsArray().Count-1),actualPresentTypes=found.Count,actualPresentFieldRows=found.Sum(r=>r!["fields"]!.AsArray().Count),canonicalJsonSha256=Hash(expectedPath),canonicalRepeatSha256=Hash(repeatPath),canonicalRepeatByteIdentical=true,scopeSha256=Hash(folder+"/profiles/presentation-enums-v209.scope.json"),aliases=rows.Select(r=>new {type=r!["type"]!.GetValue<string>(),groups=r["fields"]!.AsArray().Where(f=>f!["constant"] is not null).GroupBy(f=>f!["constant"]!.ToJsonString()).Where(g=>g.Count()>1).Select(g=>new {value=g.Key,names=g.Select(f=>f!["Name"]!.GetValue<string>()).ToArray()}).ToArray()}).Where(x=>x.groups.Length>0).ToArray(),draftFiles=Directory.GetFiles(folder+"/ProductDraft","*.cs").Order(StringComparer.Ordinal).Select(p=>new {file=Path.GetFileName(p),sha256=Hash(p)}).ToArray(),productBuildRun=false,actualAcceptanceRun=false,actualAuditRun=true,privateIlInspected=false});
 using(var output=new System.IO.Compression.GZipStream(File.Create(repeatPath+".gz"),System.IO.Compression.CompressionLevel.SmallestSize))using(var input=File.OpenRead(repeatPath))input.CopyTo(output);
 File.Delete(repeatPath);
}
else if(args[0]=="details") {
 var expected=JsonNode.Parse(File.ReadAllText(folder+"/records/canonical-presentation-enums-v209.json"))!;
 var actual=JsonNode.Parse(File.ReadAllText(folder+"/records/metadata-actual-v206-audit.json"))!;
 foreach(var name in new[]{"System.Windows.FlowDirection","System.Windows.TextAlignment","System.Windows.TextWrapping","System.Windows.TextDataFormat"}) {
  var e=expected["rows"]!.AsArray().Single(r=>r!["type"]!.GetValue<string>()==name)!;
  var a=actual["rows"]!.AsArray().Single(r=>r!["type"]!.GetValue<string>()==name)!;
  Console.WriteLine(name+"\nATTRS "+e["attributes"]!.ToJsonString(json)+"\nEXPECTED "+string.Join(", ",e["fields"]!.AsArray().Select(f=>f!["Name"]+"="+f["constant"]))+"\nACTUAL "+string.Join(", ",a["fields"]!.AsArray().Select(f=>f!["Name"]+"="+f["constant"])));
 }
}
else if(args[0]=="engine-proof") {
 var old=File.ReadAllText(source+"/Program.cs");var fresh=File.ReadAllText(folder+"/Program.cs");
 string Section(string s,string a,string b)=>b=="END"?s[s.IndexOf(a,StringComparison.Ordinal)..]:s[s.IndexOf(a,StringComparison.Ordinal)..s.IndexOf(b,s.IndexOf(a,StringComparison.Ordinal),StringComparison.Ordinal)];
 var ranges=new[]{("    static object Row(","    static void Validate("),("    static void RewriteOwner(","    static int NegativeFixtures("),("internal sealed class MappingReader","END")};
 var proof=ranges.Select(p=>{var a=Section(old,p.Item1,p.Item2);var b=Section(fresh,p.Item1,p.Item2);if(a!=b)throw new InvalidDataException("Engine changed "+p.Item1);return new {sectionStart=p.Item1,sectionEndExclusive=p.Item2,bytewiseEqual=true,sha256=Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(a))),utf8Bytes=System.Text.Encoding.UTF8.GetByteCount(a)};}).ToArray();
 foreach(var p in new[]{("    static void Validate(","    static int Compare("),("    static int Compare(","    static void RewriteOwner(")}) if(Section(old,p.Item1,p.Item2).Replace("next-enum-v201","presentation-enum-v209")!=Section(fresh,p.Item1,p.Item2))throw new InvalidDataException("Acceptance engine changed");
 Write(folder+"/records/engine-preservation.json",new {inheritedFrom=source+"/Program.cs",inheritedSha256=Hash(source+"/Program.cs"),proof,validateCompareExactExceptProfileLabel=true,auditExtraction="Explicit --audit-extract bypasses output completeness only; normal --compare retains exact Validate and hash pin; audit cannot pass final acceptance."});
}
