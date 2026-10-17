using System.Diagnostics;
using System.Text.Json;

if(args.Length<7)throw new ArgumentException("Launcher ACTOR RUNNER OLD265_FIXTURE FROZEN94 REPO SUPPLEMENT_V167 FRESH_EXTERNAL_PREFIX [unfiltered TUnit options]");
string actor=Path.GetFullPath(args[0]),runner=Path.GetFullPath(args[1]),fixture=Path.GetFullPath(args[2]),frozen=Path.GetFullPath(args[3]),repo=Path.GetFullPath(args[4]),supplement=Path.GetFullPath(args[5]),prefix=Path.GetFullPath(args[6]);
string harness=Path.Combine(repo,"validation/XamlXmlMarkupActualV270"),oldRoot=Path.Combine(repo,"validation/XamlXmlWriterParity"),legacy=Path.Combine(oldRoot,"ActualV116/Shared");
Guard.Require(Guard.Hash(Path.Combine(legacy,"Guard.cs"))=="b5d579c95c879e2f2aff8ed7a806ba60e78356f98de51efe99348bd349ff901e"&&Guard.Hash(Path.Combine(legacy,"Replay.cs"))=="68ec453fbd5eff06d1a0d81c63ec4cfbc39689e62bad995c4ef405d2c7a9c8f9","Unchanged original265 guard/replay sources required.");
Guard.Require(!args.Skip(7).Any(a=>a.Contains("filter",StringComparison.OrdinalIgnoreCase)||a.Contains("settings",StringComparison.OrdinalIgnoreCase)||a.Contains("exclude",StringComparison.OrdinalIgnoreCase)||a.Contains("include",StringComparison.OrdinalIgnoreCase)),"One unfiltered report required; no filters/settings/exclusions/includes.");
Guard.Fixture(fixture);MarkupGuard.Frozen(frozen);Guard.Require(Guard.PackedProfile(fixture)==Guard.V167,"Exact independently frozen old265 profile required.");Guard.Supplement(Path.Combine(fixture,"supplement"));
using(var packed=JsonDocument.Parse(File.ReadAllText(Path.Combine(fixture,"manifest.json"))))Guard.Require(packed.RootElement.GetProperty("supplementRoot").GetString()==supplement,"Exact original independent supplement provenance required.");
string[] roots=[actor,runner,fixture,frozen,supplement];Guard.Require(roots.Distinct().Count()==roots.Length&&!roots.Any(a=>roots.Any(b=>a!=b&&Guard.Under(a,b))),"Actor,runner,old265,frozen94,supplement must be independent nonnested trees.");Guard.Require(!roots.Append(harness).Append(oldRoot).Any(p=>Guard.Under(prefix,p)),"Receipts must be external to immutable actor/runner/fixtures/harness.");
var bindings=new List<Binding>();
void Bind(string source,string runtime)
{
 Guard.Require(File.Exists(runtime)&&File.ReadAllBytes(source).AsSpan().SequenceEqual(File.ReadAllBytes(runtime))&&Guard.Hash(source)==Guard.Hash(runtime),"Before-launch bytes/SHA mismatch: "+runtime);string? mvid=Path.GetExtension(source)==".dll"?Guard.Mvid(source):null;
 Guard.Require(mvid is null||mvid==Guard.Mvid(runtime),"Before-launch MVID mismatch.");if(bindings.Any(b=>b.runtime==runtime)){Guard.Require(bindings.Single(b=>b.runtime==runtime).sha256==Guard.Hash(source),"Overlapping actor/frozen runtime destinations differ.");return;}bindings.Add(new(source,runtime,Guard.Hash(source),mvid));
}
foreach(string source in Directory.GetFiles(actor,"*",SearchOption.AllDirectories))Bind(source,Path.Combine(runner,Path.GetRelativePath(actor,source)));
foreach(string folder in new[]{Path.Combine(fixture,"callers"),Path.Combine(frozen,"callers")})foreach(string source in Directory.GetFiles(folder,"*",SearchOption.AllDirectories))Bind(source,Path.Combine(runner,Path.GetFileName(source)));
foreach(string name in new[]{"System.Xaml","WindowsBase","RPF.WindowsBase","RPF.Core",Guard.CallerName,Guard.V167.Name,MarkupGuard.Name})Guard.Require(bindings.Any(b=>Path.GetFileName(b.runtime)==name+".dll"),"Required bound assembly missing: "+name);
var productSources=MarkupGuard.PairAndSources(Path.Combine(actor,"System.Xaml.dll"),Path.Combine(actor,"System.Xaml.pdb"));
string[] xmlFiles=["XamlXmlWriter.cs","XamlXmlWriter.Members.cs","XamlXmlWriter.Objects.cs","XamlXmlWriter.Namespaces.cs","XmlObjectFrame.cs"];
Guard.Require(xmlFiles.All(name=>productSources.Keys.Any(p=>Path.GetFileName(p)==name)),"All five current XML owners required in paired actual System.Xaml PDB.");
Dictionary<string,string> Sources()=>Directory.GetFiles(harness,"*",SearchOption.AllDirectories).Where(p=>!p.Contains("/bin/",StringComparison.Ordinal)&&!p.Contains("/obj/",StringComparison.Ordinal)&&!p.Contains("/out/",StringComparison.Ordinal)&&!p.Contains("/records/",StringComparison.Ordinal)).Concat(new[]{Path.Combine(legacy,"Guard.cs"),Path.Combine(legacy,"Replay.cs")}).Concat(Directory.GetFiles(Path.Combine(harness,"records"),"*",SearchOption.AllDirectories)).Concat(productSources.Keys).Distinct().Order(StringComparer.Ordinal).ToDictionary(p=>p,Guard.Hash);
var sourceFiles=Sources();var initial=Guard.Inventory(roots);var immutableFiles=Guard.Inventory([actor,fixture,frozen,supplement]);
string manifest=prefix+"-manifest.json",output=prefix+"-observations",restoration=prefix+"-restoration.json",stdout=prefix+"-tunit.stdout.txt",stderr=prefix+"-tunit.stderr.txt";
Guard.Require(!Directory.Exists(Path.GetDirectoryName(prefix))||!Directory.GetFiles(Path.GetDirectoryName(prefix)!,Path.GetFileName(prefix)+"*").Any(),"Fresh external receipt prefix required.");Directory.CreateDirectory(Path.GetDirectoryName(prefix)!);
var parent=MarkupGuard.Proc(Environment.ProcessId);
Guard.Save(manifest,new{fixture,frozen,supplement,fixtureManifestSha256=Guard.Hash(Path.Combine(fixture,"manifest.json")),markupManifestSha256=MarkupGuard.ManifestHash,canonicalWorkingDirectory=oldRoot,launcherPid=parent.pid,launcherParentPid=parent.ppid,launcherStartTicks=parent.ticks,sourceFiles,immutableFiles,bindings,files=initial});string manifestHash=Guard.Hash(manifest);
var start=new ProcessStartInfo(Environment.ProcessPath!){WorkingDirectory=oldRoot,RedirectStandardOutput=true,RedirectStandardError=true};start.ArgumentList.Add(Path.Combine(runner,"XmlMarkupFocusedV270.dll"));foreach(string option in args.Skip(7))start.ArgumentList.Add(option);
start.Environment["XML_MARKUP_V270_MANIFEST"]=manifest;start.Environment["XML_MARKUP_V270_OUTPUT"]=output;start.Environment["COMPlus_ReadyToRun"]="0";start.Environment["DOTNET_PROCESSOR_COUNT"]="2";
Guard.Require(OperatingSystem.IsLinux(),"Independent live /proc process ownership capture requires Linux.");
using var child=Process.Start(start)!;var childProc=MarkupGuard.Proc(child.Id);Guard.Require(childProc.ppid==parent.pid&&childProc.ticks>=parent.ticks,"Spawned process PPID/start-tick mismatch.");var outTask=child.StandardOutput.ReadToEndAsync();var errTask=child.StandardError.ReadToEndAsync();
var processes=new Dictionary<(int,ulong),ProcessWitness>();var diagnostics=new Dictionary<int,string>();var watchdog=Stopwatch.StartNew();
do{CaptureProcessTree(child.Id,childProc.ticks,parent.pid,parent.ticks,processes,diagnostics);}while(!child.WaitForExit(10)&&watchdog.ElapsedMilliseconds<180000);
bool timedOut=!child.HasExited;if(timedOut){child.Kill(true);child.WaitForExit();}
File.WriteAllText(stdout,outTask.GetAwaiter().GetResult());File.WriteAllText(stderr,errTask.GetAwaiter().GetResult());
string[] observationFiles=new[]{".audit.json",".combined.json",".old265.json",".old265.json.actual.json",".old265.json.stdout.txt",".old265.json.supplement.json",".old265.json.supplement.json.actual.json",".old265.json.supplement.json.stdout.txt",".old265.json.combined.json",".old265.json.case-proof.json",".markup94.json",".markup94.json.actual.json",".markup94.json.stdout.txt"}.Select(s=>output+s).ToArray();
var artifacts=observationFiles.Where(File.Exists).ToDictionary(p=>p,Guard.Hash);string processTree=prefix+"-process-tree.json";
Guard.Save(processTree,new{launcherProcessId=parent.pid,launcherStartTicks=parent.ticks,launcherProcess=ReadProcess(parent.pid,diagnostics),launchedProcessId=child.Id,launchedStartTicks=childProc.ticks,bootId=File.ReadAllText("/proc/sys/kernel/random/boot_id").Trim(),manifestSha256=manifestHash,processes=processes.Values.ToArray(),artifacts,diagnostics,scope="Parent captured live kernel PID/PPID/start-tick chains, raw stat, executable and arguments; environment retains only XML receipt manifest/output bindings. Actual audited runner identity is verified independently against complete observation hashes."});string processTreeHash=Guard.Hash(processTree);
int? actualProcessId=null;bool lineageProven=false;string? lineageError=null;
try
{
 Guard.Require(artifacts.Count==observationFiles.Length&&artifacts.All(p=>File.Exists(p.Key)&&Guard.Hash(p.Key)==p.Value)&&Guard.Hash(processTree)==processTreeHash,"Parent-owned process tree and complete observation SHA bindings required.");
 using var audit=JsonDocument.Parse(File.ReadAllText(output+".audit.json"));using var combined=JsonDocument.Parse(File.ReadAllText(output+".combined.json"));var a=audit.RootElement;var c=combined.RootElement;actualProcessId=a.GetProperty("processId").GetInt32();
 Guard.Require(a.GetProperty("manifestSha256").GetString()==manifestHash&&a.GetProperty("launcherPid").GetInt32()==parent.pid&&a.GetProperty("launcherStartTicks").GetUInt64()==parent.ticks,"Actual audit manifest/launcher binding mismatch.");
 Guard.Require(OwnsActualRunner(processes.Values.ToArray(),actualProcessId.Value,a.GetProperty("parentPid").GetInt32(),a.GetProperty("startTicks").GetUInt64(),child.Id,childProc.ticks,parent.pid,parent.ticks,runner,manifest,output),"Actual audited runner must have a parent-observed live PID/PPID/start-tick chain to this launcher.");
 Guard.Require(c.GetProperty("processId").GetInt32()==actualProcessId&&c.GetProperty("startTicks").GetUInt64()==a.GetProperty("startTicks").GetUInt64()&&c.GetProperty("manifestSha256").GetString()==manifestHash&&c.GetProperty("rows").GetInt32()==359&&c.GetProperty("oldRows").GetInt32()==265&&c.GetProperty("newRows").GetInt32()==94&&c.GetProperty("pass").GetBoolean(),"Combined359 proof must pass and bind the same actual audited runner/start-time/manifest.");
 foreach(var receipt in new[]{(".old265.json",246),(".old265.json.supplement.json",19),(".old265.json.combined.json",265),(".markup94.json",94)})
 {
  using var comparison=JsonDocument.Parse(File.ReadAllText(output+receipt.Item1));var r=comparison.RootElement;
  Guard.Require(r.GetProperty("processId").GetInt32()==actualProcessId&&r.GetProperty("rows").GetInt32()==receipt.Item2&&r.GetProperty("stableDifferenceCount").GetInt32()==0,"Independent complete comparison must pass in the same actual runner: "+receipt.Item1);
 }
 using var oldProof=JsonDocument.Parse(File.ReadAllText(output+".old265.json.case-proof.json"));var proof=oldProof.RootElement;
 Guard.Require(proof.GetProperty("processId").GetInt32()==actualProcessId&&proof.GetProperty("rows").GetInt32()==265&&proof.GetProperty("proof").GetArrayLength()==265&&proof.GetProperty("proof").EnumerateArray().All(r=>r.GetProperty("pass").GetBoolean()),"All265 per-case proofs must pass in the same actual runner.");lineageProven=true;
}
catch(Exception error){lineageError=error.ToString();}
var final=Guard.Inventory(roots);var finalSources=Sources();bool unchanged=Guard.Same(initial,final),sourceUnchanged=Guard.Same(sourceFiles,finalSources),manifestUnchanged=Guard.Hash(manifest)==manifestHash;
bool bindingsRestored=bindings.All(b=>File.Exists(b.runtime)&&File.ReadAllBytes(b.source).AsSpan().SequenceEqual(File.ReadAllBytes(b.runtime))&&Guard.Hash(b.runtime)==b.sha256&&(b.mvid is null||Guard.Mvid(b.runtime)==b.mvid));
Guard.Save(restoration,new{child.ExitCode,timedOut,unchanged,sourceUnchanged,manifestUnchanged,bindingsRestored,launcherPid=parent.pid,launcherStartTicks=parent.ticks,childPid=childProc.pid,childParentPid=childProc.ppid,childStartTicks=childProc.ticks,actualProcessId,lineageProven,lineageError,processTreeReceipt=processTree,processTreeSha256=processTreeHash,observationSha256=artifacts,files=final,sourceFiles=finalSources});
Guard.Fixture(fixture);MarkupGuard.Frozen(frozen);Guard.Require(unchanged&&sourceUnchanged&&manifestUnchanged&&bindingsRestored,"Post-restoration paths/bytes/SHA/MVID/source guards failed.");Guard.Require(!timedOut,"180-second watchdog expired.");
Guard.Require(observationFiles.All(File.Exists),"Complete independent265+94 comparison/full observation/case proof/lineage receipts required.");Guard.Require(lineageProven,"Parent-owned actual runner lineage, complete observation SHA binding and combined359 proof required: "+lineageError);
Environment.ExitCode=child.ExitCode;
// Enumerate kernel PPIDs directly: task/children can miss a child when its creating thread exits.
static void CaptureProcessTree(int rootId,ulong rootTicks,int launcherId,ulong launcherTicks,Dictionary<(int,ulong),ProcessWitness> processes,Dictionary<int,string> diagnostics)
{
 var candidates=new Dictionary<int,(int ParentId,ulong StartTicks,string Stat)>();
 foreach(string directory in Directory.GetDirectories("/proc"))
 {
  if(!int.TryParse(Path.GetFileName(directory),out int id))continue;
  try{string stat=File.ReadAllText(Path.Combine(directory,"stat"));string[] f=stat[(stat.LastIndexOf(')')+2)..].Split(' ',StringSplitOptions.RemoveEmptyEntries);candidates[id]=(int.Parse(f[1],System.Globalization.CultureInfo.InvariantCulture),ulong.Parse(f[19],System.Globalization.CultureInfo.InvariantCulture),stat);}
  catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void Capture(int id,int parentId,ulong parentTicks)
 {
  if(!candidates.TryGetValue(id,out var candidate)||candidate.ParentId!=parentId||candidate.StartTicks<parentTicks||id==rootId&&candidate.StartTicks!=rootTicks)return;
  var process=ReadProcess(id,diagnostics);
  if(process is null){diagnostics[id]=diagnostics.GetValueOrDefault(id)+" kernelStat="+candidate.Stat.Trim();return;}
  if(process.ParentId!=candidate.ParentId||process.StartTicks!=candidate.StartTicks||processes.Keys.Any(k=>k.Item1==id&&k.Item2!=process.StartTicks))return;
  processes[(id,process.StartTicks)]=process with{ParentStartTicks=parentTicks};
  foreach(var descendant in candidates.Where(p=>p.Value.ParentId==id))Capture(descendant.Key,id,process.StartTicks);
 }
 var launcher=MarkupGuard.Proc(launcherId);if(launcher.ticks==launcherTicks)Capture(rootId,launcherId,launcherTicks);
}
static ProcessWitness? ReadProcess(int id,Dictionary<int,string> diagnostics)
{
 try
 {
  string stat=File.ReadAllText($"/proc/{id}/stat");string[] f=stat[(stat.LastIndexOf(')')+2)..].Split(' ',StringSplitOptions.RemoveEmptyEntries);int ppid=int.Parse(f[1],System.Globalization.CultureInfo.InvariantCulture);ulong ticks=ulong.Parse(f[19],System.Globalization.CultureInfo.InvariantCulture);
  string[] arguments=File.ReadAllText($"/proc/{id}/cmdline").Split('\0',StringSplitOptions.RemoveEmptyEntries);string[] environment=File.ReadAllText($"/proc/{id}/environ").Split('\0',StringSplitOptions.RemoveEmptyEntries);
  string? Binding(string key)=>environment.SingleOrDefault(e=>e.StartsWith(key+"=",StringComparison.Ordinal))?[(key.Length+1)..];
  string? executable=File.ResolveLinkTarget($"/proc/{id}/exe",true)?.FullName;var verify=MarkupGuard.Proc(id);if(verify.ppid!=ppid||verify.ticks!=ticks)return null;
  return new(id,ppid,ticks,0,DateTimeOffset.UtcNow,stat,arguments,executable,Binding("XML_MARKUP_V270_MANIFEST"),Binding("XML_MARKUP_V270_OUTPUT"));
 }
 catch(IOException error){diagnostics[id]=error.ToString();return null;}catch(UnauthorizedAccessException error){diagnostics[id]=error.ToString();return null;}
}
static bool OwnsActualRunner(ProcessWitness[] processes,int actualId,int actualParentId,ulong actualTicks,int rootId,ulong rootTicks,int launcherId,ulong launcherTicks,string runner,string manifest,string output)
{
 var matches=processes.Where(p=>p.Id==actualId).ToArray();if(matches.Length!=1)return false;var process=matches[0];
 string host=File.ResolveLinkTarget(Environment.ProcessPath!,true)?.FullName??Path.GetFullPath(Environment.ProcessPath!);
 if(process.ParentId!=actualParentId||process.StartTicks!=actualTicks||process.Manifest!=manifest||process.Output!=output||process.Executable!=host||process.Arguments.Count(a=>a==Path.Combine(runner,"XmlMarkupFocusedV270.dll"))!=1)return false;
 var seen=new HashSet<int>();
 while(seen.Add(process.Id))
 {
  if(process.Id==rootId)return process.StartTicks==rootTicks&&process.ParentId==launcherId&&process.ParentStartTicks==launcherTicks;
  var parents=processes.Where(p=>p.Id==process.ParentId&&p.StartTicks==process.ParentStartTicks).ToArray();if(parents.Length!=1||parents[0].StartTicks>process.StartTicks)return false;process=parents[0];
 }
 return false;
}
record ProcessWitness(int Id,int ParentId,ulong StartTicks,ulong ParentStartTicks,DateTimeOffset ObservedUtc,string KernelStat,string[] Arguments,string? Executable,string? Manifest,string? Output);
record Binding(string source,string runtime,string sha256,string? mvid);
