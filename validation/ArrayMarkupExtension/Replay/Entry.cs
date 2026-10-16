using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Markup;

namespace ArrayMarkupAdmission.Replay;

// The Original frozen coupled and supplemental genuine public-reference actors, unchanged physical DLLs. One case per fresh host process.
public static class Entry
{
    public static int Run()
    {
        var owner = typeof(MarkupExtension).Assembly;
        var path = Path.GetFullPath(owner.Location);
        var sha = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
        var expectedPath = Required("RPF_ARRAY_SX_PATH");
        var expectedSha = Required("RPF_ARRAY_SX_SHA");
        var context = AssemblyLoadContext.GetLoadContext(owner)!;
        var previousContext = CurrentContext();
        if (path != Path.GetFullPath(expectedPath) || sha != expectedSha || context == AssemblyLoadContext.Default
            || (previousContext is not null && !ReferenceEquals(previousContext, context)))
        {
            throw new InvalidDataException("Require exact private owner and a fresh contextual-reflection entry.");
        }

        object observation;
        string json;
        using (context.EnterContextualReflection())
        {
            var name = Required("RPF_ARRAY_CASE");
            var kind = Required("RPF_ARRAY_KIND");
            if (kind is not ("null" or "array" or "array-extra")) throw new InvalidDataException("Unreviewed replay kind.");
            observation = kind == "array-extra" ? ArraySupplementAdmission.Oracle.Run(kind, name, path, sha)
                : ArrayNullAdmission.Oracle.Run(kind, name, path, sha);
            json = JsonSerializer.Serialize(observation);
        }

        if (!ReferenceEquals(CurrentContext(), previousContext))
        {
            throw new InvalidDataException("Contextual-reflection scope was not restored.");
        }

        using var document = JsonDocument.Parse(json);
        if (Blocked(document.RootElement))
        {
            throw new InvalidDataException("Frozen actor reported a loader, native, or observation guard blocker.");
        }

        Console.WriteLine(json);
        return 31;
    }

    private static bool Blocked(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in value.EnumerateObject())
            {
                if (property.Name == "guardFailure" && property.Value.ValueKind == JsonValueKind.True) return true;
                if (property.Name == "type" && property.Value.ValueKind == JsonValueKind.String
                    && property.Value.GetString()!.Split(',')[0] is "System.DllNotFoundException" or "System.EntryPointNotFoundException"
                        or "System.BadImageFormatException" or "System.IO.FileLoadException" or "System.IO.FileNotFoundException"
                        or "System.TypeLoadException" or "System.TypeInitializationException" or "System.Reflection.ReflectionTypeLoadException"
                        or "System.PlatformNotSupportedException" or "System.Runtime.InteropServices.MarshalDirectiveException") return true;
                if (Blocked(property.Value)) return true;
            }
        }
        else if (value.ValueKind == JsonValueKind.Array)
        {
            return value.EnumerateArray().Any(Blocked);
        }

        return false;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static AssemblyLoadContext? CurrentContext() => AssemblyLoadContext.CurrentContextualReflectionContext;

    private static string Required(string name) => Environment.GetEnvironmentVariable(name)
        ?? throw new InvalidDataException("Missing fixed input: " + name);
}
