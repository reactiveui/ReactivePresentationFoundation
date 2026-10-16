using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
var path = Path.GetFullPath(args[0]);
try
{
    var assembly = new OfficialContext().LoadFromAssemblyPath(path);
    var dispatcher = assembly.GetType("System.Windows.Threading.Dispatcher", true)!.GetProperty("CurrentDispatcher")!.GetValue(null)!;
    var hooks = dispatcher.GetType().GetProperty("Hooks")!.GetValue(dispatcher);
    Console.WriteLine(JsonSerializer.Serialize(new { observed = true, path, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), hooksType = hooks!.GetType().FullName }));
    return 0;
}
catch (Exception error)
{
    Console.WriteLine(JsonSerializer.Serialize(new { observed = false, path, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), error = error.ToString(), boundary = "Public CurrentDispatcher/Hooks only; no implementation-body inspection or private injection." }, new JsonSerializerOptions { WriteIndented = true }));
    return 2;
}
sealed class OfficialContext() : AssemblyLoadContext("OfficialHooks", isCollectible: true);
