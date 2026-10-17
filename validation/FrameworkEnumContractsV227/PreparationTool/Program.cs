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
var folder=root+"/validation/FrameworkEnumContractsV227";
var source=root+"/validation/NextEnumContractsParityV201";
var desktop="/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
var canonical=desktop+"/PresentationFramework.dll";
// Temporary uncompressed bytes are outside Git and are verified against the V224 frozen receipt.
var actual="/tmp/framework-enums-v227-frozen/PresentationFramework.dll";
var profile="framework-enums-v227";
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
 var frozen=JsonNode.Parse(File.ReadAllText(root+"/validation/FrameworkEnumContractsV224/records/remaining-after-proposed-batch.json"))!["types"]!.AsArray();
 if(frozen.Count!=49)throw new InvalidDataException("Expected frozen 49-type discovery.");
 string[] selection=frozen.Skip(40).Take(9).Select(t=>t!["type"]!.GetValue<string>()).ToArray();
 var missing=JsonNode.Parse(File.ReadAllText(folder+"/records/discovery.json"))!["remainingTypesMissingFromActual"]!.AsArray();
 var types=selection.Select(n=>missing.Single(t=>t!["type"]!.GetValue<string>()==n)!).ToArray();
 if(types.Length!=9 || types.Any(t=>t["sourceDeclarations"]!.AsArray().Count!=0 || t["methods"]!.GetValue<int>()!=0)) throw new InvalidDataException("Selection must be absent and declaration-only.");
 Directory.CreateDirectory(folder+"/profiles");Directory.CreateDirectory(folder+"/records/profiles");
 var scope=folder+"/profiles/"+profile+".scope.json";
 Write(scope,new {profile,types=types.Select(t=>new {type=t["type"]!.GetValue<string>(),rows=t["rows"]!.GetValue<int>()}),typeCount=types.Length,rowCount=types.Sum(t=>t["rows"]!.GetValue<int>()),referenceVersion="10.0.13",status="HOLD: bounded PresentationFramework physical enum declarations; actual root build/strict compare/paired proof pending."});
 File.Copy(scope,folder+"/records/profiles/"+profile+".scope.json",true);
 var program=File.ReadAllText(source+"/Program.cs").Replace("NextEnumContractsParityV201","FrameworkEnumContractsV227").Replace("next-enums-v201",profile).Replace("next-enum-v201","framework-enum-v227").Replace("NextEnumV201SourceProbe","FrameworkEnumV227SourceProbe").Replace("scoped next enum","scoped framework enum").Replace("PresentationCore.dll","PresentationFramework.dll").Replace("Canonical PresentationCore PE","Canonical PresentationFramework PE").Replace("1b43239d5e4f43be296a2b2da325628b65bc6ed2e8dcbbc0c7f6e3ecc49f3c0a",Hash(scope)).Replace("bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5",Hash(canonical));
 int start=program.IndexOf("            Inventory = [",StringComparison.Ordinal),end=program.IndexOf(';',start);
 program=program[..start]+"            Inventory = ["+string.Join(", ",types.Select(t=>"(\""+t["type"]!.GetValue<string>()+"\", "+t["rows"]!.GetValue<int>()+")"))+"]"+program[end..];
 program=program.Replace("System.Windows.Diagnostics.VisualTreeChangeType",types[0]["type"]!.GetValue<string>());
 File.WriteAllText(folder+"/Program.cs",program);
 File.Copy(source+"/Metadata.csproj",folder+"/Metadata.csproj",true);
 Directory.CreateDirectory(folder+"/DeclarationProof");File.Copy(source+"/DeclarationProof/Proof.csproj",folder+"/DeclarationProof/Proof.csproj",true);
 var proof=File.ReadAllText(root+"/validation/FrameworkEnumContractsV224/DeclarationProof/Program.cs").Replace("d49e3b643032c27187f4c8e28a358629020ada900ed551884c7d9127b0e21ac2",Hash(scope)).Replace("20","9");
 File.WriteAllText(folder+"/DeclarationProof/Program.cs",proof);
 Console.WriteLine($"Prepared {types.Length} types / {types.Sum(t=>t["rows"]!.GetValue<int>())} field rows");
}
else if(args[0]=="finalize") {
 var path=folder+"/records/canonical-"+profile+".json";
 var rows=JsonNode.Parse(File.ReadAllText(path))!["rows"]!.AsArray();
 var program=File.ReadAllText(folder+"/Program.cs").Replace("eb70d599314ac0eb4836fa56f8371a3dfbb04b6fb1dbf803de3ebeecf0928cf5",Hash(path));
 var attrIndex=Enumerable.Range(0,rows.Count).First(i=>rows[i]!["attributes"]!.AsArray().Any(a=>a!["type"]!["name"]!.GetValue<string>()=="System.FlagsAttribute"));
 program=program.Replace("d[\"rows\"]![2]![\"attributes\"]","d[\"rows\"]!["+attrIndex+"]![\"attributes\"]").Replace("d[\"rows\"]![2]![\"metadataSignatures\"]","d[\"rows\"]!["+attrIndex+"]![\"metadataSignatures\"]");
 File.WriteAllText(folder+"/Program.cs",program);
 var docs=XDocument.Load(desktop+"/PresentationFramework.xml");
 var retained=new XElement("members");
 string Doc(string key) {
 var e=docs.Descendants("member").Single(x=>(string?)x.Attribute("name")==key);retained.Add(new XElement(e));
 var lines=new List<string>();
 foreach(var original in e.Elements()) {
 var node=new XElement(original);
 foreach(var reference in node.Descendants("see").Where(x=>x.Attribute("cref") is not null).ToArray())reference.ReplaceWith(new XElement("c",Regex.Replace(reference.Attribute("cref")!.Value,@"^[A-Z]:","")));
 var words=Regex.Split(node.ToString(SaveOptions.DisableFormatting),@"\s+");var line="///";
 foreach(var word in words.Where(w=>w.Length>0)) {if(line.Length+word.Length+1>180){lines.Add(line);line="///";}line+=" "+word;}
 lines.Add(line);
 }
 return string.Join("\n",lines);
 }
 foreach(var row in rows) {
 var full=row!["type"]!.GetValue<string>();int split=full.LastIndexOf('.');var name=full[(split+1)..];
 if(row["enumUnderlyingType"]!["name"]!.GetValue<string>()!="System.Int32") throw new InvalidDataException("Review underlying type "+full);
 var attrs=row["attributes"]!.AsArray();bool flags=attrs.Any(a=>a!["type"]!["name"]!.GetValue<string>()=="System.FlagsAttribute");
 string attributeSource=flags?"[Flags]\n":"";
 foreach(var a in attrs.Where(a=>a!["type"]!["name"]!.GetValue<string>()!="System.FlagsAttribute")) {
 if(a!["type"]!["name"]!.GetValue<string>()!="System.Windows.LocalizabilityAttribute" || full!="System.Windows.WindowStartupLocation")throw new InvalidDataException("Review type attrs "+full);
 var constructor=a["constructor"]!.AsArray();var named=a["named"]!.AsArray();
 if(constructor.Count!=1 || constructor[0]!["type"]!["name"]!.GetValue<string>()!="System.Windows.LocalizationCategory" || constructor[0]!["value"]!.GetValue<int>()!=0 || named.Count!=1 || named[0]!["MemberName"]!.GetValue<string>()!="Readability" || named[0]!["IsField"]!.GetValue<bool>() || named[0]!["value"]!["type"]!["name"]!.GetValue<string>()!="System.Windows.Readability" || named[0]!["value"]!["value"]!.GetValue<int>()!=0)throw new InvalidDataException("Review localization attribute contract.");
 using var corePe=new PEReader(File.OpenRead(desktop+"/PresentationCore.dll"));var coreReader=corePe.GetMetadataReader();
 foreach(var expected in new[]{(Type:"LocalizationCategory",Field:"None"),(Type:"Readability",Field:"Unreadable")}) {
 var definition=coreReader.TypeDefinitions.Select(coreReader.GetTypeDefinition).Single(t=>coreReader.GetString(t.Namespace)=="System.Windows"&&coreReader.GetString(t.Name)==expected.Type);
 var field=definition.GetFields().Select(coreReader.GetFieldDefinition).Single(f=>coreReader.GetString(f.Name)==expected.Field);var constant=coreReader.GetConstant(field.GetDefaultValue());
 if(constant.TypeCode!=ConstantTypeCode.Int32 || BitConverter.ToInt32(coreReader.GetBlobBytes(constant.Value))!=0)throw new InvalidDataException("Canonical localization symbolic argument changed.");
 }
 attributeSource+="[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]\n";
 }
 var text="// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.\n// Chris Pulman and contributors licenses this file to you under the MIT license.\n// See the LICENSE file in the project root for full license information.\nnamespace "+full[..split]+";\n\n"+Doc("T:"+full)+"\n"+attributeSource+"public enum "+name+"\n{\n";
 foreach(var f in row["fields"]!.AsArray().Where(f=>f!["constant"] is not null)) {
 if(f!["attributes"]!.AsArray().Count!=0) throw new InvalidDataException("Review field attrs "+full);
 text+=string.Join("\n",Doc("F:"+full+"."+f["Name"]).Split('\n').Select(l=>"    "+l))+"\n    "+f["Name"]+" = "+f["constant"]!.ToJsonString()+",\n\n";
 }
 File.WriteAllText(folder+"/ProductDraft/"+name+".cs",text.TrimEnd()+"\n}\n");
 }
 new XDocument(new XElement("doc",new XElement("assembly",new XElement("name","PresentationFramework")),retained)).Save(folder+"/records/canonical-selected-members.xml");
 string Destination(string p) {var ns=Regex.Match(File.ReadAllText(p),@"namespace\s+([\w.]+)").Groups[1].Value;var suffix=ns["System.Windows".Length..].TrimStart('.').Replace('.', '/');return root+"/src/RPF.PresentationFramework/"+(suffix.Length==0?"":suffix+"/")+Path.GetFileName(p);}
 Write(folder+"/records/preparation-receipt.json",new {status="HOLD: root actual product build, exact owner comparison and paired actual PE/PDB proof pending",typeCount=rows.Count,fieldRows=rows.Sum(r=>r!["fields"]!.AsArray().Count),namedLiterals=rows.Sum(r=>r!["fields"]!.AsArray().Count-1),canonicalPe=canonical,canonicalPeSha256=Hash(canonical),canonicalXml=desktop+"/PresentationFramework.xml",canonicalXmlSha256=Hash(desktop+"/PresentationFramework.xml"),retainedXmlSha256=Hash(folder+"/records/canonical-selected-members.xml"),canonicalJsonSha256=Hash(path),scopeSha256=Hash(folder+"/profiles/"+profile+".scope.json"),aliases=rows.Select(r=>new {type=r!["type"]!.GetValue<string>(),groups=r["fields"]!.AsArray().Where(f=>f!["constant"] is not null).GroupBy(f=>f!["constant"]!.ToJsonString()).Where(g=>g.Count()>1).Select(g=>new {value=g.Key,names=g.Select(f=>f!["Name"]!.GetValue<string>())}).ToArray()}).Where(a=>a.groups.Length>0),draftFiles=Directory.GetFiles(folder+"/ProductDraft","*.cs").Order(StringComparer.Ordinal).Select(p=>new {source=p,destination=Destination(p),sha256=Hash(p)}),productBuildRun=false,actualCallerExecuted=false,privateIlInspected=false});
}
else if(args[0]=="engine-proof") {
 var old=File.ReadAllText(source+"/Program.cs");var fresh=File.ReadAllText(folder+"/Program.cs");
 string Section(string s,string a,string b)=>b=="END"?s[s.IndexOf(a,StringComparison.Ordinal)..]:s[s.IndexOf(a,StringComparison.Ordinal)..s.IndexOf(b,s.IndexOf(a,StringComparison.Ordinal),StringComparison.Ordinal)];
 var ranges=new[]{("    static object Row(","    static void Validate("),("    static void RewriteOwner(","    static int NegativeFixtures("),("internal sealed class MappingReader","END")};
 var proof=ranges.Select(p=>{var a=Section(old,p.Item1,p.Item2);var b=Section(fresh,p.Item1,p.Item2);if(a!=b)throw new InvalidDataException("Engine changed "+p.Item1);return new {sectionStart=p.Item1,sectionEndExclusive=p.Item2,bytewiseEqual=true,sha256=Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(a))),utf8Bytes=System.Text.Encoding.UTF8.GetByteCount(a)};}).ToArray();
 foreach(var p in new[]{("    static void Validate(","    static int Compare("),("    static int Compare(","    static void RewriteOwner(")})if(Section(old,p.Item1,p.Item2).Replace("next-enum-v201","framework-enum-v227")!=Section(fresh,p.Item1,p.Item2))throw new InvalidDataException("Acceptance engine changed");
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
 var previousReceipt=JsonNode.Parse(File.ReadAllText(root+"/validation/FrameworkEnumContractsV224/records/frozen-actual-receipt.json"))!;
 if(Hash(frozen)!=previousReceipt["frozenPeSha256"]!.GetValue<string>() || Hash(pdb)!=previousReceipt["frozenPdbSha256"]!.GetValue<string>())throw new InvalidDataException("Temporary pair must match inherited frozen receipt.");
 if(Hash(frozen)!=discovery["actualPeSha256"]!.GetValue<string>() || Hash(pdb)!=discovery["actualPdbSha256"]!.GetValue<string>())throw new InvalidDataException("Frozen artifacts differ from inspected actual pair");
 var frozenInventory=JsonSerializer.SerializeToNode(Physical(frozen));
 if(!JsonNode.DeepEquals(frozenInventory,JsonNode.Parse(File.ReadAllText(folder+"/records/actual-physical-inventory.json"))))throw new InvalidDataException("Frozen inventory differs");
 using var pe=new PEReader(File.OpenRead(frozen));var metadata=pe.GetMetadataReader();
 using var provider=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));var symbols=provider.GetMetadataReader();
 var entry=pe.ReadDebugDirectory().Single(e=>e.Type==DebugDirectoryEntryType.CodeView);var view=pe.ReadCodeViewDebugDirectoryData(entry);var id=new BlobContentId(symbols.DebugMetadataHeader!.Id);
 bool paired=view.Guid==id.Guid && entry.Stamp==id.Stamp && view.Age==1;if(!paired)throw new InvalidDataException("Frozen PE/PDB not paired");
 Write(folder+"/records/frozen-actual-receipt.json",new {originalPe=previousReceipt["originalPe"]!.GetValue<string>(),temporaryPe=frozen,frozenPeSha256=Hash(frozen),frozenPdbSha256=Hash(pdb),inheritedFrozenReceipt=root+"/validation/FrameworkEnumContractsV224/records/frozen-actual-receipt.json",inheritedFrozenReceiptSha256=Hash(root+"/validation/FrameworkEnumContractsV224/records/frozen-actual-receipt.json"),matchesOriginalDiscoveryHashes=true,physicalInventoryReproduced=true,paired,mvid=metadata.GetGuid(metadata.GetModuleDefinition().Mvid),codeViewGuid=view.Guid,codeViewStamp=entry.Stamp,codeViewAge=view.Age,pdbGuid=id.Guid,pdbStamp=id.Stamp,purpose="Read-only missing-declaration inventory provenance; actual bytes temporarily decompressed outside Git, not actual cohort acceptance."});
 var selected=JsonNode.Parse(File.ReadAllText(folder+"/profiles/"+profile+".scope.json"))!["types"]!.AsArray().Select(t=>t!["type"]!.GetValue<string>()).ToHashSet();
 var missing=JsonNode.Parse(File.ReadAllText(root+"/validation/FrameworkEnumContractsV224/records/remaining-after-proposed-batch.json"))!["types"]!.AsArray();
 Write(folder+"/records/remaining-after-proposed-batch.json",new {status="Frozen V224 49-type inventory excluding the V227 final-nine proposal. These 40 types belong to the separate V225/V226 proposals; this is not a live-source or live-actual absence claim.",types=missing.Where(t=>!selected.Contains(t!["type"]!.GetValue<string>())).Select(t=>t!.DeepClone()).ToArray()});
 using var canonicalPe=new PEReader(File.OpenRead(canonical),PEStreamOptions.PrefetchMetadata);var r=canonicalPe.GetMetadataReader();
 object[] Attributes(CustomAttributeHandleCollection hs)=>hs.Select(h=>{var a=r.GetCustomAttribute(h);return (object)new {constructorKind=a.Constructor.Kind.ToString(),constructorToken=System.Reflection.Metadata.Ecma335.MetadataTokens.GetToken(a.Constructor),valueBlob=Convert.ToHexStringLower(r.GetBlobBytes(a.Value))};}).ToArray();
 var raw=r.TypeDefinitions.Select(r.GetTypeDefinition).Where(t=>selected.Contains(r.GetString(t.Namespace)+"."+r.GetString(t.Name))).Select(t=>new {type=r.GetString(t.Namespace)+"."+r.GetString(t.Name),typeFlags=(int)t.Attributes,methods=t.GetMethods().Count,attributes=Attributes(t.GetCustomAttributes()),interfaces=t.GetInterfaceImplementations().Select(h=>System.Reflection.Metadata.Ecma335.MetadataTokens.GetToken(r.GetInterfaceImplementation(h).Interface)).ToArray(),fields=t.GetFields().Select(h=>{var f=r.GetFieldDefinition(h);var c=f.GetDefaultValue();return new {name=r.GetString(f.Name),flags=(int)f.Attributes,signatureBlob=Convert.ToHexStringLower(r.GetBlobBytes(f.Signature)),constant=c.IsNil?null:(object)new {type=r.GetConstant(c).TypeCode.ToString(),valueBlob=Convert.ToHexStringLower(r.GetBlobBytes(r.GetConstant(c).Value))},attributes=Attributes(f.GetCustomAttributes())};}).ToArray()}).ToArray();
 Write(folder+"/records/canonical-raw-tables.json",new {canonicalPe=canonical,canonicalPeSha256=Hash(canonical),purpose="Independent raw ECMA-335 provenance. Signature coded tokens refer to this canonical PE; strong profile compares their decoded exact identities, not token numbers across modules.",rows=raw});
}
else if(args[0]=="review") {
 var baseline=root+"/validation/FrameworkEnumContractsV224/Program.cs";var old=File.ReadAllText(baseline);var fresh=File.ReadAllText(folder+"/Program.cs");
 string Section(string s,string a,string b)=>b=="END"?s[s.IndexOf(a,StringComparison.Ordinal)..]:s[s.IndexOf(a,StringComparison.Ordinal)..s.IndexOf(b,s.IndexOf(a,StringComparison.Ordinal),StringComparison.Ordinal)];
 var ranges=new[]{("    static object Row(","    static void Validate("),("    static void RewriteOwner(","    static int NegativeFixtures("),("internal sealed class MappingReader","END")};
 var proof=ranges.Select(p=>{var a=Section(old,p.Item1,p.Item2);var b=Section(fresh,p.Item1,p.Item2);if(a!=b)throw new InvalidDataException("V224 engine changed "+p.Item1);return new {sectionStart=p.Item1,sectionEndExclusive=p.Item2,bytewiseEqual=true,sha256=Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(a))),utf8Bytes=System.Text.Encoding.UTF8.GetByteCount(a)};}).ToArray();
 foreach(var p in new[]{("    static void Validate(","    static int Compare("),("    static int Compare(","    static void RewriteOwner(")})if(Section(old,p.Item1,p.Item2).Replace("framework-enum-v224","framework-enum-v227")!=Section(fresh,p.Item1,p.Item2))throw new InvalidDataException("V224 acceptance engine changed");
 var scope=folder+"/profiles/"+profile+".scope.json";var names=JsonNode.Parse(File.ReadAllText(scope))!["types"]!.AsArray().Select(t=>t!["type"]!.GetValue<string>()).ToArray();
 var frozen=root+"/validation/FrameworkEnumContractsV224/records/remaining-after-proposed-batch.json";var selected=JsonNode.Parse(File.ReadAllText(frozen))!["types"]!.AsArray().Skip(40).Take(9).Select(t=>t!["type"]!.GetValue<string>()).ToArray();
 if(!names.SequenceEqual(selected))throw new InvalidDataException("Scope differs from exact frozen indices 40..48.");
 var files=Directory.GetFiles(root+"/src","*.cs",SearchOption.AllDirectories).Where(p=>!p.Contains("/obj/")&&!p.Contains("/bin/")).Order(StringComparer.Ordinal).ToArray();
 var declarationPattern=@"\b(?:enum|class|struct|interface|record)\s+(?:(?:class|struct)\s+)?("+string.Join("|",names.Select(n=>Regex.Escape(n[(n.LastIndexOf('.')+1)..])))+@")\b";
 var declarations=files.SelectMany(p=>Regex.Matches(File.ReadAllText(p),declarationPattern).Select(m=>new {file=p,declaration=m.Value})).ToArray();
 if(declarations.Length!=0)throw new InvalidDataException("Selected simple declaration name already occurs in actual src; inspect before promotion.");
 var receipt=JsonNode.Parse(File.ReadAllText(folder+"/records/preparation-receipt.json"))!;
 var drafts=receipt["draftFiles"]!.AsArray();
 foreach(var draft in drafts) {var p=draft!["source"]!.GetValue<string>();if(Hash(p)!=draft["sha256"]!.GetValue<string>()||File.Exists(draft["destination"]!.GetValue<string>()))throw new InvalidDataException("Draft changed or destination exists: "+p);var text=File.ReadAllText(p);if(text.Split('\n').Any(line=>line.Length>200)||text.Contains("\n\n}\n")||text.Contains("cref=\"T:")||text.Contains("cref=\"P:"))throw new InvalidDataException("Draft documentation/style review failed.");}
 Write(folder+"/records/v224-engine-preservation.json",new {inheritedFrom=baseline,inheritedSha256=Hash(baseline),proof,validateCompareExactExceptProfileLabel=true,actualOwnerExempt=false,oldToolsModified=false});
 Write(folder+"/records/selection-and-duplicate-review.json",new {frozenDiscovery=frozen,frozenDiscoverySha256=Hash(frozen),frozenTypeCount=49,firstIndexInclusive=40,lastIndexInclusive=48,types=names,scopeSha256=Hash(scope),allSourceDeclarationsScan="All visibility, enum/class/struct/interface/record candidate names in src/**/*.cs, excluding bin/obj. Conservative lexical scan; any matching declaration name requires review.",selectedSourceDeclarations=declarations,selectedSourceDeclarationCount=declarations.Length,sourceFiles=files.Select(p=>new {file=p,sha256=Hash(p)}),draftDocumentationWithin200Columns=true,actualBuildRun=false});
 var script="#!/usr/bin/env bash\nset -eu\ncd '"+root+"'\nsha256sum -c 'validation/FrameworkEnumContractsV227/records/product-drafts.sha256'\n";
 foreach(var draft in drafts)script+="test ! -e '"+draft!["destination"]!.GetValue<string>()+"'\n";
 foreach(var draft in drafts) {var destination=draft!["destination"]!.GetValue<string>();script+="mkdir -p '"+Path.GetDirectoryName(destination)+"'\ncp '"+draft["source"]!.GetValue<string>()+"' '"+destination+"'\n";}
 File.WriteAllText(folder+"/records/promote-drafts.sh",script);
 File.WriteAllLines(folder+"/records/promoted-destinations.sha256",drafts.Select(d=>d!["sha256"]!.GetValue<string>()+"  "+Path.GetRelativePath(root,d["destination"]!.GetValue<string>())));
 Console.WriteLine("Exact frozen selection, V224 raw engine byte preservation, all-source duplicate scan and draft style review PASS; promotion recipe prepared but not executed.");
}
else throw new ArgumentException("discover | prepare | finalize | engine-proof | summary | snapshot-proof | review");
