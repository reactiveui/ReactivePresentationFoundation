using System.Text.Json;
using ReflectionAssembly = global::System.Reflection.Assembly;
[NotInParallel]
public sealed class WriterContracts
{
 [Test]
 public void AllFrozenPublicCollectorRowsWithOptionalIndependentSupplement()
 {
  string manifest=Environment.GetEnvironmentVariable("XAML_WRITER_V116_MANIFEST")??throw new InvalidOperationException("Independent launcher manifest required.");string output=Environment.GetEnvironmentVariable("XAML_WRITER_V116_OUTPUT")??throw new InvalidOperationException("External output required.");string manifestHash=Guard.Hash(manifest);using var doc=JsonDocument.Parse(File.ReadAllText(manifest));var root=doc.RootElement;string fixture=root.GetProperty("fixture").GetString()!;
  void Audit()
  {
   Guard.Require(Guard.Hash(manifest)==manifestHash,"Independent prelaunch manifest changed.");Guard.Fixture(fixture);
   Guard.Require(Guard.Hash(Path.Combine(fixture,"manifest.json"))==root.GetProperty("fixtureManifestSha256").GetString(),"Independent packed fixture manifest changed.");
   foreach(var p in root.GetProperty("sourceFiles").EnumerateObject())Guard.Require(Guard.Hash(p.Name)==p.Value.GetString(),"Harness source changed during collection: "+p.Name);
   foreach(var b in root.GetProperty("bindings").EnumerateArray())
   {
    Guard.Require(Guard.Hash(b.GetProperty("source").GetString()!)==b.GetProperty("sha256").GetString(),"Immutable actor/caller input source changed.");
    if(b.GetProperty("mvid").ValueKind!=JsonValueKind.String)continue;
    string runtime=b.GetProperty("runtime").GetString()!,mvid=b.GetProperty("mvid").GetString()!;var loaded=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic&&Path.GetFileName(a.Location)==Path.GetFileName(runtime)).ToArray();
    if(loaded.Length>0)Guard.Require(loaded.Length==1&&Path.GetFullPath(loaded[0].Location)==runtime&&loaded[0].ManifestModule.ModuleVersionId.ToString()==mvid,"Loaded assembly runtime path/MVID mismatch: "+runtime);
   }
  }
  foreach(string name in new[]{"WindowsBase","RPF.Core","RPF.WindowsBase","System.Xaml"})_=ReflectionAssembly.LoadFrom(Path.Combine(AppContext.BaseDirectory,name+".dll"));Audit();
  string previous=Environment.CurrentDirectory,callDirectory=root.GetProperty("canonicalWorkingDirectory").GetString()!;string? actualCallDirectory=null;
  try{Environment.CurrentDirectory=callDirectory;actualCallDirectory=Environment.CurrentDirectory;Replay.Run(fixture,output);}
  finally
  {
   Environment.CurrentDirectory=previous;
   try{Audit();}finally{Guard.Save(output+".audit.json",new{manifestSha256=manifestHash,actualCallDirectory,restoredDirectory=Environment.CurrentDirectory,loaded=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic).Select(a=>new{path=a.Location,mvid=a.ManifestModule.ModuleVersionId}),scope="In-flight immutable-source SHA and loaded runtime path/MVID only. Launcher proves runner bytes/SHA before instrumentation and after collector restoration."});}
  }
 }
}
