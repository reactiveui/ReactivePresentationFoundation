using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 3)
{
    throw new ArgumentException("Usage: Runner <caller.dll> <candidate-directory> <receipt.json>");
}

var callerPath = Path.GetFullPath(args[0]);
var candidateDirectory = Path.GetFullPath(args[1]);
var ownerPath = Path.Combine(candidateDirectory, "ReachFramework.dll");
var output = Path.GetFullPath(args[2]);
var callerBefore = Hash(callerPath);
var ownerHash = Hash(ownerPath);
var context = new FixtureContext(candidateDirectory);
int? marker = null;
object? failure = null;
string? loadedOwnerPath = null;
string? loadedOwnerHash = null;
string? loadedOwnerIdentity = null;
try
{
    var caller = context.LoadFromAssemblyPath(callerPath);
    var method = caller.GetType("ReachSpotLocationParityV3766.Caller", throwOnError: true)!.GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!;
    try
    {
        marker = (int)method.Invoke(null, null)!;
    }
    catch (TargetInvocationException exception) when (exception.InnerException is not null)
    {
        ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
    }

    var owner = context.Assemblies.Single(assembly => assembly.GetName().Name == "ReachFramework");
    loadedOwnerPath = owner.Location;
    loadedOwnerHash = Hash(owner.Location);
    loadedOwnerIdentity = owner.FullName;
}
catch (Exception exception)
{
    failure = Describe(exception);
}

var callerAfter = Hash(callerPath);
var passed = failure is null
    && marker == 43
    && callerBefore == callerAfter
    && loadedOwnerPath == ownerPath
    && loadedOwnerHash == ownerHash
    && loadedOwnerIdentity == "ReachFramework, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";
var receipt = new
{
    passed,
    marker,
    failure,
    callerPath,
    callerSha256Before = callerBefore,
    callerSha256After = callerAfter,
    expectedOwnerPath = ownerPath,
    expectedOwnerSha256 = ownerHash,
    loadedOwnerPath,
    loadedOwnerHash,
    loadedOwnerIdentity,
    scope = "Unchanged genuine-reference caller in an isolated managed load context; passive SpotLocation construction and property storage only. No Microsoft implementation execution, XPS package, signature XML, signing, printing, native, or Windows behavior claim.",
};
Directory.CreateDirectory(Path.GetDirectoryName(output)!);
File.WriteAllText(output, JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine);
Console.WriteLine(JsonSerializer.Serialize(receipt));
context.Unload();
return passed ? 0 : 1;

static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static object Describe(Exception exception) => new { type = exception.GetType().FullName, exception.Message, exception.StackTrace, inner = exception.InnerException is null ? null : Describe(exception.InnerException) };

sealed class FixtureContext(string directory) : AssemblyLoadContext("ReachSpotLocationParityV3766", isCollectible: true)
{
    protected override Assembly? Load(AssemblyName assemblyName)
    {
        var path = Path.Combine(directory, assemblyName.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}
