using System.Text.Json;

[NotInParallel]
public sealed class ServicesContracts
{
 [Test]
 public void All151FrozenPublicCasesAndIndependentCoverageProbes() => RunAllCases();

 private static void RunAllCases()
 {
  string manifest=Environment.GetEnvironmentVariable("XAML_SERVICES_V198_MANIFEST")??throw new InvalidOperationException("Independent launcher manifest required.");
  string output=Environment.GetEnvironmentVariable("XAML_SERVICES_V198_OUTPUT")??throw new InvalidOperationException("Fresh external audit required.");
  string manifestHash=Guard.Hash(manifest);using var document=JsonDocument.Parse(File.ReadAllText(manifest));var root=document.RootElement;string fixtures=root.GetProperty("fixtures").GetString()!;
  object? replay=null;object? probes=null;bool passed=false;string? failure=null;
  void Audit()
  {
   Guard.Require(Guard.Hash(manifest)==manifestHash,"Independent prelaunch manifest changed.");Frozen.Verify(fixtures);
   foreach(var p in root.GetProperty("sourceFiles").EnumerateObject())Guard.Require(Guard.Hash(p.Name)==p.Value.GetString(),"Immutable source changed during collection: "+p.Name);
   foreach(var p in root.GetProperty("runtimeAssemblies").EnumerateObject())
   {
    var loaded=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic&&Path.GetFileName(a.Location)==Path.GetFileName(p.Name)).ToArray();
    if(loaded.Length>0)Guard.Require(loaded.Length==1&&Path.GetFullPath(loaded[0].Location)==p.Name&&loaded[0].ManifestModule.ModuleVersionId.ToString()==p.Value.GetString(),"Loaded runner path/MVID mismatch: "+p.Name);
   }
   foreach(var b in root.GetProperty("bindings").EnumerateArray())
   {
    Guard.Require(Guard.Hash(b.GetProperty("source").GetString()!)==b.GetProperty("sha256").GetString(),"Immutable actor/caller source changed during collection.");
    if(b.GetProperty("mvid").ValueKind!=JsonValueKind.String)continue;
    string runtime=b.GetProperty("runtime").GetString()!,mvid=b.GetProperty("mvid").GetString()!;
    var loaded=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic&&Path.GetFileName(a.Location)==Path.GetFileName(runtime)).ToArray();
    if(loaded.Length>0)Guard.Require(loaded.Length==1&&Path.GetFullPath(loaded[0].Location)==runtime&&loaded[0].ManifestModule.ModuleVersionId.ToString()==mvid&&!loaded[0].GetCustomAttributesData().Any(a=>a.AttributeType.FullName=="System.Runtime.CompilerServices.ReferenceAssemblyAttribute"),"Loaded actual runtime path/MVID/reference mismatch: "+runtime);
   }
  }
  try
  {
   foreach(string name in Frozen.Actors)_=System.Reflection.Assembly.LoadFrom(Path.Combine(AppContext.BaseDirectory,name+".dll"));Audit();
   replay=Replay.Run(fixtures,output);Audit();
   probes=CoverageProbes.Run();Audit();passed=true;
  }
  catch(Exception error){failure=error.ToString();throw;}
  finally
  {
   try{Audit();}finally
   {
    Guard.Save(output,new{passed,manifestSha256=manifestHash,processId=Environment.ProcessId,replay,probes,failure,loaded=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic).Select(a=>new{path=a.Location,mvid=a.ManifestModule.ModuleVersionId}),scope="All 151 frozen public cases in this sole NotInParallel TUnit test. In-flight guards hash immutable actor/fixture/source files and inspect loaded runner paths/MVIDs only; never instrumented runner SHA. Coverage probes are independent product assertions, not genuine corpus rows."});
   }
  }
 }
}
