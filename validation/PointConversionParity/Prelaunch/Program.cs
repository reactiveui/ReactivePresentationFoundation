using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

var frozen = Path.GetFullPath(args[0]);
var runner = Path.GetFullPath(args[1]);
var canonicalCaller = Path.GetFullPath(args[2]);
var test = Path.GetFullPath(args[3]);
var oracle = Path.GetFullPath(args[4]);
var prefix = Path.GetFullPath(args[5]);
Directory.CreateDirectory(Path.GetDirectoryName(prefix)!);
foreach (var original in Directory.GetFiles(frozen).Where(IsBinary))
{
    var copy = Path.Combine(runner,Path.GetFileName(original));
    if (!File.Exists(copy) || Hash(original) != Hash(copy) || (Path.GetExtension(original) == ".dll" && Mvid(original) != Mvid(copy))) throw new InvalidDataException("Prelaunch actor copy mismatch: " + copy);
}
var callerCopy = Path.Combine(runner, Path.GetFileName(canonicalCaller));
if (Hash(canonicalCaller) != Hash(callerCopy) || Mvid(canonicalCaller) != Mvid(callerCopy)) throw new InvalidDataException("Canonical caller copy mismatch.");
var paths = Directory.GetFiles(frozen).Concat(Directory.GetFiles(runner)).Concat(Directory.GetFiles(Path.GetDirectoryName(test)!)).Where(IsBinary).Append(canonicalCaller).Append(Path.ChangeExtension(canonicalCaller,".pdb")).Distinct().Order(StringComparer.Ordinal).ToArray();
var hashes = paths.ToDictionary(path => path, Hash);
var runtime = new[] { File.Exists(Path.Combine(runner,"RPF.WindowsBase.dll")) ? "RPF.WindowsBase.dll" : "WindowsBase.dll", File.Exists(Path.Combine(runner,"RPF.System.Xaml.dll")) ? "RPF.System.Xaml.dll" : "System.Xaml.dll", Path.GetFileName(canonicalCaller) }.Select(file => { var path=Path.Combine(runner,file); using var pe=new PEReader(File.OpenRead(path)); var reader=pe.GetMetadataReader(); return new { name=reader.GetString(reader.GetAssemblyDefinition().Name),path,mvid=Mvid(path) }; }).ToArray();
var manifest = prefix + "-prelaunch.json";
File.WriteAllText(manifest,JsonSerializer.Serialize(new { frozen,runner,canonicalCaller,files=hashes,runtime },new JsonSerializerOptions { WriteIndented=true }));
var manifestHash = Hash(manifest);
var start = new ProcessStartInfo("/workspace/toolchains/dotnet/dotnet");
start.ArgumentList.Add(test);
foreach (var option in args.Skip(6)) start.ArgumentList.Add(option);
start.Environment["POINT_ACTOR"]=runner;
start.Environment["POINT_CALLER"]=callerCopy;
start.Environment["POINT_ORACLE"]=oracle;
start.Environment["POINT_MANIFEST"]=manifest;
start.Environment["POINT_OBSERVATION"]=prefix+"-runtime.json";
start.Environment["COMPlus_ReadyToRun"]="0";
using var process=Process.Start(start)!;
process.WaitForExit();
var restored=hashes.All(pair=>Hash(pair.Key)==pair.Value) && Hash(manifest)==manifestHash;
File.WriteAllText(prefix+"-restore.json",JsonSerializer.Serialize(new {process.ExitCode,restored,manifestHash,files=paths.ToDictionary(path=>path,Hash)},new JsonSerializerOptions {WriteIndented=true}));
if (!restored) throw new InvalidDataException("Frozen originals or collector-restored binaries changed.");
Environment.ExitCode=process.ExitCode;
static bool IsBinary(string path)=>Path.GetExtension(path) is ".dll" or ".pdb";
static string Hash(string path)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static Guid Mvid(string path){using var pe=new PEReader(File.OpenRead(path));var reader=pe.GetMetadataReader();return reader.GetGuid(reader.GetModuleDefinition().Mvid);}
