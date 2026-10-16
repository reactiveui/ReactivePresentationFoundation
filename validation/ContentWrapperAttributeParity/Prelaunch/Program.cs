using System.Diagnostics;
using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

var root = Path.GetFullPath(args[0]);
var actor = Path.GetFullPath(args[1]);
var label = args[2];
var home = Path.Combine(root, "validation/ContentWrapperAttributeParity");
var records = Path.Combine(home, "records");
var runner = Path.Combine(home, "runner-" + label);
if (Directory.Exists(runner)) Directory.Delete(runner, true);
Directory.CreateDirectory(runner);
var source = Path.Combine(root, "src/RPF.System.Xaml/Markup/ContentWrapperAttribute.cs");
Require(Hash(source) == "a52879aaa5d136f72c0b73f0715313364246fd93277f1871e21b94ab53da40f8", "Frozen source differs");
var files = new List<object>();
var before = new Dictionary<string,string>();
foreach (var file in Directory.GetFiles(Path.Combine(home,"FocusedTests/bin/Release/net10.0"))) File.Copy(file,Path.Combine(runner,Path.GetFileName(file)),true);
foreach (var name in new[] { "System.Xaml.dll", "System.Xaml.pdb", "Caller.dll", "Caller.pdb" })
{
    var original = name.StartsWith("Caller",StringComparison.Ordinal) ? Path.Combine(records,"frozen",name) : Path.Combine(actor,name);
    if(name.StartsWith("Caller",StringComparison.Ordinal))
    {
        Directory.CreateDirectory(Path.GetDirectoryName(original)!);
        using var compressed=File.OpenRead(original+".gz");
        using var gzip=new GZipStream(compressed,CompressionMode.Decompress);
        using var output=File.Create(original);
        gzip.CopyTo(output);
    }
    var execution=Path.Combine(runner,name);
    File.Copy(original,execution,true);
    Require(Hash(original)==Hash(execution),"Prelaunch copy differs");
    if (name == "Caller.dll") Require(Hash(original)=="482b45f63973742fdcf2e2c4bf54d2a504243cc6048a2a3cdca86cde2905e2fa", "Frozen canonical caller differs");
    if (name == "Caller.pdb") Require(Hash(original)=="36e7efbcda67c4b969849616c43f03a6dc2b0bd996d918aa0dadd862c9bf105a", "Frozen canonical caller PDB differs");
    before[original]=Hash(original);
    before[execution]=Hash(execution);
    files.Add(new {original, execution, sha256=Hash(original), mvid=name.EndsWith(".dll",StringComparison.Ordinal) ? Mvid(original).ToString() : null});
}
var manifest = new {source, sourceSha256=Hash(source), files};
File.WriteAllText(Path.Combine(runner,"manifest.json"),JsonSerializer.Serialize(manifest,new JsonSerializerOptions {WriteIndented=true}));
File.Copy(Path.Combine(runner,"manifest.json"),Path.Combine(records,label+"-prelaunch.json"),true);
File.Copy(Path.Combine(records,"oracle.json"),Path.Combine(runner,"oracle.json"));
var report=Path.Combine(records,label+"-coverage.cobertura.xml");
Run("tests",[Path.Combine(runner,"FocusedTests.dll"),"--coverage","--coverage-output-format","cobertura","--coverage-output",report,"--results-directory",Path.Combine(runner,"results")]);
foreach(var pair in before) Require(Hash(pair.Key)==pair.Value,"Original or restored runner hash differs: "+pair.Key);
Require(Hash(source)==manifest.sourceSha256,"Source changed during collection");
File.Copy(Path.Combine(runner,"observations.json"),Path.Combine(records,label+"-observations.json"),true);
File.Copy(Path.Combine(runner,"runtime-identity.json"),Path.Combine(records,label+"-runtime-identity.json"),true);
var bcl="/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
var reference="/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
var metadata=Path.Combine(home,"Metadata/bin/Release/net10.0/Metadata.dll");
Run("metadata",[metadata,reference,bcl,Path.Combine(Path.GetDirectoryName(metadata)!,"System.Reflection.MetadataLoadContext.dll"),Path.Combine(records,label+"-metadata.json"),Path.Combine(actor,"System.Xaml.dll")]);
Require(JsonNode.DeepEquals(JsonNode.Parse(File.ReadAllText(Path.Combine(records,"reference-metadata.json"))),JsonNode.Parse(File.ReadAllText(Path.Combine(records,label+"-metadata.json")))),"Canonical metadata differs");
Run("gate",[Path.Combine(root,"validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll"),"--source-root",root,"--report",report,"--receipt",Path.Combine(records,label+"-coverage-receipt.json"),"--file","src/RPF.System.Xaml/Markup/ContentWrapperAttribute.cs"]);
using(var original=File.OpenRead(report)) using(var output=File.Create(report+".gz")) using(var gzip=new GZipStream(output,CompressionLevel.SmallestSize)) original.CopyTo(gzip);
File.WriteAllText(Path.Combine(records,label+"-restoration.json"),JsonSerializer.Serialize(new {before, after=before.ToDictionary(x=>x.Key,x=>Hash(x.Key)),allOriginalsAndCopiesRestored=true,sourceSha256=Hash(source)},new JsonSerializerOptions {WriteIndented=true}));
Console.WriteLine("PASS canonical metadata/all oracle rows/path+MVID/original+copy SHA restoration/whole file gate");
void Run(string name,string[] arguments)
{
    var start=new ProcessStartInfo("/workspace/toolchains/dotnet/dotnet") {WorkingDirectory=root,RedirectStandardOutput=true,RedirectStandardError=true};
    foreach(var argument in arguments)start.ArgumentList.Add(argument);
    start.Environment["COMPlus_ReadyToRun"]="0";
    start.Environment["DOTNET_PROCESSOR_COUNT"]="2";
    using var process=Process.Start(start)!;
    var stdout=process.StandardOutput.ReadToEndAsync();
    var stderr=process.StandardError.ReadToEndAsync();
    process.WaitForExit();
    var log=stdout.GetAwaiter().GetResult()+stderr.GetAwaiter().GetResult();
    File.WriteAllText(Path.Combine(records,label+"-"+name+".log"),log);
    Require(process.ExitCode==0,name+" failed: "+log);
}
static string Hash(string path)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static Guid Mvid(string path){using var file=File.OpenRead(path);using var pe=new PEReader(file);var metadata=pe.GetMetadataReader();return metadata.GetGuid(metadata.GetModuleDefinition().Mvid);}
static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
