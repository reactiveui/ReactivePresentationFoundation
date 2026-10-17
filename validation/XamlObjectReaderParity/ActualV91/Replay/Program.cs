using ReflectionAssembly = global::System.Reflection.Assembly;
if(args.Length<2)throw new ArgumentException("Replay FIXTURE EXTERNAL_OUTPUT [--freeze]");
foreach(string name in new[]{"WindowsBase","System.Xaml"})_=ReflectionAssembly.LoadFrom(Path.Combine(AppContext.BaseDirectory,name+".dll"));
Guard.Require(Guard.Hash(Path.Combine(AppContext.BaseDirectory,"System.Xaml.dll"))=="dba0b135a53a2c7381bc36ad4d714ff4ecd88713127cdb2040b9d455ec921c48","Genuine 10.0.12 runtime only.");
Replay.Run(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]),args.Contains("--freeze"));
System.IO.File.WriteAllText(Path.GetFullPath(args[1])+".runtime-audit.json",System.Text.Json.JsonSerializer.Serialize(new{workingDirectory=Environment.CurrentDirectory,framework=System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,readyToRun=Environment.GetEnvironmentVariable("COMPlus_ReadyToRun"),processors=Environment.GetEnvironmentVariable("DOTNET_PROCESSOR_COUNT"),loaded=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic).Select(a=>new{path=a.Location,mvid=a.ManifestModule.ModuleVersionId,sha256=Guard.Hash(a.Location)})},Guard.Json));
