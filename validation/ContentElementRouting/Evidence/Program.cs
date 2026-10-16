using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
var root=Path.GetFullPath(args[1]);var records=Path.GetFullPath(args[2]);Directory.CreateDirectory(records);var configuration=args.Length>3?args[3]:"Release";
var sourcePaths=new[]{"src/RPF.PresentationCore/ContentElement.cs","src/RPF.PresentationCore/ContentElement.Routing.cs","src/RPF.PresentationCore/RoutedEventHandlerRegistration.cs","src/RPF.PresentationCore/RoutedEventRouteEntry.cs","src/RPF.PresentationCore/UIElement.cs"};
if(args[0]=="capture")
{
    var baseline=Git("rev-parse","HEAD").Trim();File.WriteAllText(Path.Combine(records,"baseline.txt"),baseline+"\n");
    var files=new List<object>();
    foreach(var path in sourcePaths){var existsAtBaseline=Git("ls-tree","--name-only",baseline,"--",path).Length!=0;var diff=Git("diff","--unified=0",baseline,"--",path);File.WriteAllText(Path.Combine(records,Path.GetFileName(path)+".diff"),existsAtBaseline?diff:File.ReadAllText(Path.Combine(root,path)));var ranges=new List<object>();foreach(Match match in DiffPattern.Hunk().Matches(diff)){var start=int.Parse(match.Groups[1].Value);var length=match.Groups[2].Success?int.Parse(match.Groups[2].Value):1;if(length>0)ranges.Add(new{start,end=start+length-1});}files.Add(new{path,ranges=existsAtBaseline?(object)ranges:null});}
    File.WriteAllText(Path.Combine(records,"changed-lines.json"),JsonSerializer.Serialize(new{baseline,files},Options()));
    var tracked=sourcePaths.Select(p=>Path.Combine(root,p)).Concat(Directory.GetFiles(Path.Combine(root,"validation/ContentElementRouting"),"*",SearchOption.AllDirectories).Where(p=>p.EndsWith(".cs",StringComparison.Ordinal)||p.EndsWith(".csproj",StringComparison.Ordinal)||p.EndsWith(".props",StringComparison.Ordinal)||p.EndsWith(".targets",StringComparison.Ordinal)).Where(p=>!p.Contains("/obj/",StringComparison.Ordinal)&&!p.Contains("/bin/",StringComparison.Ordinal)));
    foreach(var project in new[]{"RPF.Core","RPF.WindowsBase","RPF.System.Xaml","RPF.PresentationCore","RPF.PresentationFramework"})tracked=tracked.Concat(Directory.GetFiles(Path.Combine(root,"src",project,"bin",configuration,"net10.0"),"*",SearchOption.TopDirectoryOnly).Where(IsBinary));
    foreach(var project in new[]{"FocusedTests","Genuine"})tracked=tracked.Concat(Directory.GetFiles(Path.Combine(root,"validation/ContentElementRouting",project,"bin",configuration,"net10.0"),"*",SearchOption.TopDirectoryOnly).Where(IsBinary));
    var reference=Path.Combine(Environment.GetEnvironmentVariable("NUGET_PACKAGES")!,"microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0");tracked=tracked.Concat(new[]{Path.Combine(reference,"PresentationCore.dll"),Path.Combine(reference,"PresentationCore.xml"),Path.Combine(reference,"WindowsBase.dll"),Path.Combine(root,"Directory.Build.props"),Path.Combine(root,"Directory.Build.targets"),Path.Combine(root,"Directory.Packages.props")});
    var hashes=tracked.Distinct().Order().ToDictionary(p=>p,p=>Hash(p));File.WriteAllText(Path.Combine(records,"inputs-before.json"),JsonSerializer.Serialize(hashes,Options()));
    var copy=Path.Combine(root,"validation/ContentElementRouting/FocusedTests/bin",configuration,"net10.0");var matches=new List<object>();
    foreach(var (project,file) in new[]{("RPF.Core","RPF.Core.dll"),("RPF.WindowsBase","RPF.WindowsBase.dll"),("RPF.System.Xaml","System.Xaml.dll"),("RPF.PresentationCore","PresentationCore.dll"),("RPF.PresentationFramework","PresentationFramework.dll")}){var original=Path.Combine(root,"src",project,"bin",configuration,"net10.0",file);var copied=Path.Combine(copy,file);if(Hash(original)!=Hash(copied))throw new InvalidOperationException("Execution copy differs: "+copied);matches.Add(new{original,copied,sha256=Hash(original)});}
    var caller=Path.Combine(root,"validation/ContentElementRouting/Genuine/bin",configuration,"net10.0/ContentElementRouting.Genuine.dll");var copiedCaller=Path.Combine(copy,Path.GetFileName(caller));if(Hash(caller)!=Hash(copiedCaller))throw new InvalidOperationException("Caller execution copy differs");matches.Add(new{original=caller,copied=copiedCaller,sha256=Hash(caller)});File.WriteAllText(Path.Combine(records,"execution-copies.json"),JsonSerializer.Serialize(matches,Options()));Console.WriteLine("Pinned sources, references, product dependencies, PDBs, unchanged caller, and exact execution copies.");
}
else if(args[0]=="verify")
{
    var before=JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(Path.Combine(records,"inputs-before.json")))!;var differences=before.Where(p=>!File.Exists(p.Key)||Hash(p.Key)!=p.Value).Select(p=>p.Key).ToArray();File.WriteAllText(Path.Combine(records,"inputs-after.json"),JsonSerializer.Serialize(new{passed=differences.Length==0,differences,hashes=before.Keys.ToDictionary(p=>p,p=>File.Exists(p)?Hash(p):"MISSING")},Options()));if(differences.Length!=0)throw new InvalidOperationException("Pinned inputs changed: "+string.Join(", ",differences));Console.WriteLine("All pinned inputs unchanged after execution.");
}
else throw new ArgumentException("capture or verify");
string Git(params string[] arguments){var info=new ProcessStartInfo("git"){WorkingDirectory=root,RedirectStandardOutput=true,RedirectStandardError=true};foreach(var argument in arguments)info.ArgumentList.Add(argument);using var process=Process.Start(info)!;var result=process.StandardOutput.ReadToEnd();var error=process.StandardError.ReadToEnd();process.WaitForExit();if(process.ExitCode!=0)throw new InvalidOperationException(error);return result;}
static bool IsBinary(string p)=>p.EndsWith(".dll",StringComparison.Ordinal)||p.EndsWith(".pdb",StringComparison.Ordinal)||p.EndsWith(".deps.json",StringComparison.Ordinal)||p.EndsWith(".runtimeconfig.json",StringComparison.Ordinal);
static string Hash(string p)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p)));
static JsonSerializerOptions Options()=>new(){WriteIndented=true};
internal static partial class DiffPattern
{
    [GeneratedRegex(@"@@ -\d+(?:,\d+)? \+(\d+)(?:,(\d+))? @@")]
    internal static partial Regex Hunk();
}
