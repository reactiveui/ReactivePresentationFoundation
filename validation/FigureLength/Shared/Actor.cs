using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
public static class FigureLengthActor
{
    public static string Run(string actorPath,string callerPath)
    {
        var actor = Path.GetFullPath(actorPath);
        var context = new ActorContext(Path.GetDirectoryName(actor)!);
        var product = context.LoadFromAssemblyPath(actor);
        var expectedPath = Environment.GetEnvironmentVariable("FIGURE_LENGTH_EXPECTED_ACTOR_PATH");
        if (expectedPath is not null)
        {
            using var receipt = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("FIGURE_LENGTH_EXECUTION_RECEIPT")!));
            var expectedHash = Environment.GetEnvironmentVariable("FIGURE_LENGTH_ORIGINAL_SHA256");
            var coverage = Environment.GetEnvironmentVariable("FIGURE_LENGTH_COVERAGE") == "1";
            if (product.Location != expectedPath || product.ManifestModule.ModuleVersionId != Guid.Parse(Environment.GetEnvironmentVariable("FIGURE_LENGTH_EXPECTED_MVID")!) || receipt.RootElement.GetProperty("files").GetProperty(actor).GetString() != expectedHash || receipt.RootElement.GetProperty("coverage").GetBoolean() != coverage || (!coverage && Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actor))) != expectedHash)) throw new InvalidOperationException("Loaded actor differs from independent prelaunch receipt.");
        }
        var consumer = context.LoadFromAssemblyPath(Path.GetFullPath(callerPath));
        if (expectedPath is not null)
        {
            using var receipt = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("FIGURE_LENGTH_EXECUTION_RECEIPT")!));
            if (consumer.Location != Path.GetFullPath(callerPath) || consumer.ManifestModule.ModuleVersionId != Guid.Parse(Environment.GetEnvironmentVariable("FIGURE_LENGTH_CALLER_EXPECTED_MVID")!) || receipt.RootElement.GetProperty("files").GetProperty(consumer.Location).GetString() != Environment.GetEnvironmentVariable("FIGURE_LENGTH_CALLER_ORIGINAL_SHA256")) throw new InvalidOperationException("Canonical consumer differs from independent prelaunch receipt.");
        }
        using var scope = context.EnterContextualReflection();
        var result = (string)consumer.GetType("FigureLengthCalls",true)!.GetMethod("Run")!.Invoke(null,null)!;
        return JsonSerializer.Serialize(new { actor, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actor))), mvid = product.ManifestModule.ModuleVersionId, caller = Path.GetFullPath(callerPath), callerMvid = consumer.ManifestModule.ModuleVersionId, callerSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(callerPath))), rows = JsonSerializer.Deserialize<JsonElement>(result) },new JsonSerializerOptions { WriteIndented = true });
    }
    private sealed class ActorContext(string directory) : AssemblyLoadContext("FigureLengthCanonicalConsumer",true)
    {
        protected override Assembly? Load(AssemblyName name) { var path = Path.Combine(directory,name.Name + ".dll"); return File.Exists(path) && name.Name is not ("System.Runtime" or "System.ComponentModel.TypeConverter") ? LoadFromAssemblyPath(path) : null; }
    }
}
