using System.Diagnostics;
using System.Text.Json;
if(args.Length<5) throw new ArgumentException("Launcher ACTOR RUNNER FIXTURE ORIGINAL_XML_ROOT NEW_EXTERNAL_PREFIX [--supplemental-dir SUPPLEMENTAL_FIXTURE] [TUnit options]");
string actor=Path.GetFullPath(args[0]),runner=Path.GetFullPath(args[1]),fixture=Path.GetFullPath(args[2]),root=Path.GetFullPath(args[3]),prefix=Path.GetFullPath(args[4]);
var runnerOptions=args.Skip(5).ToList(); string? supplemental=null;
Guard.Require(runnerOptions.Count(option=>option=="--supplemental-dir")<=1,"Supplemental fixture option must be unique.");
int supplementalOption=runnerOptions.IndexOf("--supplemental-dir");
if(supplementalOption>=0) { Guard.Require(supplementalOption+1<runnerOptions.Count,"Supplemental fixture path missing."); supplemental=Path.GetFullPath(runnerOptions[supplementalOption+1]); runnerOptions.RemoveRange(supplementalOption,2); }
string[] roots=supplemental is null?[actor,runner,fixture]:[actor,runner,fixture,supplemental];
Guard.Require(roots.Distinct().Count()==roots.Length && !roots.Any(a=>roots.Any(b=>a!=b && (a.StartsWith(b+"/",StringComparison.Ordinal)||b.StartsWith(a+"/",StringComparison.Ordinal)))),"Actor, runner and fixtures must be independent non-nested trees.");
Guard.Require(!roots.Any(r=>prefix.StartsWith(r+"/",StringComparison.Ordinal)) && !prefix.StartsWith(Path.Combine(root,"ActualV87")+"/",StringComparison.Ordinal),"Collect receipts outside guarded actor/caller/runner/source trees.");
Guard.Original(root); Guard.Fixture(fixture); Guard.Frozen(runner);
if(supplemental is not null) { Guard.SupplementalFixture(supplemental); Guard.SupplementalFrozen(runner); }
var bindings=new List<Binding>();
void Bind(string source,string runtime)
{
 Guard.Require(File.Exists(runtime) && File.ReadAllBytes(source).AsSpan().SequenceEqual(File.ReadAllBytes(runtime)) && Guard.Hash(source)==Guard.Hash(runtime),"Recursive source/runtime bytes/SHA mismatch: "+runtime);
 string? mvid=Path.GetExtension(source)==".dll"?Guard.Mvid(source):null;
 Guard.Require(mvid is null || mvid==Guard.Mvid(runtime),"Recursive source/runtime MVID mismatch.");
 Guard.Require(!bindings.Any(b=>b.runtime==runtime),"Ambiguous runtime destination: "+runtime);
 bindings.Add(new(source,runtime,Guard.Hash(source),mvid));
}
foreach(string source in Directory.GetFiles(actor,"*",SearchOption.AllDirectories)) Bind(source,Path.Combine(runner,Path.GetRelativePath(actor,source)));
foreach(string source in Directory.GetFiles(Path.Combine(fixture,"callers"),"*",SearchOption.AllDirectories)) Bind(source,Path.Combine(runner,Path.GetFileName(source)));
foreach(string source in Directory.GetFiles(Path.Combine(fixture,"Inputs"),"*",SearchOption.AllDirectories)) Bind(source,Path.Combine(runner,"Inputs",Path.GetRelativePath(Path.Combine(fixture,"Inputs"),source)));
foreach(string name in new[]{"expected-public-observations.json","expected-public-node-streams.json"}) Bind(Path.Combine(fixture,name),Path.Combine(runner,name));
if(supplemental is not null)
{
 foreach(string source in Directory.GetFiles(Path.Combine(supplemental,"callers"),"*",SearchOption.AllDirectories)) Bind(source,Path.Combine(runner,Path.GetFileName(source)));
 foreach(string source in Directory.GetFiles(Path.Combine(supplemental,"source"),"*",SearchOption.AllDirectories)) Bind(source,Path.Combine(runner,"SupplementalV119/source",Path.GetRelativePath(Path.Combine(supplemental,"source"),source)));
}
foreach(string name in new[]{"System.Xaml","WindowsBase","RPF.WindowsBase","RPF.Core",Guard.Name}) Guard.Require(bindings.Any(b=>Path.GetFileName(b.runtime)==name+".dll"),"Required assembly missing: "+name);
Guard.Require(bindings.Any(b=>Path.GetFileName(b.runtime)=="System.Xaml.pdb"),"Actor PDB missing.");
string[] SourceFiles()=>Directory.GetFiles(Path.Combine(root,"ActualV87"),"*",SearchOption.AllDirectories).Where(p=>!p.Contains("/bin/",StringComparison.Ordinal)&&!p.Contains("/obj/",StringComparison.Ordinal)&&!p.Contains("/records/",StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToArray();
Dictionary<string,string> Inventory() => Guard.Inventory(roots).Concat(SourceFiles().Select(p=>new KeyValuePair<string,string>(p,Guard.Hash(p)))).ToDictionary(p=>p.Key,p=>p.Value);
var initial=Inventory(); string manifest=prefix+"-manifest.json",output=prefix+"-observations.json",restoration=prefix+"-restoration.json";
Guard.Require(!new[]{manifest,output,output+".audit.json",output+".supplemental-v119.json",output+".suites.json",restoration}.Any(File.Exists),"Receipt prefix must be new.");
Directory.CreateDirectory(Path.GetDirectoryName(prefix)!);
string text=JsonSerializer.Serialize(new{scope="Independent original and optional supplemental source hash manifest; recursive post-restore inventory, source/runtime bytes SHA and MVID; frozen receipt anchors",originalRoot=root,originalPinsSha256=Guard.PinsHash,supplementalRoot=supplemental,supplementalPinsSha256=supplemental is null?null:Guard.SupplementalPinsHash,bindings,files=initial},Guard.Json);
using(var file=new FileStream(manifest,FileMode.CreateNew)) file.Write(System.Text.Encoding.UTF8.GetBytes(text));
var start=new ProcessStartInfo(Environment.ProcessPath!) { WorkingDirectory=root }; start.ArgumentList.Add(Path.Combine(runner,"XmlReaderFocusedTestsV87.dll")); foreach(string option in runnerOptions) start.ArgumentList.Add(option);
start.Environment["XAML_XML_V87_MANIFEST"]=manifest; start.Environment["XAML_XML_V87_OBSERVATIONS"]=output; start.Environment["COMPlus_ReadyToRun"]="0"; start.Environment["DOTNET_PROCESSOR_COUNT"]="2";
using var child=Process.Start(start)!; bool timedOut=!child.WaitForExit(180000); if(timedOut){child.Kill(true);child.WaitForExit();}
var final=Inventory(); bool unchanged=initial.Count==final.Count && initial.All(p=>final.TryGetValue(p.Key,out var hash)&&p.Value==hash); bool manifestUnchanged=File.ReadAllText(manifest)==text;
File.WriteAllText(restoration,JsonSerializer.Serialize(new{child.ExitCode,timedOut,unchanged,manifestUnchanged,observationsPresent=File.Exists(output),supplementalObservationsPresent=supplemental is null?null:(bool?)File.Exists(output+".supplemental-v119.json"),suiteSummaryPresent=File.Exists(output+".suites.json"),auditPresent=File.Exists(output+".audit.json"),files=final},Guard.Json));
if(supplemental is not null) { Guard.SupplementalFixture(supplemental); Guard.Require(File.Exists(output+".supplemental-v119.json"),"Supplemental collector observations missing."); }
Guard.Original(root); Guard.Require(unchanged&&manifestUnchanged,"Guarded recursive inventory, source hash or immutable manifest changed."); Guard.Require(!timedOut,"Overall 180 second collector watchdog expired."); Guard.Require(File.Exists(output)&&File.Exists(output+".audit.json"),"Collector observation/audit missing."); Environment.ExitCode=child.ExitCode;
record Binding(string source,string runtime,string sha256,string? mvid);
