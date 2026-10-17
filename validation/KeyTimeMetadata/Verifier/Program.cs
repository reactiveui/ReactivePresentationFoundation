using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
const string dir="validation/KeyTimeMetadata", records=dir+"/records-v151", upstream="validation/XamlXmlWriterMetadata/Program.cs";
var output=args.Length==1?args[0]:throw new ArgumentException("Provide a fresh evidence directory.");
if(Directory.Exists(output))throw new IOException("Use a new evidence directory.");
Directory.CreateDirectory(output);
var json=new JsonSerializerOptions{WriteIndented=true};
string Hash(byte[] bytes)=>Convert.ToHexStringLower(SHA256.HashData(bytes));
string FileHash(string file)=>Hash(File.ReadAllBytes(file));
JsonNode Read(string file)=>JsonNode.Parse(File.ReadAllText(file))!;
void Check(bool pass,string text){if(!pass)throw new InvalidDataException(text);}
void Write(string file,object value)=>File.WriteAllText(file,JsonSerializer.Serialize(value,json)+"\n");
string Run(string[] arguments,int code=0){var start=new ProcessStartInfo("/workspace/toolchains/dotnet/dotnet"){RedirectStandardOutput=true,RedirectStandardError=true,UseShellExecute=false};start.ArgumentList.Add(dir+"/bin/Release/net10.0/Metadata.dll");foreach(var argument in arguments)start.ArgumentList.Add(argument);using var process=Process.Start(start)!;var stdout=process.StandardOutput.ReadToEndAsync();var stderr=process.StandardError.ReadToEndAsync();process.WaitForExit();Check(process.ExitCode==code,"Unexpected exit "+process.ExitCode+": "+stderr.Result+stdout.Result);return stdout.Result;}
const string canonical=records+"/canonical.json";
File.WriteAllText(output+"/canonical.json",Run([]));Check(FileHash(canonical)==FileHash(output+"/canonical.json"),"Canonical bytes differ.");
File.WriteAllText(output+"/self.json",Run(["--compare",canonical,output+"/canonical.json"]));
File.WriteAllText(output+"/negative.log",Run(["--negative-fixtures",canonical,output+"/negative"]));
var receipt=Read(output+"/negative/control-receipt.json");Check(receipt["negativeControlCount"]!.GetValue<int>()==8,"Expected eight inherited controls.");
foreach(var control in receipt["controls"]!.AsArray()){var name=control!["fixture"]!.GetValue<string>();Run(["--compare",canonical,output+"/negative/"+name+".json"],name is "missing-row" or "duplicate-row"?2:1);Check(control["baseline"]!.GetValue<string>()=="canonical","Synthetic control forbidden.");}
var inventory=JsonNode.Parse("[{\"type\":\"System.Windows.Media.Animation.KeyTime\",\"rows\":20},{\"type\":\"System.Windows.Media.Animation.KeyTimeType\",\"rows\":5},{\"type\":\"System.Windows.KeyTimeConverter\",\"rows\":5}]")!;
const string scope=dir+"/profiles/key-time.scope.json";
Check(FileHash(scope)==FileHash(records+"/profiles/key-time.scope.json"),"Scope copies differ.");Check(JsonNode.DeepEquals(Read(scope)["types"],inventory),"Scope inventory changed.");Check(Read(scope)["rowCount"]!.GetValue<int>()==30 && Read(scope)["typeCount"]!.GetValue<int>()==3,"Scope counts.");
foreach(var arguments in new string[][]{["--types","System.Windows.Media.Animation.KeyTime"],["--scope",scope],["--profile","xml-writer"],["--profile","both"],["--profile","key-time","--types","System.Windows.KeyTimeConverter"]})Run(arguments,2);
var source=File.ReadAllText(dir+"/Program.cs");var previous=File.ReadAllText(upstream);
Check(source.Contains("KeyTimeScopeHash = \""+FileHash(scope)+"\"",StringComparison.Ordinal),"Frozen hash constant.");
string Section(string text,string start,string? end){var a=text.IndexOf(start,StringComparison.Ordinal);Check(a>=0,"Section absent.");var b=end is null?text.Length:text.IndexOf(end,a,StringComparison.Ordinal);Check(b>a,"Section end absent.");return text[a..b];}
var sections=new List<object>();
foreach(var(name,start,end)in new(string,string,string?)[]{("serialization/identity/nullability/attributes/accessors","    static object Row(","    static void AddPublicLayout("),("comparison/owner-boundary/normalization","    static int Compare(","    static string PathOf("),("PE-signatures/AssemblyRefs/MethodImpl","// Reads ECMA-335 MethodImpl tables and signatures only.",null)}){var current=Section(source,start,end);var upstreamEnd=name.StartsWith("serialization",StringComparison.Ordinal)?"    static void Validate(":end;Check(current==Section(previous,start,upstreamEnd),"Engine section modified: "+name);sections.Add(new{name,sha256=Hash(Encoding.UTF8.GetBytes(current)),byteIdentical=true});}
Write(output+"/engine-preservation.json",new{result="PASS",upstream,upstreamSha256=FileHash(upstream),sections});
var document=Read(canonical);Check(document["declaredAssembly"]!["name"]!.GetValue<string>()=="PresentationCore","Owner");
var rows=document["rows"]!.AsArray();Check(rows.Count==3,"Three rows");
foreach(var type in inventory.AsArray()){var row=rows.Single(r=>r!["type"]!.GetValue<string>()==type!["type"]!.GetValue<string>())!;Check(new[]{"constructors","methods","properties","fields","events"}.Sum(k=>row[k]!.AsArray().Count)==type!["rows"]!.GetValue<int>(),"Exact rows.");}
var additional=new List<object>();
foreach(var name in new[]{"enum-underlying","public-layout","parameter-name","nullability","type-attribute","enum-constant","missing-member","duplicate-type-substitution"}){
 var changed=document.DeepClone();var value=changed["rows"]![0]!;
 switch(name){case "enum-underlying":changed["rows"]![1]!["enumUnderlyingType"]!["name"]="System.Int32";break;case "public-layout":value["publicLayout"]!["Size"]=2;break;case "parameter-name":value["methods"]!.AsArray().First(m=>m!["parameters"]!.AsArray().Count>0)!["parameters"]![0]!["Name"]="wrong";break;case "nullability":value["methods"]!.AsArray().First(m=>m!["parameters"]!.AsArray().Count>0)!["parameters"]![0]!["nullable"]!["read"]="Nullable";break;case "type-attribute":value["attributes"]![0]!["signature"]="Void .ctor(System.String)";break;case "enum-constant":changed["rows"]![1]!["fields"]![1]!["constant"]=99;break;case "missing-member":value["methods"]!.AsArray().RemoveAt(0);break;case "duplicate-type-substitution":changed["rows"]![1]=value.DeepClone();break;}
 var file=output+"/"+name+".json";File.WriteAllText(file,changed.ToJsonString(json));var exit=name is "missing-member" or "duplicate-type-substitution"?2:1;Run(["--compare",canonical,file],exit);additional.Add(new{name,exit,result="EXPECTED_REJECTION_PASS"});
}
var before=Read(records+"/original-guard-before.json").AsObject();
var excluded=before.Select(p=>p.Key).Where(p=>p is "validation/KeyTimeParity/ActualV152/Focused/Focused.csproj" or "validation/KeyTimeParity/ActualV152/Focused/KeyTimeContracts.cs" or "validation/KeyTimeParity/README.md" or "validation/KeyTimeParity/.gitignore").ToArray();
var exclusions=excluded.Select(path=>new{path,beforeSha256=before[path]!.GetValue<string>(),currentSha256=FileHash(path),reason=path switch{"validation/KeyTimeParity/README.md"=>"Root-authorized follow-up documentation update after actual verification; existing canonical inputs and original hash snapshot remain unchanged.","validation/KeyTimeParity/.gitignore"=>"Root-authorized lossless-compression bookkeeping after verification: raw evidence bytes remain present, with gzip/SHA/restore tooling; original hash snapshot remains unchanged.",_=>"Root-authorized concurrent new ActualV152 harness project/assembly-ambiguity repair; original hash snapshot remains unchanged."}}).ToArray();
Write(output+"/concurrent-harness-boundary.json",new{excludedPaths=excluded,exclusions,originalSnapshotSha256=FileHash(records+"/original-guard-before.json"),reason="Exactly four named root-authorized mutable files; no subtree or future-file exclusion. Original before snapshot retained unchanged; every other captured file checked exactly."});
foreach(var path in excluded)before.Remove(path);var after=new JsonObject();foreach(var entry in before)after[entry.Key]=FileHash(entry.Key);foreach(var entry in before)if(!JsonNode.DeepEquals(entry.Value,after[entry.Key]))Console.Error.WriteLine("Guard changed: "+entry.Key);Check(JsonNode.DeepEquals(before,after),"Guarded historical files changed.");Write(output+"/original-guard-after.json",after);
Write(output+"/reproduction-receipt.json",new{result="PASS",acceptanceStatus="HOLD",verifierLanguage="C#",canonicalSha256=FileHash(canonical),scopeSha256=FileHash(scope),referenceSha256=document["sha256"]!.GetValue<string>(),referenceVersion="10.0.13",typeCount=3,declaredRows=30,inheritedNegativeControls=8,independentlyInvokedInheritedControls=8,additionalControls=additional,immutableArgumentRejections=5,guardedFiles=before.Count,sourceOwnerBoundary=receipt["sourceOwnerBoundary"]!.GetValue<string>(),limitations="Metadata only. No source/actual product built or accepted; no Microsoft IL/private state/execution. All254 genuine KeyTime runtime attempts remain native-blocked; behavior/coverage acceptance belongs to root."});
Console.WriteLine("PASS: three types, 30 rows, self, eight inherited controls, eight additional controls, five scope argument guards; HOLD.");
