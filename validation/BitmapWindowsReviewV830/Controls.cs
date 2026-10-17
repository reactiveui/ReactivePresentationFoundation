#:property JsonSerializerIsReflectionEnabledByDefault=true
#:property UseSharedCompilation=false
// Run with the SDK's file-based C# support: dotnet run Controls.cs -- capture repo verifier.dll [canonical]
// Only the trusted verifier is launched. Copies and per-control evidence are retained.
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
if(args.Length<3) throw new ArgumentException("capture repo trusted-built-verifier.dll [canonical]");
string source=Path.GetFullPath(args[0]), repo=Path.GetFullPath(args[1]), verifier=Path.GetFullPath(args[2]);
if(!verifier.Contains("BitmapWindowsReviewV830") || verifier.StartsWith(source+Path.DirectorySeparatorChar)) throw new ArgumentException("trusted verifier path required");
string root=Path.Combine(Path.GetTempPath(),"bitmap-review-controls-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
Console.WriteLine("Control copies and evidence retained: "+root);
string verifierSha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(verifier))).ToLowerInvariant();
void Copy(string destination){foreach(var f in Directory.GetFiles(source,"*",SearchOption.AllDirectories)){string target=Path.Combine(destination,Path.GetRelativePath(source,f));Directory.CreateDirectory(Path.GetDirectoryName(target)!);File.Copy(f,target);}}
void Edit(string d,string relative,Action<JsonNode> change){string p=Path.Combine(d,relative);var json=JsonNode.Parse(File.ReadAllText(p))!;change(json);File.WriteAllText(p,json.ToJsonString());}
void Rehash(string d,string name){Edit(d,"native/receipt.json",n=>{var o=n["outputs"]!.AsArray().Single(x=>x!["path"]!.GetValue<string>().Replace('\\','/').EndsWith("/"+name))!;string p=Path.Combine(d,"native",name);o["bytes"]=new FileInfo(p).Length;o["sha256"]=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant();});}
var cases=new Dictionary<string,(Action<string> Mutate,string Guard)>{
 ["baseline"]=(_=>{},"PROVENANCE_AND_CORPUS_STRUCTURE_VERIFIED"),
 ["receipt-runtime"]=(d=>Edit(d,"native/receipt.json",n=>n["runtime"]=".NET 10.0.12"),"native Windows x64 runtime"),
 ["output-hash"]=(d=>File.AppendAllText(Path.Combine(d,"native/run.raw.json")," "),"file record mismatch:"),
 ["source-byte"]=(d=>File.AppendAllText(Path.Combine(d,"build-inputs/Program.cs")," "),"exact-commit build input: Program.cs"),
 ["command-timeout"]=(d=>Edit(d,"commands.json",n=>n[0]!["timedOut"]=true),"command unsuccessful"),
 ["row-order-rehashed"]=(d=>{Edit(d,"native/run.raw.json",n=>{var rows=n["rows"]!.AsArray();var a=rows[0]!.DeepClone();rows[0]=rows[1]!.DeepClone();rows[1]=a;});Rehash(d,"run.raw.json");},"row order/culture/id mismatch"),
 ["duplicate-property-rehashed"]=(d=>{string p=Path.Combine(d,"native/run.raw.json");var parsed=JsonNode.Parse(File.ReadAllText(p))!.AsObject();string serialized=parsed.ToJsonString();string property="\"rowCount\":"+parsed["rowCount"]!.ToJsonString();if(!serialized.Contains(property))throw new InvalidDataException("duplicate-property mutation missing target");File.WriteAllText(p,serialized.Replace(property,property+","+property));Rehash(d,"run.raw.json");},"duplicate/colliding property"),
 ["pe-receipt-mvid-wrong"]=(d=>{Edit(d,"native/pdb-sources.json",n=>n["caller"]!["mvid"]=Guid.Empty.ToString());Rehash(d,"pdb-sources.json");},"MVID mismatch"),
 ["pdb-source-altered"]=(d=>{var n=JsonNode.Parse(File.ReadAllText(Path.Combine(d,"native/pdb-sources.json")))!;string retained=n["documents"]![0]!["retained"]!.GetValue<string>().Replace('\\','/').Split('/').Last();File.AppendAllText(Path.Combine(d,"native/sources",retained)," ");},"document bytes checksum mismatch")
};
bool allPassed=true;
foreach(var c in cases){
 string destination=Path.Combine(root,c.Key);Copy(destination);c.Value.Mutate(destination);
 var start=new ProcessStartInfo("dotnet"){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true};
 foreach(string a in new[]{verifier,destination,repo})start.ArgumentList.Add(a);
 if(args.Length>3)start.ArgumentList.Add(Path.GetFullPath(args[3]));
 string evidence=Path.Combine(root,c.Key+".result.json");
 // Persist invocation before starting, including the trusted verifier digest.
 File.WriteAllText(evidence,JsonSerializer.Serialize(new{runner=start.FileName,arguments=start.ArgumentList.ToArray(),verifierSha256,expectedGuard=c.Value.Guard,status="STARTING"}));
 using var process=Process.Start(start)!;var stdoutTask=process.StandardOutput.ReadToEndAsync();var stderrTask=process.StandardError.ReadToEndAsync();process.WaitForExit();
 string stdout=stdoutTask.GetAwaiter().GetResult(),stderr=stderrTask.GetAwaiter().GetResult();
 File.WriteAllText(Path.Combine(root,c.Key+".stdout.log"),stdout);File.WriteAllText(Path.Combine(root,c.Key+".stderr.log"),stderr);
 bool baseline=c.Key=="baseline";bool guardMatched=(baseline?stdout:stderr).Contains(c.Value.Guard,StringComparison.Ordinal);
 bool passed=((process.ExitCode==0)==baseline)&&guardMatched;allPassed&=passed;
 File.WriteAllText(evidence,JsonSerializer.Serialize(new{runner=start.FileName,arguments=start.ArgumentList.ToArray(),verifierSha256,expectedGuard=c.Value.Guard,exitCode=process.ExitCode,guardMatched,passed},new JsonSerializerOptions{WriteIndented=true}));
 Console.WriteLine(c.Key+": exit="+process.ExitCode+" expected="+(baseline?"success":"failure")+" GUARD="+(guardMatched?"PASS":"FAIL")+" outcome="+(passed?"PASS":"FAIL"));
}
if(!allPassed)throw new InvalidDataException("Control failure; inspect retained evidence: "+root);
