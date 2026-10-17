using System.Text.Json;
using ReflectionAssembly = global::System.Reflection.Assembly;
[NotInParallel]
public sealed class ObjectReaderContracts
{
 [Test]
 public void AllFrozenCasesOrderedWithIndependentRuntimeAudit()
 {
 string manifest=Environment.GetEnvironmentVariable("XAML_OBJECT_V91_MANIFEST")??throw new InvalidOperationException("Independent launcher manifest required.");string output=Environment.GetEnvironmentVariable("XAML_OBJECT_V91_OBSERVATIONS")??throw new InvalidOperationException("External output required.");string hash=Guard.Hash(manifest);using var doc=JsonDocument.Parse(File.ReadAllText(manifest));string fixture=doc.RootElement.GetProperty("fixture").GetString()!;Guard.Sealed(fixture);
 string? supplemental=doc.RootElement.GetProperty("supplemental").GetString();
 void AuditSupplemental(){if(supplemental is not null){Guard.Require(doc.RootElement.GetProperty("supplementalManifestSha256").GetString()==Guard.SupplementalManifestHash,"Supplemental independent anchor mismatch.");Guard.Supplemental(supplemental);}}
 AuditSupplemental();
 void Audit(){Guard.Require(Guard.Hash(manifest)==hash,"Independent manifest changed.");Guard.Require(Guard.Hash(Path.Combine(fixture,"manifest.json"))==doc.RootElement.GetProperty("fixtureManifestSha256").GetString(),"Fixture manifest anchor changed.");foreach(var b in doc.RootElement.GetProperty("bindings").EnumerateArray()){Guard.Require(Guard.Hash(b.GetProperty("source").GetString()!)==b.GetProperty("sha256").GetString(),"Immutable binding source changed.");if(b.GetProperty("mvid").ValueKind!=JsonValueKind.String)continue;string runtime=b.GetProperty("runtime").GetString()!,mvid=b.GetProperty("mvid").GetString()!;var loaded=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic&&Path.GetFileName(a.Location)==Path.GetFileName(runtime)).ToArray();if(loaded.Length>0)Guard.Require(loaded.Length==1&&Path.GetFullPath(loaded[0].Location)==runtime&&loaded[0].ManifestModule.ModuleVersionId.ToString()==mvid,"Loaded assembly path/MVID mismatch.");}}
 foreach(string name in new[]{"System.Xaml","WindowsBase","RPF.WindowsBase","RPF.Core"})_=ReflectionAssembly.LoadFrom(Path.Combine(AppContext.BaseDirectory,name+".dll"));Audit();
 string previousDirectory=Environment.CurrentDirectory;
 string callDirectory=Path.GetFullPath(doc.RootElement.GetProperty("originalRoot").GetString()!);
 string? actualCallDirectory=null;
 try
 {
  // This sole [NotInParallel] test restores process-wide CWD even on failure.
  Environment.CurrentDirectory=callDirectory;
  actualCallDirectory=Environment.CurrentDirectory;
  Replay.Run(fixture,output,supplemental:supplemental);
 }
 finally
 {
  Environment.CurrentDirectory=previousDirectory;
  Audit();
  AuditSupplemental();
  File.WriteAllText(output+".audit.json",JsonSerializer.Serialize(new{manifestSha256=hash,supplemental,actualCallDirectory,restoredDirectory=Environment.CurrentDirectory,loaded=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic).Select(a=>new{path=a.Location,mvid=a.ManifestModule.ModuleVersionId}),note="In-flight loaded path/MVID audited; independent launcher verifies pristine bytes/SHA before instrumentation and after collector restoration."},Guard.Json));
 }
 }
}
