#pragma warning disable SYSLIB1045
using System.Text.RegularExpressions;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Security.Cryptography;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
var root = "/workspace/ReactivePresentationFoundation";
var folder = root + "/validation/NextEnumContractsParityV201";
var source = root + "/validation/TextEnumContractsParity";
var json = new JsonSerializerOptions { WriteIndented = true };
string Hash(string p) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)));
void Write(string p, object value) => File.WriteAllText(p, JsonSerializer.Serialize(value,json)+"\n");
if(args[0]=="physical-inventory")
{
    var path="/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationCore.dll";
    using var pe=new PEReader(File.OpenRead(path),PEStreamOptions.PrefetchMetadata);
    var reader=pe.GetMetadataReader();
    var types=reader.TypeDefinitions.Select(reader.GetTypeDefinition).Where(t=>(t.Attributes&TypeAttributes.VisibilityMask)==TypeAttributes.Public && t.BaseType.Kind==HandleKind.TypeReference && reader.GetString(reader.GetTypeReference((TypeReferenceHandle)t.BaseType).Name)=="Enum").Select(t=>new {type=reader.GetString(t.Namespace)+"."+reader.GetString(t.Name),rows=t.GetFields().Count,methods=t.GetMethods().Count,constructors=t.GetMethods().Count(h=>reader.GetString(reader.GetMethodDefinition(h).Name) is ".ctor" or ".cctor")}).ToArray();
    Write(folder+"/inventory.json",types);
    var old=JsonNode.Parse(File.ReadAllText(source+"/inventory.json"));var fresh=JsonNode.Parse(File.ReadAllText(folder+"/inventory.json"));
    if(!JsonNode.DeepEquals(old,fresh)) throw new InvalidDataException("Canonical inventory changed");
    Write(folder+"/records/physical-inventory-receipt.json",new {canonicalPe=path,canonicalPeSha256=Hash(path),publicEnumTypeCount=types.Length,inventorySha256=Hash(folder+"/inventory.json"),sameAsPriorPhysicalInventory=true});
}
else if (args[0] == "prepare")
{
    var canonical = JsonNode.Parse(File.ReadAllText(source + "/inventory.json"))!.AsArray();
    var files = Directory.GetFiles(root + "/src", "*.cs", SearchOption.AllDirectories).Concat(Directory.GetFiles(root + "/validation", "*.cs", SearchOption.AllDirectories).Where(p => p.Contains("Draft", StringComparison.Ordinal) && !p.Contains("NextEnumContractsParityV201", StringComparison.Ordinal))).Order(StringComparer.Ordinal).ToArray();
    var declarations = files.SelectMany(p => { var text=File.ReadAllText(p); var ns=Regex.Match(text, @"namespace\s+([\w.]+)").Groups[1].Value; return Regex.Matches(text,@"public\s+(?:partial\s+)?(?:enum|class|struct|interface)\s+(\w+)").Select(m => new { type=ns+"."+m.Groups[1].Value,file=p }); }).ToArray();
    var missing = canonical.Where(r => !declarations.Any(d=>d.type==r!["type"]!.GetValue<string>())).OrderBy(r=>r!["type"]!.GetValue<string>(), StringComparer.Ordinal).ToArray();
    var selected = missing.Where(r=>r!["type"]!.GetValue<string>() is not "System.Windows.Ink.ApplicationGesture" and not "System.Windows.Automation.IsOffscreenBehavior").ToArray();
    if(selected.Length!=20) throw new InvalidDataException("Scope must be independently reviewed if missing inventory changes.");
    Directory.CreateDirectory(folder+"/profiles"); Directory.CreateDirectory(folder+"/records/profiles");
    var types=selected.Select(r=>new { type=r!["type"]!.GetValue<string>(), rows=r["rows"]!.GetValue<int>() }).ToArray();
    Write(folder+"/records/discovery.json",new { canonicalInventorySource=source+"/inventory.json", canonicalInventorySha256=Hash(source+"/inventory.json"), discovery="Canonical public enum TypeDefs physically in PresentationCore minus public type declarations in all src C# and every existing Draft folder; excludes this new folder.", missing=missing.Select(r=>r!.DeepClone()).ToArray(), exclusions=new[]{"System.Windows.Ink.ApplicationGesture: large 45-field cohort deferred", "System.Windows.Automation.IsOffscreenBehavior: automation-focused cohort deferred"}, scannedFiles=files.Select(p=>new {file=p,sha256=Hash(p)}).ToArray(), selected=types });
    Write(folder+"/profiles/next-enums-v201.scope.json",new { profile="next-enums-v201", types, typeCount=types.Length, rowCount=types.Sum(t=>t.rows), referenceVersion="10.0.13", status="HOLD: canonical declaration preparation only; root actual PE/PDB acceptance pending." });
    File.Copy(folder+"/profiles/next-enums-v201.scope.json",folder+"/records/profiles/next-enums-v201.scope.json",true);
    var program=File.ReadAllText(source+"/Program.cs").Replace("TextEnumContractsParity","NextEnumContractsParityV201").Replace("text-enums","next-enums-v201").Replace("text-enum","next-enum-v201").Replace("TextScopeHash","NextScopeHash").Replace("TextEnumSourceProbe","NextEnumV201SourceProbe").Replace("scoped text enum","scoped next enum");
    program=program.Replace("a51eaeea983fb0d54dc6a8a3bd69338eb9ce1a09d2cfd0e295d2e9e8e767cf69", Hash(folder+"/profiles/next-enums-v201.scope.json"));
    int start=program.IndexOf("            Inventory = [",StringComparison.Ordinal),end=program.IndexOf(';',start);
    program=program[..start]+"            Inventory = ["+string.Join(", ",types.Select(t=>"(\""+t.type+"\", "+t.rows+")"))+"]"+program[end..];
    int flags=Array.FindIndex(types,t=>t.type=="System.Windows.DragDropEffects");
    program=program.Replace("d[\"rows\"]![13]![\"attributes\"]","d[\"rows\"]!["+flags+"]![\"attributes\"]").Replace("d[\"rows\"]![13]![\"metadataSignatures\"]","d[\"rows\"]!["+flags+"]![\"metadataSignatures\"]").Replace("System.Windows.BaselineAlignment",types[0].type);
    File.WriteAllText(folder+"/Program.cs",program);
    File.WriteAllText(folder+"/Metadata.csproj",File.ReadAllText(source+"/Metadata.csproj").Replace("<Compile Remove=\"InventoryTool/**/*.cs\" />","<Compile Remove=\"PreparationTool/**/*.cs\" /><Compile Remove=\"DeclarationProof/**/*.cs\" />"));
}
else if(args[0]=="summary") { var doc=JsonNode.Parse(File.ReadAllText(folder+"/records/canonical-next-enums-v201.json"))!; foreach(var r in doc["rows"]!.AsArray()) Console.WriteLine(r!["type"]+" | "+r["enumUnderlyingType"]!["name"]+" | "+string.Join(",",r["attributes"]!.AsArray().Select(a=>a!["type"]!["name"]!.GetValue<string>()))+" | "+string.Join(",",r["fields"]!.AsArray().Where(f=>f!["constant"] is not null).Select(f=>f!["Name"]+"="+f["constant"]))); }
else if(args[0]=="attributes") { var doc=JsonNode.Parse(File.ReadAllText(folder+"/records/canonical-next-enums-v201.json"))!; foreach(var r in doc["rows"]!.AsArray().Where(r=>r!["type"]!.GetValue<string>() is "System.Windows.SizeToContent" or "System.Windows.TextTrimming")) Console.WriteLine(r!["type"]+" "+r["attributes"]!.ToJsonString(json)); }
else if(args[0]=="finalize")
{
    var canonical=folder+"/records/canonical-next-enums-v201.json";
    var path=folder+"/Program.cs";
    File.WriteAllText(path,File.ReadAllText(path).Replace("2909da514bb039fb96081d3de127864079ea4ece94dd556b4f521f2117776504",Hash(canonical)));
    var doc=JsonNode.Parse(File.ReadAllText(canonical))!;
    Directory.CreateDirectory(folder+"/ProductDraft");
    foreach(var row in doc["rows"]!.AsArray())
    {
        var full=row!["type"]!.GetValue<string>(); int split=full.LastIndexOf('.'); var name=full[(split+1)..]; var ns=full[..split];
        bool flags=row["attributes"]!.AsArray().Any(a=>a!["type"]!["name"]!.GetValue<string>()=="System.FlagsAttribute");
        var underlying=row["enumUnderlyingType"]!["name"]!.GetValue<string>();
        var suffix=underlying switch { "System.Int32"=>"", "System.Byte"=>" : byte", _=>throw new InvalidDataException("Review underlying type "+full) };
        bool localization=full is "System.Windows.SizeToContent" or "System.Windows.TextTrimming";
        if(row["attributes"]!.AsArray().Count!=(flags||localization?1:0)) throw new InvalidDataException("Review attributes "+full);
        var text="// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.\n// Chris Pulman and contributors licenses this file to you under the MIT license.\n// See the LICENSE file in the project root for full license information.\nnamespace "+ns+";\n\n/// <summary>Defines the "+name+" values.</summary>\n"+(flags?"[Flags]\n":"")+"public enum "+name+"\n{\n";
        text=text.Replace("public enum "+name+"\n",(localization?"[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]\n":"")+"public enum "+name+suffix+"\n");
        text+=string.Join("\n",row["fields"]!.AsArray().Where(f=>f!["constant"] is not null).Select(f=>"    /// <summary>Identifies "+f!["Name"]!.GetValue<string>()+".</summary>\n    "+f["Name"]!.GetValue<string>()+" = "+f["constant"]!.ToJsonString()+",\n"));
        File.WriteAllText(folder+"/ProductDraft/"+name+".cs",text+"}\n");
    }
    Directory.CreateDirectory(folder+"/DeclarationProof");
    File.WriteAllText(folder+"/DeclarationProof/Proof.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><TreatWarningsAsErrors>true</TreatWarningsAsErrors></PropertyGroup></Project>\n");
    File.WriteAllText(folder+"/DeclarationProof/Program.cs",File.ReadAllText(root+"/validation/TextEnumDeclarationProof/Program.cs").Replace("a51eaeea983fb0d54dc6a8a3bd69338eb9ce1a09d2cfd0e295d2e9e8e767cf69",Hash(folder+"/profiles/next-enums-v201.scope.json")));
    Write(folder+"/records/preparation-receipt.json",new {status="HOLD: root actual build/comparison and paired PE/PDB declaration proof pending", typeCount=doc["rows"]!.AsArray().Count, publicFieldRows=doc["rows"]!.AsArray().Sum(r=>r!["fields"]!.AsArray().Count), namedLiterals=doc["rows"]!.AsArray().Sum(r=>r!["fields"]!.AsArray().Count-1), canonicalJsonSha256=Hash(canonical), scopeSha256=Hash(folder+"/profiles/next-enums-v201.scope.json"), canonicalPeSha256=doc["sha256"]!.GetValue<string>(), draftFiles=Directory.GetFiles(folder+"/ProductDraft").Order(StringComparer.Ordinal).Select(p=>new {file=Path.GetFileName(p),sha256=Hash(p)}).ToArray(), productBuildRun=false, actualAcceptanceRun=false });
}
else if(args[0]=="engine-proof")
{
    var old=File.ReadAllText(source+"/Program.cs"); var fresh=File.ReadAllText(folder+"/Program.cs");
    string Section(string text,string a,string b)=>b=="END"?text[text.IndexOf(a,StringComparison.Ordinal)..]:text[text.IndexOf(a,StringComparison.Ordinal)..text.IndexOf(b,text.IndexOf(a,StringComparison.Ordinal),StringComparison.Ordinal)];
    var ranges=new[]{("    static object Row(","    static void Validate("),("    static void RewriteOwner(","    static int NegativeFixtures("),("internal sealed class MappingReader","END")};
    var proof=ranges.Select(pair=>{var a=Section(old,pair.Item1,pair.Item2);var b=Section(fresh,pair.Item1,pair.Item2);if(a!=b)throw new InvalidDataException("Engine changed "+pair.Item1);return new {sectionStart=pair.Item1,sectionEndExclusive=pair.Item2,bytewiseEqual=true,sha256=Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(a))),utf8Bytes=System.Text.Encoding.UTF8.GetByteCount(a)};}).ToArray();
    var bound=new[]{("    static void Validate(","    static int Compare("),("    static int Compare(","    static void RewriteOwner(")}.Select(pair=>{var a=Section(old,pair.Item1,pair.Item2).Replace("text-enum","next-enum-v201");var b=Section(fresh,pair.Item1,pair.Item2);if(a!=b)throw new InvalidDataException("Profile engine changed");return new {sectionStart=pair.Item1,sectionEndExclusive=pair.Item2,exactOnlyPermittedRebinding="text-enum => next-enum-v201",bytewiseEqualAfterStatedRebinding=true};}).ToArray();
    Write(folder+"/records/engine-preservation.json",new {inheritedFrom=source+"/Program.cs",inheritedSha256=Hash(source+"/Program.cs"),proof,profileSections=bound,oldToolsModified=false});
    var files=Directory.GetFiles(folder,"*",SearchOption.AllDirectories).Where(p=>!p.Contains("/obj/")&&!p.Contains("/bin/")&&!p.EndsWith("frozen-inputs.sha256",StringComparison.Ordinal)).Order(StringComparer.Ordinal);
    File.WriteAllLines(folder+"/records/frozen-inputs.sha256",files.Select(p=>Hash(p)+"  "+Path.GetRelativePath(root,p)));
}
else throw new ArgumentException("prepare | finalize | engine-proof");
