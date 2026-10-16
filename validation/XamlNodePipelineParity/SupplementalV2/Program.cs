using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Rpf.Xaml.NodePipelineParity;

var options = new JsonSerializerOptions { WriteIndented = true };
object Identity(Assembly assembly) => new { assembly = assembly.FullName, assembly.ManifestModule.ModuleVersionId, path = assembly.Location, sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(assembly.Location))), fileVersion = System.Diagnostics.FileVersionInfo.GetVersionInfo(assembly.Location).FileVersion };
if (args.Length == 1 && args[0] == "--identity")
    Console.WriteLine(JsonSerializer.Serialize(new { oracle = Identity(typeof(System.Xaml.XamlWriter).Assembly), caller = Identity(Assembly.GetExecutingAssembly()), coreRuntime = Identity(typeof(object).Assembly) }, options));
else
{
    var results = NodePipelineParityCases.Run();
    foreach (var item in NodePipelineSupplementalCases.Run()) results.Add("supplemental.v2." + item.Key, item.Value);
    Console.WriteLine(JsonSerializer.Serialize(results, options));
}
