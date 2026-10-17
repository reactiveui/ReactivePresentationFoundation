using System.Reflection;
using System.Text.Json;

[NotInParallel]
public sealed class AmbientAccessContracts
{
 [Test]
 public void AllFrozenPublicCasesAgainstActualDlls()
 {
  string manifest=Environment.GetEnvironmentVariable("AMBIENT_ACCESS_V208_MANIFEST")??throw new InvalidOperationException("Independent launcher required.");
  string output=Environment.GetEnvironmentVariable("AMBIENT_ACCESS_V208_OUTPUT")??throw new InvalidOperationException("External audit required.");string hash=Guard.Hash(manifest);
  using var doc=JsonDocument.Parse(File.ReadAllText(manifest));var root=doc.RootElement;string fixtures=root.GetProperty("fixtures").GetString()!;
  void Audit()
  {
   Guard.Require(Guard.Hash(manifest)==hash,"Immutable launch manifest changed.");Frozen.Verify(fixtures);
   foreach(var p in root.GetProperty("sourceFiles").EnumerateObject())Guard.Require(Guard.Hash(p.Name)==p.Value.GetString(),"Immutable source changed: "+p.Name);
   foreach(var b in root.GetProperty("bindings").EnumerateArray())Guard.Require(Guard.Hash(b.GetProperty("source").GetString()!)==b.GetProperty("sha256").GetString(),"Immutable actor/fixture source changed.");
   foreach(var p in root.GetProperty("runnerManaged").EnumerateObject())
   {
    var loaded=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic&&Path.GetFileName(a.Location)==Path.GetFileName(p.Name)).ToArray();
    Guard.Require(loaded.Length==0||loaded.Length==1&&Path.GetFullPath(loaded[0].Location)==p.Name&&loaded[0].ManifestModule.ModuleVersionId.ToString()==p.Value.GetString(),"Loaded runner path/MVID mismatch: "+p.Name);
   }
  }
  object[] Identities()=>AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic&&Frozen.Actors.Contains(a.GetName().Name,StringComparer.Ordinal)).Select(a=>(object)new{a.FullName,path=a.Location,mvid=a.ManifestModule.ModuleVersionId,loadContext=System.Runtime.Loader.AssemblyLoadContext.GetLoadContext(a)?.Name}).ToArray();
  bool passed=false;object? proof=null;string? failure=null;object[] actorsBefore=[],actorsAfter=[];
  try
  {
   foreach(string name in Frozen.Actors)_=System.Reflection.Assembly.Load(new AssemblyName(name));Audit();
   var sx=System.Reflection.Assembly.Load(new AssemblyName("System.Xaml"));var ex=System.Reflection.Assembly.Load(new AssemblyName("System.Windows.Extensions"));
   Guard.Require(sx.GetType("System.Xaml.AmbientPropertyValue",true)!.Assembly==sx&&sx.GetType("System.Xaml.IAmbientProvider",true)!.Assembly==sx,"Both promoted declarations must be actual System.Xaml owners.");
   Guard.Require(ex.FullName==Frozen.ExtensionsIdentity&&sx.GetType("System.Xaml.Permissions.XamlAccessLevel",true)!.Assembly==ex,"Actual System.Xaml AccessLevel must forward to the exact genuine external owner.");
   actorsBefore=Identities();proof=Replay.Run(fixtures,output);actorsAfter=Identities();Audit();passed=true;
  }
  catch(Exception error){failure=error.ToString();throw;}
  finally
  {
   try{Audit();}finally{Guard.Save(output,new{passed,proof,failure,actorsBefore,actorsAfter,manifestSha256=hash,loaded=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic).Select(a=>new{a.FullName,path=a.Location,mvid=a.ManifestModule.ModuleVersionId,loadContext=System.Runtime.Loader.AssemblyLoadContext.GetLoadContext(a)?.Name}),audit="During instrumentation only immutable source SHA and loaded runner path/MVID guards; no mutable runner byte hashes. Independent launcher enforces complete pre/post bytes and recursive inventory."});}
  }
 }
}
