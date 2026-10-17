using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
var root="/workspace/ReactivePresentationFoundation";
var folder=root+"/validation/FrameworkEnumCompleteAuditV228";
var prior=root+"/validation/FrameworkEnumContractsV224";
var profile="framework-enums-v228";
var canonical="/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationFramework.dll";
var options=new JsonSerializerOptions{WriteIndented=true};
string Hash(string p)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)));
void Write(string p,object o)=>File.WriteAllText(p,JsonSerializer.Serialize(o,options)+"\n");
string Section(string s,string a,string b)=>b=="END"?s[s.IndexOf(a,StringComparison.Ordinal)..]:s[s.IndexOf(a,StringComparison.Ordinal)..s.IndexOf(b,s.IndexOf(a,StringComparison.Ordinal),StringComparison.Ordinal)];
if(args[0]=="prepare") {
 using var pe=new PEReader(File.OpenRead(canonical),PEStreamOptions.PrefetchMetadata);var r=pe.GetMetadataReader();
 string Full(TypeDefinitionHandle h){var t=r.GetTypeDefinition(h);return t.GetDeclaringType().IsNil?r.GetString(t.Namespace)+"."+r.GetString(t.Name):Full(t.GetDeclaringType())+"+"+r.GetString(t.Name);}
 bool Public(TypeDefinitionHandle h){var t=r.GetTypeDefinition(h);var v=t.Attributes&TypeAttributes.VisibilityMask;return v==TypeAttributes.Public || v==TypeAttributes.NestedPublic&&Public(t.GetDeclaringType());}
 var types=r.TypeDefinitions.Where(Public).Where(h=>{var t=r.GetTypeDefinition(h);return t.BaseType.Kind==HandleKind.TypeReference&&r.GetString(r.GetTypeReference((TypeReferenceHandle)t.BaseType).Name)=="Enum"&&r.GetString(r.GetTypeReference((TypeReferenceHandle)t.BaseType).Namespace)=="System";}).Select(h=>{var t=r.GetTypeDefinition(h);return new{type=Full(h),rows=t.GetFields().Count,methods=t.GetMethods().Count};}).OrderBy(t=>t.type,StringComparer.Ordinal).ToArray();
 if(types.Length!=95||types.Any(t=>t.methods!=0))throw new InvalidDataException("Expected independently discovered 95 declaration enums.");
 Write(folder+"/inventory.json",types);
 if(!JsonNode.DeepEquals(JsonNode.Parse(File.ReadAllText(folder+"/inventory.json")),JsonNode.Parse(File.ReadAllText(prior+"/inventory.json"))))throw new InvalidDataException("Independent inventory differs from V224.");
 Directory.CreateDirectory(folder+"/profiles");Directory.CreateDirectory(folder+"/records/profiles");
 var scope=folder+"/profiles/"+profile+".scope.json";
 Write(scope,new{profile,types=types.Select(t=>new{t.type,t.rows}),typeCount=types.Length,rowCount=types.Sum(t=>t.rows),referenceVersion="10.0.13",status="Complete immutable physical public PresentationFramework enum inventory; all95 strict actual comparison and paired declaration proof required."});
 File.Copy(scope,folder+"/records/profiles/"+profile+".scope.json",true);
 Write(folder+"/records/physical-inventory-receipt.json",new{canonicalPe=canonical,canonicalPeSha256=Hash(canonical),typeCount=types.Length,fieldRows=types.Sum(t=>t.rows),namedLiterals=types.Sum(t=>t.rows)-types.Length,zeroOwnedMethods=true,independentEcma335Enumeration=true,exactlyMatchesV224Discovery=true});
 var program=File.ReadAllText(prior+"/Program.cs").Replace("FrameworkEnumContractsV224","FrameworkEnumCompleteAuditV228").Replace("framework-enums-v224",profile).Replace("framework-enum-v224","framework-enum-v228").Replace("FrameworkEnumV224SourceProbe","FrameworkEnumV228SourceProbe");
 var oldScope=JsonNode.Parse(File.ReadAllText(prior+"/profiles/framework-enums-v224.scope.json"));
 program=program.Replace(Hash(prior+"/profiles/framework-enums-v224.scope.json"),Hash(scope));
 int start=program.IndexOf("            Inventory = [",StringComparison.Ordinal),end=program.IndexOf(';',start);
 program=program[..start]+"            Inventory = ["+string.Join(", ",types.Select(t=>"(\""+t.type+"\", "+t.rows+")"))+"]"+program[end..];
 program=program.Replace("Declared member row count differs from immutable profile inventory: System.Windows.Controls.CalendarMode","Declared member row count differs from immutable profile inventory: "+types[0].type);
 program=program.Replace("            if (args.Length > 1 ||","            bool audit = args.Length == 2 && args[0] == \"--audit-extract\";\n            if (audit) args = args[1..];\n            if (args.Length > 1 ||");
 program=program.Replace("Names.Select(n => Row(assembly.GetType(n, true)!, mappings)).ToArray()","Names.Where(n => !audit || assembly.GetType(n, false) is not null).Select(n => Row(assembly.GetType(n, true)!, mappings)).ToArray()");
 program=program.Replace("            Validate(output);","            if (audit) { output[\"format\"] = \"audit-only-framework-enum-v228\"; output[\"auditOnly\"] = true; output[\"missingTypes\"] = Node(Names.Where(n => assembly.GetType(n, false) is null).ToArray()); } else Validate(output);");
 program=program.Replace("            if (args.Length > 0 && args[0] == \"--negative-fixtures\")","            if (args.Length == 3 && args[0] == \"--audit-compare\") return AuditCompare(args[1], args[2]);\n            if (args.Length > 0 && args[0] == \"--negative-fixtures\")");
 var audit=Section(File.ReadAllText(root+"/validation/PresentationEnumCompleteAuditV209/Program.cs"),"    static int AuditCompare(","    static object Row(").Replace("audit-only-presentation-enum-v209","audit-only-framework-enum-v228");
 // Audit validates its complete subset/missing partition, while final validation remains byte preserved.
 audit=audit.Replace("        var results = new List<object>();","        var present = found.Select(r => r![\"type\"]!.GetValue<string>()).ToArray();\n        var missingNames = actual[\"missingTypes\"]!.AsArray().Select(n => n!.GetValue<string>()).ToArray();\n        if (actual[\"auditOnly\"]?.GetValue<bool>() != true || present.Any(n => !Names.Contains(n, StringComparer.Ordinal)) || !missingNames.SequenceEqual(Names.Where(n => !present.Contains(n, StringComparer.Ordinal)))) throw new InvalidDataException(\"Audit rows/missing partition must match immutable inventory.\");\n        var results = new List<object>();");
 program=program.Replace("    static object Row(",audit+"    static object Row(");
 program=program.Replace("            var mappings = new MappingReader(reader, assembly);","            string PhysicalName(TypeDefinitionHandle handle) { var t = reader.GetTypeDefinition(handle); return t.GetDeclaringType().IsNil ? reader.GetString(t.Namespace) + \".\" + reader.GetString(t.Name) : PhysicalName(t.GetDeclaringType()) + \"+\" + reader.GetString(t.Name); }\n            var physicalTypes = reader.TypeDefinitions.Select(PhysicalName).ToHashSet(StringComparer.Ordinal);\n            var mappings = new MappingReader(reader, assembly);");
 program=program.Replace("!audit || assembly.GetType(n, false) is not null","!audit || physicalTypes.Contains(n)").Replace("Names.Where(n => assembly.GetType(n, false) is null)","Names.Where(n => !physicalTypes.Contains(n))");
 program=program.Replace("        var results = new List<object>();","        if (actual[\"profile\"]?.GetValue<string>() != Profile || actual[\"declaredAssembly\"] is null || string.IsNullOrEmpty(actual[\"sha256\"]?.GetValue<string>())) throw new InvalidDataException(\"Audit provenance required.\");\n        if (found.Any(row => !JsonNode.DeepEquals(row![\"owner\"], actual[\"declaredAssembly\"]) || !JsonNode.DeepEquals(row[\"identity\"]?[\"assembly\"], actual[\"declaredAssembly\"]) || row[\"identity\"]?[\"name\"]?.GetValue<string>() != row[\"type\"]?.GetValue<string>())) throw new InvalidDataException(\"Audit row owner/identity must equal declared physical owner.\");\n        var results = new List<object>();");
 File.WriteAllText(folder+"/Program.cs",program);
 Directory.CreateDirectory(folder+"/DeclarationProof");File.Copy(prior+"/DeclarationProof/Proof.csproj",folder+"/DeclarationProof/Proof.csproj",true);
 var proof=File.ReadAllText(root+"/validation/PresentationEnumCompleteAuditV209/DeclarationProof/Program.cs").Replace("dcd4a4ad09be7ec095b998a4c86f8c943f7d9cb9bd0d3ac7636d539ad80443ae",Hash(scope)).Replace("109","95").Replace("RPF.PresentationCore","RPF.PresentationFramework");
 proof=proof.Replace("coverage = \"N/A only for these 95 declaration-only enums: actual PE has zero method definitions and matching portable PDB has zero source sequence points.\"", "coverage = passed ? \"N/A only for these 95 declaration-only enums: all actual TypeDefs are present, actual PE has zero method definitions and matching portable PDB has zero source sequence points.\" : \"UNPROVEN: complete actual declaration-only proof with matching portable PDB is required.\"");
 File.WriteAllText(folder+"/DeclarationProof/Program.cs",proof);
 object[] Attrs(CustomAttributeHandleCollection hs)=>hs.Select(h=>{var a=r.GetCustomAttribute(h);return(object)new{constructorKind=a.Constructor.Kind.ToString(),constructorToken=System.Reflection.Metadata.Ecma335.MetadataTokens.GetToken(a.Constructor),valueBlob=Convert.ToHexStringLower(r.GetBlobBytes(a.Value))};}).ToArray();
 var raw=r.TypeDefinitions.Where(h=>types.Any(t=>t.type==Full(h))).Select(h=>{var t=r.GetTypeDefinition(h);return new{type=Full(h),typeFlags=(int)t.Attributes,methods=t.GetMethods().Count,attributes=Attrs(t.GetCustomAttributes()),interfaces=t.GetInterfaceImplementations().Select(i=>System.Reflection.Metadata.Ecma335.MetadataTokens.GetToken(r.GetInterfaceImplementation(i).Interface)).ToArray(),fields=t.GetFields().Select(fh=>{var f=r.GetFieldDefinition(fh);var ch=f.GetDefaultValue();return new{name=r.GetString(f.Name),flags=(int)f.Attributes,signatureBlob=Convert.ToHexStringLower(r.GetBlobBytes(f.Signature)),constant=ch.IsNil?null:(object)new{type=r.GetConstant(ch).TypeCode.ToString(),valueBlob=Convert.ToHexStringLower(r.GetBlobBytes(r.GetConstant(ch).Value))},attributes=Attrs(f.GetCustomAttributes())};}).ToArray()};}).ToArray();
 Write(folder+"/records/canonical-raw-tables.json",new{canonicalPe=canonical,canonicalPeSha256=Hash(canonical),purpose="Independent raw ECMA-335 provenance; coded tokens only identify canonical rows, decoded exact identities remain strict comparison contract.",rows=raw});
 Console.WriteLine($"Prepared {types.Length} / {types.Sum(t=>t.rows)} field rows");
} else if(args[0]=="finalize") {
 var path=folder+"/records/canonical-"+profile+".json";var rows=JsonNode.Parse(File.ReadAllText(path))!["rows"]!.AsArray();
 var program=File.ReadAllText(folder+"/Program.cs").Replace(Hash(prior+"/records/canonical-framework-enums-v224.json"),Hash(path));
 int flags=Enumerable.Range(0,rows.Count).First(i=>rows[i]!["attributes"]!.AsArray().Any(a=>a!["type"]!["name"]!.GetValue<string>()=="System.FlagsAttribute"));
 program=program.Replace("d[\"rows\"]![6]![\"attributes\"]","d[\"rows\"]!["+flags+"]![\"attributes\"]").Replace("d[\"rows\"]![6]![\"metadataSignatures\"]","d[\"rows\"]!["+flags+"]![\"metadataSignatures\"]");
 File.WriteAllText(folder+"/Program.cs",program);
} else if(args[0]=="engine-proof") {
 var old=File.ReadAllText(prior+"/Program.cs");var fresh=File.ReadAllText(folder+"/Program.cs");
 var ranges=new[]{("    static object Row(","    static void Validate("),("    static void RewriteOwner(","    static int NegativeFixtures("),("internal sealed class MappingReader","END")};
 var proof=ranges.Select(p=>{var a=Section(old,p.Item1,p.Item2);var b=Section(fresh,p.Item1,p.Item2);if(a!=b)throw new InvalidDataException("Engine changed "+p.Item1);return new{sectionStart=p.Item1,sectionEndExclusive=p.Item2,bytewiseEqual=true,sha256=Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(a))),utf8Bytes=Encoding.UTF8.GetByteCount(a)};}).ToArray();
 foreach(var p in new[]{("    static void Validate(","    static int Compare("),("    static int Compare(","    static void RewriteOwner(")})if(Section(old,p.Item1,p.Item2).Replace("framework-enum-v224","framework-enum-v228")!=Section(fresh,p.Item1,p.Item2))throw new InvalidDataException("Acceptance engine changed");
 var canonicalPath=folder+"/records/canonical-"+profile+".json";var repeat=folder+"/records/canonical-repeat.json";
 if(!File.ReadAllBytes(canonicalPath).SequenceEqual(File.ReadAllBytes(repeat)))throw new InvalidDataException("Canonical repeat changed");
 Write(folder+"/records/engine-preservation.json",new{inheritedFrom=prior+"/Program.cs",inheritedSha256=Hash(prior+"/Program.cs"),proof,validateCompareExactExceptProfileLabel=true,actualOwnerExempt=false,auditOnlyCompletenessBypass=true,strictFinalUnchanged=true});
 Write(folder+"/records/reproducibility.json",new{canonicalJsonSha256=Hash(canonicalPath),repeatSha256=Hash(repeat),byteIdentical=true});
} else if(args[0]=="details") {
 var expected=JsonNode.Parse(File.ReadAllText(folder+"/records/canonical-"+profile+".json"))!;
 var actual=JsonNode.Parse(File.ReadAllText(folder+"/records/frozen-v224-audit.json"))!;
 var comparison=JsonNode.Parse(File.ReadAllText(folder+"/records/frozen-v224-audit-comparison.json"))!;
 Console.WriteLine(comparison.ToJsonString(options));
 foreach(var row in comparison["rows"]!.AsArray().Where(r=>r!["result"]!.GetValue<string>()=="SHAPE_ERROR")) {
  var name=row!["type"]!.GetValue<string>();var e=expected["rows"]!.AsArray().Single(r=>r!["type"]!.GetValue<string>()==name)!;var a=actual["rows"]!.AsArray().Single(r=>r!["type"]!.GetValue<string>()==name)!;
  Console.WriteLine(name+"\nEXPECTED ATTRS "+e["attributes"]!.ToJsonString(options)+"\nACTUAL ATTRS "+a["attributes"]!.ToJsonString(options)+"\nEXPECTED FIELDS "+string.Join(", ",e["fields"]!.AsArray().Select(f=>f!["Name"]+"="+f["constant"]))+"\nACTUAL FIELDS "+string.Join(", ",a["fields"]!.AsArray().Select(f=>f!["Name"]+"="+f["constant"])));
 }
} else if(args[0]=="drafts") {
 Directory.CreateDirectory(folder+"/ProductRepairDraft");
 var files=new[]{"Orientation","PlacementMode","HorizontalAlignment","VerticalAlignment","ShutdownMode"};
 var receipts=new List<object>();
 foreach(var name in files){
  var path=root+"/src/RPF.PresentationFramework/"+name+".cs";var before=File.ReadAllText(path);var after=before;
  if(name=="ShutdownMode")after=after.Replace("public enum ShutdownMode\n","public enum ShutdownMode : byte\n");
  else after=after.Replace("public enum "+name,"[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]\npublic enum "+name);
  if(name=="PlacementMode") {
   var row=JsonNode.Parse(File.ReadAllText(folder+"/records/canonical-"+profile+".json"))!["rows"]!.AsArray().Single(r=>r!["type"]!.GetValue<string>()=="System.Windows.Controls.Primitives.PlacementMode")!;
   foreach(var f in row["fields"]!.AsArray().Where(f=>f!["constant"] is not null))after=after.Replace("    "+f!["Name"]+",","    "+f["Name"]+" = "+f["constant"]+",");
  }
  if(before==after)throw new InvalidDataException("No source draft difference "+name);
  var draft=folder+"/ProductRepairDraft/"+name+".cs.draft";File.WriteAllText(draft,after);
  var info=new System.Diagnostics.ProcessStartInfo("diff"){RedirectStandardOutput=true,RedirectStandardError=true};
  foreach(var v in new[]{"-u","--label","a/"+Path.GetRelativePath(root,path),"--label","b/"+Path.GetRelativePath(root,path),path,draft})info.ArgumentList.Add(v);
  using var diff=System.Diagnostics.Process.Start(info)!;var patch=diff.StandardOutput.ReadToEnd();var error=diff.StandardError.ReadToEnd();diff.WaitForExit();if(diff.ExitCode!=1)throw new InvalidDataException("diff "+error);
  File.WriteAllText(folder+"/ProductRepairDraft/"+name+".patch",patch);
  receipts.Add(new{source=path,sourceSha256=Hash(path),draftSha256=Hash(draft),patchSha256=Hash(folder+"/ProductRepairDraft/"+name+".patch"),sourceUnchanged=File.ReadAllText(path)==before});
 }
 Write(folder+"/records/product-repair-drafts.json",new{status="DRAFT ONLY: root owns source promotion/build/test; patches were not applied.",files=receipts});
} else if(args[0]=="separation-controls") {
 var expected=folder+"/records/canonical-"+profile+".json";var frozen=folder+"/records/frozen-v224-audit.json";
 var baseline=JsonNode.Parse(File.ReadAllText(expected))!;var partial=JsonNode.Parse(File.ReadAllText(frozen))!;
 var controls=new List<object>();var destination=folder+"/records/audit-separation-controls";Directory.CreateDirectory(destination);
 (int Code,string Out,string Error) Invoke(params string[] command){var start=new System.Diagnostics.ProcessStartInfo("/workspace/toolchains/dotnet/dotnet"){RedirectStandardOutput=true,RedirectStandardError=true};start.ArgumentList.Add(folder+"/bin/Release/net10.0/Metadata.dll");start.ArgumentList.Add("--profile");start.ArgumentList.Add(profile);foreach(var arg in command)start.ArgumentList.Add(arg);using var p=System.Diagnostics.Process.Start(start)!;var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();p.WaitForExit();return(p.ExitCode,stdout.Result,stderr.Result);}
 void Check(string name,int expectedExit,string expectedMessage,params string[] command){var result=Invoke(command);if(result.Code!=expectedExit||!(result.Out+result.Error).Contains(expectedMessage,StringComparison.Ordinal))throw new InvalidDataException(name+": unexpected "+result.Code+" "+result.Error);File.WriteAllText(destination+"/"+name+".stdout",result.Out);File.WriteAllText(destination+"/"+name+".stderr",result.Error);controls.Add(new{name,expectedExit,actualExit=result.Code,expectedMessage,result="PASS"});}
 var complete=Invoke("--audit-extract",canonical);if(complete.Code!=0)throw new InvalidDataException(complete.Error);var completePath=destination+"/canonical-complete-audit.json";File.WriteAllText(completePath,complete.Out);
 Check("complete-audit-explicitly-not-final",0,"AUDIT_COMPLETE_REQUIRES_STRICT_COMPARE","--audit-compare",expected,completePath);
 Check("final-rejects-complete-audit",2,"Wrong format or scope provenance.","--compare",expected,completePath);
 Check("final-rejects-partial-audit",2,"Wrong format or scope provenance.","--compare",expected,frozen);
 Check("partial-audit-reports-failure",1,"\"expectedTypes\": 95","--audit-compare",expected,frozen);
 void Mutate(string name,Action<JsonNode> edit,string message){var d=partial.DeepClone();edit(d);var path=destination+"/"+name+".json";File.WriteAllText(path,d.ToJsonString(options));Check(name,2,message,"--audit-compare",expected,path);using(var output=new System.IO.Compression.GZipStream(File.Create(path+".gz"),System.IO.Compression.CompressionLevel.SmallestSize))using(var input=File.OpenRead(path))input.CopyTo(output);File.Delete(path);}
 Mutate("duplicate-audit-row",d=>d["rows"]!.AsArray().Add(d["rows"]![0]!.DeepClone()),"Duplicate audit rows.");
 Mutate("false-missing-partition",d=>d["missingTypes"]!.AsArray().Clear(),"Audit rows/missing partition");
 Mutate("foreign-audit-row",d=>d["rows"]![0]!["type"]="Foreign.Enum","Audit rows/missing partition");
 Mutate("false-audit-marker",d=>d["auditOnly"]=false,"Audit rows/missing partition");
 Mutate("audit-owner-mismatch",d=>d["rows"]![0]!["owner"]!["name"]="Foreign.Owner","Audit row owner/identity");
 Mutate("audit-profile-mismatch",d=>d["profile"]="foreign-profile","Audit provenance required.");
 var changed=baseline.DeepClone();changed["rows"]![0]!["fields"]![1]!["constant"]=999;var tampered=destination+"/tampered-expected.json";File.WriteAllText(tampered,changed.ToJsonString(options));Check("audit-expected-hash-pin",2,"Audit requires hash-pinned canonical JSON.","--audit-compare",tampered,frozen);File.Delete(tampered);
 Write(destination+"/control-receipt.json",new{result="PASS",controlCount=controls.Count,controls});
} else if(args[0]=="receipt") {
 var expectedPath=folder+"/records/canonical-"+profile+".json";var expected=JsonNode.Parse(File.ReadAllText(expectedPath))!;
 var auditPath=folder+"/records/frozen-v224-audit.json";var audit=JsonNode.Parse(File.ReadAllText(auditPath))!;
 var comparison=JsonNode.Parse(File.ReadAllText(folder+"/records/frozen-v224-audit-comparison.json"))!;
 var rows=expected["rows"]!.AsArray();var found=audit["rows"]!.AsArray();
 var batches=new[]{224,225,226,227}.Select(v=>new{version=v,profilePath=root+"/validation/FrameworkEnumContractsV"+v+"/profiles/framework-enums-v"+v+".scope.json"}).Select(v=>new{v.version,v.profilePath,sha256=Hash(v.profilePath),types=JsonNode.Parse(File.ReadAllText(v.profilePath))!["types"]!.AsArray().Select(t=>t!["type"]!.GetValue<string>()).ToArray()}).ToArray();
 var missing=audit["missingTypes"]!.AsArray().Select(n=>n!.GetValue<string>()).ToArray();var prepared=batches.SelectMany(b=>b.types).ToArray();
 if(prepared.Length!=69||prepared.Distinct().Count()!=69||!prepared.Order(StringComparer.Ordinal).SequenceEqual(missing.Order(StringComparer.Ordinal)))throw new InvalidDataException("Prepared cohorts must exactly partition missing69.");
 var original=JsonNode.Parse(File.ReadAllText(prior+"/records/frozen-actual-receipt.json"))!;var frozen=prior+"/records/read-only-actual/PresentationFramework.dll";
 if(Hash(frozen)!=original["frozenPeSha256"]!.GetValue<string>()||Hash(Path.ChangeExtension(frozen,".pdb"))!=original["frozenPdbSha256"]!.GetValue<string>()||audit["sha256"]!.GetValue<string>()!=Hash(frozen))throw new InvalidDataException("Read-only frozen provenance differs.");
 Write(folder+"/records/frozen-actual-provenance.json",new{sourceReceipt=prior+"/records/frozen-actual-receipt.json",sourceReceiptSha256=Hash(prior+"/records/frozen-actual-receipt.json"),actualPe=frozen,actualPeSha256=Hash(frozen),actualPdbSha256=Hash(Path.ChangeExtension(frozen,".pdb")),auditJsonSha256=Hash(auditPath),readOnlyExistingFrozenActor=true,noNewActualPePdbCopy=true,sourceBuildNotRunByWorker=true});
 Write(folder+"/records/remaining-repairs.json",new{status="HOLD: frozen actor FAIL; root must promote69, apply five reviewed repair patches, build actual product, strict all95 compare and paired all95 proof.",expectedTypes=95,expectedFieldRows=508,exactPresentTypes=comparison["rows"]!.AsArray().Count(r=>r!["result"]!.GetValue<string>()=="EXACT_PRESENT"),shapeRepairs=comparison["rows"]!.AsArray().Where(r=>r!["result"]!.GetValue<string>()=="SHAPE_ERROR").Select(r=>r!.DeepClone()).ToArray(),preparedMissingBatches=batches,missingTypesWithoutPreparedDraft=Array.Empty<string>()});
 Write(folder+"/records/preparation-receipt.json",new{status="PREPARATION COMPLETE; actual all95 acceptance pending root",canonicalTypeCount=rows.Count,canonicalFieldRows=rows.Sum(r=>r!["fields"]!.AsArray().Count),canonicalNamedLiterals=rows.Sum(r=>r!["fields"]!.AsArray().Count-1),canonicalJsonSha256=Hash(expectedPath),canonicalPeSha256=Hash(canonical),scopeSha256=Hash(folder+"/profiles/"+profile+".scope.json"),actualPresentTypes=found.Count,actualPresentFieldRows=found.Sum(r=>r!["fields"]!.AsArray().Count),actualMissingTypes=missing.Length,actualShapeErrorTypes=comparison["shapeErrorTypes"]!.GetValue<int>(),auditTypeResultCount=comparison["rows"]!.AsArray().Count,allMissing69AlreadyPrepared=true,preparedBatches=batches.Select(b=>new{b.version,count=b.types.Length,b.sha256}),aliases=rows.Select(r=>new{type=r!["type"]!.GetValue<string>(),groups=r["fields"]!.AsArray().Where(f=>f!["constant"] is not null).GroupBy(f=>f!["constant"]!.ToJsonString()).Where(g=>g.Count()>1).Select(g=>new{value=g.Key,names=g.Select(f=>f!["Name"]!.GetValue<string>()).ToArray()}).ToArray()}).Where(a=>a.groups.Length>0),productSourceEdited=false,productBuildRun=false,productTestsRun=false,actualStrictAcceptanceRun=false,privateIlInspected=false,rawActualPePdbCopied=false});
 File.WriteAllLines(folder+"/records/canonical-shape-summary.txt",rows.Select(r=>r!["type"]+" | "+r["enumUnderlyingType"]!["name"]+" | "+string.Join(",",r["attributes"]!.AsArray().Select(a=>a!["type"]!["name"]))+" | "+string.Join(", ",r["fields"]!.AsArray().Where(f=>f!["constant"] is not null).Select(f=>f!["Name"]+"="+f["constant"]))));
} else if(args[0]=="seal") {
 foreach(var relative in new[]{"records/canonical-repeat.json","records/frozen-v224-audit-repeat.json","records/audit-separation-controls/canonical-complete-audit.json"}){
  var path=folder+"/"+relative;if(!File.Exists(path))continue;
  using(var output=new System.IO.Compression.GZipStream(File.Create(path+".gz"),System.IO.Compression.CompressionLevel.SmallestSize))using(var input=File.OpenRead(path))input.CopyTo(output);
  File.Delete(path);
 }
 var files=Directory.GetFiles(folder,"*",SearchOption.AllDirectories).Where(p=>!p.Contains("/bin/")&&!p.Contains("/obj/")&&!p.EndsWith("/evidence.sha256",StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToArray();
 File.WriteAllLines(folder+"/records/evidence.sha256",files.Select(p=>Hash(p)+"  "+Path.GetRelativePath(root,p)));
} else throw new ArgumentException("prepare | finalize | engine-proof | details | drafts | separation-controls | receipt | seal");
