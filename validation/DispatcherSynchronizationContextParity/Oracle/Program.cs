using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
var path = Path.GetFullPath(args[0]);
try
{
    var assembly = new OfficialContext().LoadFromAssemblyPath(path);
    var context = (SynchronizationContext)Activator.CreateInstance(assembly.GetType("System.Windows.Threading.DispatcherSynchronizationContext", true)!)!;
    using var signal = new ManualResetEvent(true);
    var result = context.Wait([signal.SafeWaitHandle.DangerousGetHandle()], false, 0);
    Console.WriteLine(JsonSerializer.Serialize(new { observed = true, path, sha256 = Hash(path), waitResult = result, notificationRequired = context.IsWaitNotificationRequired() }));
    return 0;
}
catch (Exception error)
{
    Console.WriteLine(JsonSerializer.Serialize(new { observed = false, path, sha256 = Hash(path), error = error.ToString(), boundary = "Public parameterless DispatcherSynchronizationContext constructor/Wait only; no implementation-body inspection or private injection.", portablePolicy = "Managed dispatcher wait delegates to SynchronizationContext.WaitHelper and does not pump the managed queue. No native Windows/COM wait pumping claim." }, new JsonSerializerOptions { WriteIndented = true }));
    return 2;
}
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
sealed class OfficialContext() : AssemblyLoadContext("OfficialSynchronizationContext", isCollectible: true);
