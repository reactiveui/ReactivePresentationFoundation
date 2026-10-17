using System.Reflection;
using System.Text.Json;

[NotInParallel]
public sealed class Contracts
{
 [Test]
 public void AllUnchanged265AndIndependent94InOneProcess()
 {
  string manifest=Environment.GetEnvironmentVariable("XML_MARKUP_V270_MANIFEST")??throw new InvalidOperationException("Independent launcher required.");string output=Environment.GetEnvironmentVariable("XML_MARKUP_V270_OUTPUT")??throw new InvalidOperationException("External output required.");string hash=Guard.Hash(manifest);
  using var document=JsonDocument.Parse(File.ReadAllText(manifest));var root=document.RootElement;string fixture=root.GetProperty("fixture").GetString()!,frozen=root.GetProperty("frozen").GetString()!;
  var self=MarkupGuard.Proc(Environment.ProcessId);int launcherPid=root.GetProperty("launcherPid").GetInt32();var launcher=MarkupGuard.Proc(launcherPid);
  Guard.Require(launcher.ticks==root.GetProperty("launcherStartTicks").GetUInt64(),"/proc launcher start-tick mismatch.");
  var ancestor=self;var ancestors=new HashSet<int>();
  while(ancestor.pid!=launcherPid&&ancestors.Add(ancestor.pid))
  {
   var next=MarkupGuard.Proc(ancestor.ppid);Guard.Require(next.ticks<=ancestor.ticks,"/proc ancestor start-tick order mismatch.");ancestor=next;
  }
  Guard.Require(ancestor.pid==launcherPid&&ancestor.ticks==launcher.ticks,"Actual test process must descend from the manifest-bound launcher; parent independently verifies live lineage.");
  void Audit()
  {
   Guard.Require(Guard.Hash(manifest)==hash,"Independent prelaunch manifest changed.");Guard.Fixture(fixture);MarkupGuard.Frozen(frozen);
   foreach(var file in root.GetProperty("sourceFiles").EnumerateObject())Guard.Require(Guard.Hash(file.Name)==file.Value.GetString(),"Immutable harness/product source changed during collection: "+file.Name);
   foreach(var file in root.GetProperty("immutableFiles").EnumerateObject())Guard.Require(Guard.Hash(file.Name)==file.Value.GetString(),"Immutable actor/frozen tree changed during collection: "+file.Name);
   foreach(var b in root.GetProperty("bindings").EnumerateArray())if(b.GetProperty("mvid").ValueKind==JsonValueKind.String)
   {
    string runtime=b.GetProperty("runtime").GetString()!,mvid=b.GetProperty("mvid").GetString()!;var loaded=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic&&Path.GetFileName(a.Location)==Path.GetFileName(runtime)).ToArray();
    Guard.Require(loaded.Length==1&&Path.GetFullPath(loaded[0].Location)==runtime&&loaded[0].ManifestModule.ModuleVersionId.ToString()==mvid,"Loaded runtime path/MVID mismatch: "+runtime);
   }
  }
  foreach(var binding in root.GetProperty("bindings").EnumerateArray())if(binding.GetProperty("mvid").ValueKind==JsonValueKind.String)_=System.Reflection.Assembly.LoadFrom(binding.GetProperty("runtime").GetString()!);
  Audit();string previous=Environment.CurrentDirectory;Exception? oldFailure=null,newFailure=null;int markupDifferences=-1;
  try
  {
   Environment.CurrentDirectory=root.GetProperty("canonicalWorkingDirectory").GetString()!;
   try{Replay.Run(fixture,output+".old265.json");}catch(Exception error){oldFailure=error;}
   try{markupDifferences=MarkupReplay.Run(frozen,output+".markup94.json",Audit);}catch(Exception error){newFailure=error;}
   if(File.Exists(output+".old265.json")&&File.Exists(output+".old265.json.supplement.json"))MarkupReplay.OldProof(fixture,output+".old265.json");
  }
  finally
  {
   Environment.CurrentDirectory=previous;Audit();Guard.Save(output+".audit.json",new{processId=self.pid,parentPid=self.ppid,startTicks=self.ticks,launcherPid,launcherStartTicks=launcher.ticks,manifestSha256=hash,restoredDirectory=Environment.CurrentDirectory,loaded=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic).Select(a=>new{path=a.Location,mvid=a.ManifestModule.ModuleVersionId}),scope="In-flight immutable actor/frozen/source SHA and loaded runner path/MVID only; no in-flight runner SHA assertion."});
   Guard.Save(output+".combined.json",new{rows=359,oldRows=265,newRows=94,processId=self.pid,startTicks=self.ticks,manifestSha256=hash,oldFailure=oldFailure?.ToString(),newFailure=newFailure?.ToString(),markupDifferences,pass=oldFailure is null&&newFailure is null&&markupDifferences==0});
  }
  Guard.Require(oldFailure is null&&newFailure is null&&markupDifferences==0,"Combined parity failed; all independent complete receipts retained.");
  // Supplemental public-call invariants run only after every frozen comparison
  // has passed. Their receipt is separate and does not increase the 359 rows.
  SourceGuidedXmlCoverage.SourceGuidedPublicCoverage.Run(output+".source-guided.json");
  Audit();
 }
}
