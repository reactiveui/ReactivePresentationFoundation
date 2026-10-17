using System.Text.Json;
using ReflectionAssembly = global::System.Reflection.Assembly;
if(args.Length!=2)throw new ArgumentException("Replay FIXTURE NEW_EXTERNAL_OUTPUT");
Guard.Require(Environment.GetEnvironmentVariable("COMPlus_ReadyToRun")=="0","ReadyToRun=0 required.");
foreach(var item in new[]{("WindowsBase","1bbb63072d40ee2c40792b20866742fed08283ef5484b1e344c4f24c3caac713"),("System.Xaml","dba0b135a53a2c7381bc36ad4d714ff4ecd88713127cdb2040b9d455ec921c48")}){string path=Path.Combine(AppContext.BaseDirectory,item.Item1+".dll");Guard.Require(Guard.Hash(path)==item.Item2,"Genuine 10.0.12 runtime required.");_=ReflectionAssembly.LoadFrom(path);}
string fixture=Path.GetFullPath(args[0]),output=Path.GetFullPath(args[1]);Guard.Fixture(fixture);var before=Guard.Inventory([fixture,AppContext.BaseDirectory]);
using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(fixture,"manifest.json")));string previous=Environment.CurrentDirectory;
try{Environment.CurrentDirectory=doc.RootElement.GetProperty("originalRoot").GetString()!;Replay.Run(fixture,output);}
finally{Environment.CurrentDirectory=previous;Guard.Require(Guard.Same(before,Guard.Inventory([fixture,AppContext.BaseDirectory])),"Genuine replay modified immutable inputs.");Guard.Save(output+".audit.json",new{restoredDirectory=previous,loaded=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic).Select(a=>new{path=a.Location,mvid=a.ManifestModule.ModuleVersionId,sha256=Guard.Hash(a.Location)})});}
