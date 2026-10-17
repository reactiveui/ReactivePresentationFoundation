#pragma warning disable SYSLIB1045
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;
var root="/workspace/ReactivePresentationFoundation";
var folder=root+"/validation/FrameworkEnumContractsV225";
var source=root+"/validation/FrameworkEnumContractsV224";
var desktop="/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
var canonical=desktop+"/PresentationFramework.dll";
var actual="/tmp/rpf-framework-v225-frozen/PresentationFramework.dll";
var profile="framework-enums-v225";
var options=new JsonSerializerOptions {WriteIndented=true};
string Hash(string p)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)));
void Write(string p,object o)=>File.WriteAllText(p,JsonSerializer.Serialize(o,options)+"\n");
object[] Physical(string p) {
 using var pe=new PEReader(File.OpenRead(p),PEStreamOptions.PrefetchMetadata);var r=pe.GetMetadataReader();
 string Full(TypeDefinitionHandle h) { var t=r.GetTypeDefinition(h);return t.GetDeclaringType().IsNil ? r.GetString(t.Namespace)+"."+r.GetString(t.Name):Full(t.GetDeclaringType())+"+"+r.GetString(t.Name); }
 bool Public(TypeDefinitionHandle h) { var t=r.GetTypeDefinition(h);var v=t.Attributes&TypeAttributes.VisibilityMask;return v==TypeAttributes.Public || v==TypeAttributes.NestedPublic && Public(t.GetDeclaringType()); }
 return r.TypeDefinitions.Where(Public).Where(h=>{var t=r.GetTypeDefinition(h);return t.BaseType.Kind==HandleKind.TypeReference && r.GetString(r.GetTypeReference((TypeReferenceHandle)t.BaseType).Name)=="Enum" && r.GetString(r.GetTypeReference((TypeReferenceHandle)t.BaseType).Namespace)=="System";}).Select(h=>{var t=r.GetTypeDefinition(h);return (object)new {type=Full(h),rows=t.GetFields().Count,methods=t.GetMethods().Count};}).OrderBy(o=>JsonSerializer.SerializeToNode(o)!["type"]!.GetValue<string>(),StringComparer.Ordinal).ToArray();
}
if(args[0]=="discover") {
 Write(folder+"/inventory.json",Physical(canonical));Write(folder+"/records/actual-physical-inventory.json",Physical(actual));
 var inventory=JsonNode.Parse(File.ReadAllText(folder+"/inventory.json"))!.AsArray();var actualRows=JsonNode.Parse(File.ReadAllText(folder+"/records/actual-physical-inventory.json"))!.AsArray();
 var files=Directory.GetFiles(root+"/src","*.cs",SearchOption.AllDirectories).Where(p=>!p.Contains("/obj/")&&!p.Contains("/bin/")).Order(StringComparer.Ordinal).ToArray();
 var declarations=files.SelectMany(p=>{var text=File.ReadAllText(p);var ns=Regex.Match(text,@"namespace\s+([\w.]+)").Groups[1].Value;return Regex.Matches(text,@"public\s+(?:(?:partial|readonly|sealed|abstract)\s+)*(?:enum|class|struct|interface)\s+(\w+)").Select(m=>new {type=ns+"."+m.Groups[1].Value,file=p});}).ToArray();
 var remaining=inventory.Where(t=>!actualRows.Any(a=>a!["type"]!.GetValue<string>()==t!["type"]!.GetValue<string>())).Select(t=>new {type=t!["type"]!.GetValue<string>(),rows=t["rows"]!.GetValue<int>(),methods=t["methods"]!.GetValue<int>(),sourceDeclarations=declarations.Where(d=>d.type==t["type"]!.GetValue<string>()).ToArray()}).ToArray();
 Write(folder+"/records/discovery.json",new {canonicalPe=canonical,canonicalPeSha256=Hash(canonical),canonicalXml=desktop+"/PresentationFramework.xml",canonicalXmlSha256=Hash(desktop+"/PresentationFramework.xml"),actualPe=actual,actualPeSha256=Hash(actual),actualPdbSha256=Hash(Path.ChangeExtension(actual,".pdb")),canonicalPublicEnums=inventory.Count,actualPhysicalPublicEnums=actualRows.Count,remainingTypesMissingFromActual=remaining,sourceDeclarations=declarations.Where(d=>inventory.Any(t=>t!["type"]!.GetValue<string>()==d.type)).ToArray(),sourceFiles=files.Select(p=>new {file=p,sha256=Hash(p)}).ToArray(),sourceScanner="Supplemental public declaration discovery; independent PE TypeDefs decide actual physical presence. Nested publicly visible TypeDefs included."});
 foreach(var t in remaining) Console.WriteLine($"{t.type} | {t.rows} rows | {t.methods} methods | source={t.sourceDeclarations.Length}");
}
else if(args[0]=="prepare") {
 var frozen=JsonNode.Parse(File.ReadAllText(source+"/records/remaining-after-proposed-batch.json"))!["types"]!.AsArray().Take(20).ToArray();
 var missing=JsonNode.Parse(File.ReadAllText(folder+"/records/discovery.json"))!["remainingTypesMissingFromActual"]!.AsArray();
 var types=frozen.Select(f=>missing.Single(t=>t!["type"]!.GetValue<string>()==f!["type"]!.GetValue<string>())!).ToArray();
 if(types.Length!=20 || types.Any(t=>t["sourceDeclarations"]!.AsArray().Count!=0 || t["methods"]!.GetValue<int>()!=0)) throw new InvalidDataException("Selection must be absent and declaration-only.");
 Directory.CreateDirectory(folder+"/profiles");Directory.CreateDirectory(folder+"/records/profiles");
 var scope=folder+"/profiles/"+profile+".scope.json";
 Write(scope,new {profile,types=types.Select(t=>new {type=t["type"]!.GetValue<string>(),rows=t["rows"]!.GetValue<int>()}),typeCount=types.Length,rowCount=types.Sum(t=>t["rows"]!.GetValue<int>()),referenceVersion="10.0.13",status="HOLD: bounded PresentationFramework physical enum declarations; actual root build/strict compare/paired proof pending."});
 File.Copy(scope,folder+"/records/profiles/"+profile+".scope.json",true);
 var program=File.ReadAllText(source+"/Program.cs").Replace("FrameworkEnumContractsV224","FrameworkEnumContractsV225").Replace("framework-enums-v224",profile).Replace("framework-enum-v224","framework-enum-v225").Replace("FrameworkEnumV224SourceProbe","FrameworkEnumV225SourceProbe").Replace("d49e3b643032c27187f4c8e28a358629020ada900ed551884c7d9127b0e21ac2",Hash(scope));
 int start=program.IndexOf("            Inventory = [",StringComparison.Ordinal),end=program.IndexOf(';',start);
 program=program[..start]+"            Inventory = ["+string.Join(", ",types.Select(t=>"(\""+t["type"]!.GetValue<string>()+"\", "+t["rows"]!.GetValue<int>()+")"))+"]"+program[end..];
 program=program.Replace("System.Windows.Controls.CalendarMode",types[0]["type"]!.GetValue<string>());
 File.WriteAllText(folder+"/Program.cs",program);
 File.Copy(source+"/Metadata.csproj",folder+"/Metadata.csproj",true);
 Directory.CreateDirectory(folder+"/DeclarationProof");File.Copy(source+"/DeclarationProof/Proof.csproj",folder+"/DeclarationProof/Proof.csproj",true);
 var proof=File.ReadAllText(source+"/DeclarationProof/Program.cs").Replace("d49e3b643032c27187f4c8e28a358629020ada900ed551884c7d9127b0e21ac2",Hash(scope));
 File.WriteAllText(folder+"/DeclarationProof/Program.cs",proof);
 Console.WriteLine($"Prepared {types.Length} types / {types.Sum(t=>t["rows"]!.GetValue<int>())} field rows");
}
else if(args[0]=="finalize") {
 var path=folder+"/records/canonical-"+profile+".json";
 var rows=JsonNode.Parse(File.ReadAllText(path))!["rows"]!.AsArray();
 var program=File.ReadAllText(folder+"/Program.cs").Replace("5a72df349b3df081f754de99a21f0fd8a76e4d7a08dedfd89c2d7ec94764b994",Hash(path));
 program=program.Replace("d[\"rows\"]![6]![\"attributes\"]!.AsArray().Clear()","d[\"rows\"]![0]![\"attributes\"]!.AsArray().Add(JsonNode.Parse(File.ReadAllText(\"validation/FrameworkEnumContractsV224/records/canonical-framework-enums-v224.json\"))![\"rows\"]![6]![\"attributes\"]![0]!.DeepClone())").Replace("d[\"rows\"]![6]![\"metadataSignatures\"]![\"attributeConstructors\"]![0]![\"name\"] = \"MutatedConstructor\"","d[\"rows\"]![0]![\"metadataSignatures\"]![\"attributeConstructors\"]!.AsArray().Add(JsonNode.Parse(File.ReadAllText(\"validation/FrameworkEnumContractsV224/records/canonical-framework-enums-v224.json\"))![\"rows\"]![6]![\"metadataSignatures\"]![\"attributeConstructors\"]![0]!.DeepClone())");
 File.WriteAllText(folder+"/Program.cs",program);
 var docs=XDocument.Load(desktop+"/PresentationFramework.xml");
 var retained=new XElement("members");
 IEnumerable<string> Wrap(string value) {var line="///";foreach(Match word in Regex.Matches(value,@"<[^>]+>|[^\s<]+")) { if(line.Length+1+word.Length>176) {yield return line;line="///";} line+=" "+word.Value;} if(line.Length>3)yield return line;}
 string Doc(string key) {var e=docs.Descendants("member").Single(x=>(string?)x.Attribute("name")==key);retained.Add(new XElement(e));var display=new XElement(e);foreach(var see in display.Descendants("see").Where(x=>x.Attribute("cref") is not null).ToArray()) {var reference=see.Attribute("cref")!.Value;see.ReplaceWith(new XElement("c",reference.Length>2&&reference[1]==':'?reference[2..]:reference));}return string.Join("\n",display.Elements().SelectMany(x=>Wrap(x.ToString(SaveOptions.DisableFormatting))));}
 foreach(var row in rows) {
 var full=row!["type"]!.GetValue<string>();int split=full.LastIndexOf('.');var name=full[(split+1)..];
 if(row["enumUnderlyingType"]!["name"]!.GetValue<string>()!="System.Int32") throw new InvalidDataException("Review underlying type "+full);
 var attrs=row["attributes"]!.AsArray();bool flags=attrs.Any(a=>a!["type"]!["name"]!.GetValue<string>()=="System.FlagsAttribute");
 if(attrs.Count!=(flags?1:0)) throw new InvalidDataException("Review type attrs "+full);
 var text="// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.\n// Chris Pulman and contributors licenses this file to you under the MIT license.\n// See the LICENSE file in the project root for full license information.\nnamespace "+full[..split]+";\n\n"+Doc("T:"+full)+"\n"+(flags?"[Flags]\n":"")+"public enum "+name+"\n{\n";
 foreach(var f in row["fields"]!.AsArray().Where(f=>f!["constant"] is not null)) {
 if(f!["attributes"]!.AsArray().Count!=0) throw new InvalidDataException("Review field attrs "+full);
 text+=string.Join("\n",Doc("F:"+full+"."+f["Name"]).Split('\n').Select(l=>"    "+l))+"\n    "+f["Name"]+" = "+f["constant"]!.ToJsonString()+",\n\n";
 }
 File.WriteAllText(folder+"/ProductDraft/"+name+".cs",text.TrimEnd()+"\n}\n");
 }
 new XDocument(new XElement("doc",new XElement("assembly",new XElement("name","PresentationFramework")),retained)).Save(folder+"/records/canonical-selected-members.xml");
 Write(folder+"/records/preparation-receipt.json",new {status="HOLD: root actual product build, exact owner comparison and paired actual PE/PDB proof pending",typeCount=rows.Count,fieldRows=rows.Sum(r=>r!["fields"]!.AsArray().Count),namedLiterals=rows.Sum(r=>r!["fields"]!.AsArray().Count-1),canonicalPe=canonical,canonicalPeSha256=Hash(canonical),canonicalXml=desktop+"/PresentationFramework.xml",canonicalXmlSha256=Hash(desktop+"/PresentationFramework.xml"),retainedXmlSha256=Hash(folder+"/records/canonical-selected-members.xml"),canonicalJsonSha256=Hash(path),scopeSha256=Hash(folder+"/profiles/"+profile+".scope.json"),aliases=rows.Select(r=>new {type=r!["type"]!.GetValue<string>(),groups=r["fields"]!.AsArray().Where(f=>f!["constant"] is not null).GroupBy(f=>f!["constant"]!.ToJsonString()).Where(g=>g.Count()>1).Select(g=>new {value=g.Key,names=g.Select(f=>f!["Name"]!.GetValue<string>())}).ToArray()}).Where(a=>a.groups.Length>0),draftFiles=Directory.GetFiles(folder+"/ProductDraft","*.cs").Order(StringComparer.Ordinal).Select(p=>new {source=p,destination=root+"/src/RPF.PresentationFramework/"+rows.Single(r=>r!["type"]!.GetValue<string>().EndsWith("."+Path.GetFileNameWithoutExtension(p),StringComparison.Ordinal))!["type"]!.GetValue<string>()["System.Windows.".Length..].Replace('.', '/')+".cs",sha256=Hash(p)}),productBuildRun=false,actualCallerExecuted=false,privateIlInspected=false});
}
else if(args[0]=="engine-proof") {
 var old=File.ReadAllText(source+"/Program.cs");var fresh=File.ReadAllText(folder+"/Program.cs");
 string Section(string s,string a,string b)=>b=="END"?s[s.IndexOf(a,StringComparison.Ordinal)..]:s[s.IndexOf(a,StringComparison.Ordinal)..s.IndexOf(b,s.IndexOf(a,StringComparison.Ordinal),StringComparison.Ordinal)];
 var ranges=new[]{("    static object Row(","    static void Validate("),("    static void RewriteOwner(","    static int NegativeFixtures("),("internal sealed class MappingReader","END")};
 var proof=ranges.Select(p=>{var a=Section(old,p.Item1,p.Item2);var b=Section(fresh,p.Item1,p.Item2);if(a!=b)throw new InvalidDataException("Engine changed "+p.Item1);return new {sectionStart=p.Item1,sectionEndExclusive=p.Item2,bytewiseEqual=true,sha256=Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(a))),utf8Bytes=System.Text.Encoding.UTF8.GetByteCount(a)};}).ToArray();
 foreach(var p in new[]{("    static void Validate(","    static int Compare("),("    static int Compare(","    static void RewriteOwner(")})if(Section(old,p.Item1,p.Item2).Replace("framework-enum-v224","framework-enum-v225")!=Section(fresh,p.Item1,p.Item2))throw new InvalidDataException("Acceptance engine changed");
 Write(folder+"/records/engine-preservation.json",new {inheritedFrom=source+"/Program.cs",inheritedSha256=Hash(source+"/Program.cs"),proof,validateCompareExactExceptProfileLabel=true,actualOwnerExempt=false,oldToolsModified=false});
 var canonicalPath=folder+"/records/canonical-"+profile+".json";var repeatPath=folder+"/records/canonical-repeat.json";
 if(!File.ReadAllBytes(canonicalPath).SequenceEqual(File.ReadAllBytes(repeatPath)))throw new InvalidDataException("Canonical repeat changed");
 Write(folder+"/records/reproducibility.json",new {canonicalJsonSha256=Hash(canonicalPath),repeatSha256=Hash(repeatPath),byteIdentical=true});
 var discovery=JsonNode.Parse(File.ReadAllText(folder+"/records/discovery.json"))!;
 if(Hash(actual)!=discovery["actualPeSha256"]!.GetValue<string>() || Hash(Path.ChangeExtension(actual,".pdb"))!=discovery["actualPdbSha256"]!.GetValue<string>())throw new InvalidDataException("Actual product artifact changed during read-only preparation");
 Write(folder+"/records/read-only-artifact-guard.json",new {actualPe=actual,actualPeSha256=Hash(actual),actualPdbSha256=Hash(Path.ChangeExtension(actual,".pdb")),unchangedSinceDiscovery=true});
 File.WriteAllLines(folder+"/records/product-drafts.sha256",Directory.GetFiles(folder+"/ProductDraft","*.cs").Order(StringComparer.Ordinal).Select(p=>Hash(p)+"  "+Path.GetRelativePath(root,p)));
}
else if(args[0]=="summary") {
 var rows=JsonNode.Parse(File.ReadAllText(folder+"/records/canonical-"+profile+".json"))!["rows"]!.AsArray();foreach(var r in rows)Console.WriteLine(r!["type"]+" | "+r["enumUnderlyingType"]!["name"]+" | "+string.Join(",",r["attributes"]!.AsArray().Select(a=>a!["type"]!["name"]))+" | "+string.Join(", ",r["fields"]!.AsArray().Where(f=>f!["constant"] is not null).Select(f=>f!["Name"]+"="+f["constant"])));
}
else if(args[0]=="snapshot-proof") {
 var discovery=JsonNode.Parse(File.ReadAllText(folder+"/records/discovery.json"))!;
 var frozen=actual;var pdb=Path.ChangeExtension(frozen,".pdb");
 if(Hash(frozen)!=discovery["actualPeSha256"]!.GetValue<string>() || Hash(pdb)!=discovery["actualPdbSha256"]!.GetValue<string>())throw new InvalidDataException("Frozen artifacts differ from inspected actual pair");
 var frozenInventory=JsonSerializer.SerializeToNode(Physical(frozen));
 if(!JsonNode.DeepEquals(frozenInventory,JsonNode.Parse(File.ReadAllText(folder+"/records/actual-physical-inventory.json"))))throw new InvalidDataException("Frozen inventory differs");
 using var pe=new PEReader(File.OpenRead(frozen));var metadata=pe.GetMetadataReader();
 using var provider=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));var symbols=provider.GetMetadataReader();
 var entry=pe.ReadDebugDirectory().Single(e=>e.Type==DebugDirectoryEntryType.CodeView);var view=pe.ReadCodeViewDebugDirectoryData(entry);var id=new BlobContentId(symbols.DebugMetadataHeader!.Id);
 bool paired=view.Guid==id.Guid && entry.Stamp==id.Stamp && view.Age==1;if(!paired)throw new InvalidDataException("Frozen PE/PDB not paired");
 Write(folder+"/records/frozen-actual-receipt.json",new {originalPe=actual,frozenPe=frozen,frozenPeSha256=Hash(frozen),frozenPdbSha256=Hash(pdb),matchesOriginalDiscoveryHashes=true,physicalInventoryReproduced=true,paired,mvid=metadata.GetGuid(metadata.GetModuleDefinition().Mvid),codeViewGuid=view.Guid,codeViewStamp=entry.Stamp,codeViewAge=view.Age,pdbGuid=id.Guid,pdbStamp=id.Stamp,purpose="Read-only missing-declaration inventory provenance; not actual cohort acceptance."});
 var selected=JsonNode.Parse(File.ReadAllText(folder+"/profiles/"+profile+".scope.json"))!["types"]!.AsArray().Select(t=>t!["type"]!.GetValue<string>()).ToHashSet();
 var missing=JsonNode.Parse(File.ReadAllText(source+"/records/remaining-after-proposed-batch.json"))!["types"]!.AsArray();
 Write(folder+"/records/remaining-after-proposed-batch.json",new {status="Discovery only: these types remain outside the proposed batch. Existing declaration shape differences were not selected or certified.",types=missing.Where(t=>!selected.Contains(t!["type"]!.GetValue<string>())).Select(t=>t!.DeepClone()).ToArray()});
 using var canonicalPe=new PEReader(File.OpenRead(canonical),PEStreamOptions.PrefetchMetadata);var r=canonicalPe.GetMetadataReader();
 object[] Attributes(CustomAttributeHandleCollection hs)=>hs.Select(h=>{var a=r.GetCustomAttribute(h);return (object)new {constructorKind=a.Constructor.Kind.ToString(),constructorToken=System.Reflection.Metadata.Ecma335.MetadataTokens.GetToken(a.Constructor),valueBlob=Convert.ToHexStringLower(r.GetBlobBytes(a.Value))};}).ToArray();
 var raw=r.TypeDefinitions.Select(r.GetTypeDefinition).Where(t=>selected.Contains(r.GetString(t.Namespace)+"."+r.GetString(t.Name))).Select(t=>new {type=r.GetString(t.Namespace)+"."+r.GetString(t.Name),typeFlags=(int)t.Attributes,methods=t.GetMethods().Count,attributes=Attributes(t.GetCustomAttributes()),interfaces=t.GetInterfaceImplementations().Select(h=>System.Reflection.Metadata.Ecma335.MetadataTokens.GetToken(r.GetInterfaceImplementation(h).Interface)).ToArray(),fields=t.GetFields().Select(h=>{var f=r.GetFieldDefinition(h);var c=f.GetDefaultValue();return new {name=r.GetString(f.Name),flags=(int)f.Attributes,signatureBlob=Convert.ToHexStringLower(r.GetBlobBytes(f.Signature)),constant=c.IsNil?null:(object)new {type=r.GetConstant(c).TypeCode.ToString(),valueBlob=Convert.ToHexStringLower(r.GetBlobBytes(r.GetConstant(c).Value))},attributes=Attributes(f.GetCustomAttributes())};}).ToArray()}).ToArray();
 Write(folder+"/records/canonical-raw-tables.json",new {canonicalPe=canonical,canonicalPeSha256=Hash(canonical),purpose="Independent raw ECMA-335 provenance. Signature coded tokens refer to this canonical PE; strong profile compares their decoded exact identities, not token numbers across modules.",rows=raw});
}
else if(args[0]=="handoff") {
 var receipt=JsonNode.Parse(File.ReadAllText(folder+"/records/preparation-receipt.json"))!;
 var drafts=receipt["draftFiles"]!.AsArray();
 var inherited=JsonNode.Parse(File.ReadAllText(source+"/records/frozen-actual-receipt.json"))!;
 if(Hash(actual)!=inherited["frozenPeSha256"]!.GetValue<string>() || Hash(Path.ChangeExtension(actual,".pdb"))!=inherited["frozenPdbSha256"]!.GetValue<string>())throw new InvalidDataException("External frozen pair differs from V224 provenance.");
 var selected=JsonNode.Parse(File.ReadAllText(folder+"/profiles/"+profile+".scope.json"))!["types"]!.AsArray();
 var frozen=JsonNode.Parse(File.ReadAllText(source+"/records/remaining-after-proposed-batch.json"))!["types"]!.AsArray().Take(20).ToArray();
 if(!selected.Select(t=>t!["type"]!.GetValue<string>()).SequenceEqual(frozen.Select(t=>t!["type"]!.GetValue<string>())))throw new InvalidDataException("Selection differs from frozen first20.");
 foreach(var draft in drafts) {
 var file=draft!["source"]!.GetValue<string>();var text=File.ReadAllText(file);
 if(Hash(file)!=draft["sha256"]!.GetValue<string>() || File.Exists(draft["destination"]!.GetValue<string>()))throw new InvalidDataException("Hash mismatch or destination exists: "+file);
 if(text.Split('\n').Any(l=>l.Length>200) || text.Contains("\n\n}\n",StringComparison.Ordinal) || Regex.IsMatch(text,@"cref=""[A-Z]:"))throw new InvalidDataException("Draft documentation/style guard: "+file);
 }
 File.WriteAllLines(folder+"/records/product-promotion.tsv",drafts.Select(d=>d!["source"]!.GetValue<string>()+"\t"+d["destination"]!.GetValue<string>()));
 Write(folder+"/records/preparation-final-checks.json",new {status="PASS: draft preparation only; root acceptance pending",exactFirst20Frozen=true,frozenSelectionInput=source+"/records/remaining-after-proposed-batch.json",frozenSelectionInputSha256=Hash(source+"/records/remaining-after-proposed-batch.json"),inheritedActualReceipt=source+"/records/frozen-actual-receipt.json",inheritedActualReceiptSha256=Hash(source+"/records/frozen-actual-receipt.json"),externalPeSha256=Hash(actual),externalPdbSha256=Hash(Path.ChangeExtension(actual,".pdb")),noActualBinaryRetainedInThisFolder=true,draftHashChecksPassed=true,allDestinationPathsAbsent=true,documentationMaxLineLength=200,canonicalReferencesRenderedAsCode=true,noBlankLineBeforeEnumClosingBrace=true,sourceChangesMade=false,productBuildRun=false});
 File.WriteAllLines(folder+"/records/frozen-inputs.sha256",Directory.GetFiles(folder,"*",SearchOption.AllDirectories).Where(p=>!p.Contains("/bin/",StringComparison.Ordinal)&&!p.Contains("/obj/",StringComparison.Ordinal)&&!p.EndsWith("/frozen-inputs.sha256",StringComparison.Ordinal)&&!p.EndsWith("/canonical-repeat.json",StringComparison.Ordinal)).Order(StringComparer.Ordinal).Select(p=>Hash(p)+"  "+Path.GetRelativePath(root,p)));
}
else throw new ArgumentException("discover | prepare | finalize | engine-proof | summary | snapshot-proof | handoff");
