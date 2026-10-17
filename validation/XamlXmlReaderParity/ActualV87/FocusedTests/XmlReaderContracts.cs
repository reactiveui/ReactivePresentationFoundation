using System.Text.Json;
using ReflectionAssembly = global::System.Reflection.Assembly;
[NotInParallel]
public sealed class XmlReaderContracts
{
 [Test]
 public void All113FrozenRowsOrderedAndIndependentRuntimeAudit()
 {
  string manifest=Environment.GetEnvironmentVariable("XAML_XML_V87_MANIFEST")??throw new InvalidOperationException("Independent launcher manifest required.");
  string output=Environment.GetEnvironmentVariable("XAML_XML_V87_OBSERVATIONS")??throw new InvalidOperationException("External observation destination required.");
  using var document=JsonDocument.Parse(File.ReadAllText(manifest));
  string root=document.RootElement.GetProperty("originalRoot").GetString()!;
  string? supplemental=document.RootElement.TryGetProperty("supplementalRoot",out var supplementalRoot)&&supplementalRoot.ValueKind==JsonValueKind.String?supplementalRoot.GetString():null;
  string manifestHash=Guard.Hash(manifest);
  foreach(string name in new[]{"System.Xaml","WindowsBase","RPF.WindowsBase","RPF.Core",Guard.Name}) _=ReflectionAssembly.LoadFrom(Path.Combine(AppContext.BaseDirectory,name+".dll"));
  Guard.Original(root); Guard.Loaded(manifest);
  if(supplemental is not null) Guard.SupplementalFixture(supplemental);
  string previousWorkingDirectory=Directory.GetCurrentDirectory();
  string? replayWorkingDirectory=null;
  Exception? lastFailure=null; var suites=new List<object>();
  try
  {
   // TUnit can select the runner directory after the launcher sets its process directory.
   // This sole [NotInParallel] test restores that directory even when replay fails.
   Directory.SetCurrentDirectory(root);
   replayWorkingDirectory=Directory.GetCurrentDirectory();
   try
   {
    Replay.Run(Path.Combine(AppContext.BaseDirectory,Guard.Name+".dll"),Path.Combine(AppContext.BaseDirectory,"expected-public-observations.json"),Path.Combine(AppContext.BaseDirectory,"expected-public-node-streams.json"),output,bindingManifest:manifest);
    suites.Add(new{name="canonical",cases=113,passed=true,error=(string?)null});
   }
   catch(Exception e) { lastFailure=e; suites.Add(new{name="canonical",cases=113,passed=false,error=e.ToString()}); }
   if(supplemental is not null)
   {
    try
    {
     _=ReflectionAssembly.LoadFrom(Path.Combine(AppContext.BaseDirectory,Guard.SupplementalName+".dll")); Guard.Loaded(manifest);
     Replay.Run(Path.Combine(AppContext.BaseDirectory,Guard.SupplementalName+".dll"),Path.Combine(AppContext.BaseDirectory,"SupplementalV119/source/expected-public-observations.json"),null,output+".supplemental-v119.json",bindingManifest:manifest,supplemental:true);
     suites.Add(new{name="supplemental-v119",cases=54,passed=true,error=(string?)null});
    }
    catch(Exception e) { lastFailure=e; suites.Add(new{name="supplemental-v119",cases=54,passed=false,error=e.ToString()}); }
   }
   if(lastFailure is not null) throw lastFailure;
  }
  finally
  {
   Directory.SetCurrentDirectory(previousWorkingDirectory);
   File.WriteAllText(output+".suites.json",JsonSerializer.Serialize(new{scope="All suites execute in this one unfiltered test process; later suites continue after earlier behavior failures.",processId=Environment.ProcessId,expectedCases=supplemental is null?113:167,suites},Guard.Json));
   if(supplemental is not null) Guard.SupplementalFixture(supplemental);
   Guard.Loaded(manifest); Guard.Original(root); Guard.Require(Guard.Hash(manifest)==manifestHash,"Independent manifest changed during collector.");
   File.WriteAllText(output+".audit.json",JsonSerializer.Serialize(new{beforeAndAfter=true,manifestSha256=manifestHash,supplementalRoot=supplemental,previousWorkingDirectory,replayWorkingDirectory,restoredWorkingDirectory=Directory.GetCurrentDirectory(),loaded=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic).Select(a=>new{path=a.Location,mvid=a.ManifestModule.ModuleVersionId})},Guard.Json));
  }
 }
}
