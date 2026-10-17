using System.Runtime.Loader;
using System.Text.Json;
using ReflectionAssembly = global::System.Reflection.Assembly;
if(args.Length!=4) throw new ArgumentException("Replay XML_ROOT FIXTURE GENUINE_RUNTIME NEW_REPORT");
string root=Path.GetFullPath(args[0]), fixture=Path.GetFullPath(args[1]), genuine=Path.GetFullPath(args[2]), report=Path.GetFullPath(args[3]);
Guard.Require(Environment.Version.ToString()=="10.0.12","Genuine replay requires exact core runtime 10.0.12."); Guard.Require(!File.Exists(report),"Report must be new.");
Guard.Original(root); Guard.Fixture(fixture);
using(var pins=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"records/pins.json")))) foreach(var p in pins.RootElement.GetProperty("runtimeFiles").EnumerateObject()) Guard.Require(Guard.Hash(p.Name)==p.Value.GetString(),"Genuine runtime pin changed: "+p.Name);
AssemblyLoadContext.Default.Resolving+=(context,name)=>{string path=Path.Combine(genuine,name.Name+".dll"); return File.Exists(path)?context.LoadFromAssemblyPath(path):null;};
try { Replay.Run(Path.Combine(fixture,"callers",Guard.Name+".dll"),Path.Combine(fixture,"expected-public-observations.json"),Path.Combine(fixture,"expected-public-node-streams.json"),report,Path.Combine(root,"records/canonical")); }
finally { Guard.Original(root); var actor=AppDomain.CurrentDomain.GetAssemblies().Single(a=>a.GetName().Name=="System.Xaml"); Guard.Require(Guard.Hash(actor.Location)=="dba0b135a53a2c7381bc36ad4d714ff4ecd88713127cdb2040b9d455ec921c48" && Guard.Mvid(actor.Location)=="82506485-7970-479a-9c5a-1a8506ccd7a1","Genuine actor mismatch."); }
