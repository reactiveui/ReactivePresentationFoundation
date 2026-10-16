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
    var result = NodePipelineParityCases.Run();
    if (args.Length == 2 && args[0] == "--audit")
        File.WriteAllText(args[1], JsonSerializer.Serialize(AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && a.Location.Length > 0).OrderBy(a => a.FullName, StringComparer.Ordinal).Select(Identity).ToArray(), options));
    Console.WriteLine(JsonSerializer.Serialize(result, options));
}
