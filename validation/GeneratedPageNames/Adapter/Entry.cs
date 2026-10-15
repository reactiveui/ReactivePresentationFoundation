using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using RPF.Baml;
using RPF.Presentation;

namespace GeneratedPageNamesAdapter;

/// <summary>Explicitly RPF-bound public BAML bootstrap; the separately guarded Page actor remains unchanged.</summary>
public static class Entry
{
    /// <summary>Invokes a selected public caller in the same private context as the real compatibility entry.</summary>
    public static int Run()
    {
        var context = AssemblyLoadContext.GetLoadContext(typeof(Entry).Assembly) ?? throw new InvalidOperationException("Missing adapter load context.");
        if (ReferenceEquals(context, AssemblyLoadContext.Default))
        {
            throw new InvalidOperationException("The BAML adapter must run in the real private compatibility context.");
        }

        var actorPath = Path.GetFullPath(Environment.GetEnvironmentVariable("RPF_NAMES_ACTOR") ?? throw new InvalidOperationException("Missing guarded actor path."));
        var methodName = Environment.GetEnvironmentVariable("RPF_NAMES_METHOD") ?? throw new InvalidOperationException("Missing selected method.");
        PresentationRuntime.ComponentLoader = new BamlComponentLoader();
        var assembly = context.LoadFromAssemblyPath(actorPath);
        var actorContext = AssemblyLoadContext.GetLoadContext(assembly);
        Console.WriteLine(JsonSerializer.Serialize(new { kind = "actual-page-actor", path = assembly.Location, identity = assembly.FullName, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location))), requestedMethod = methodName, samePrivateContext = ReferenceEquals(context, actorContext), isDefaultContext = ReferenceEquals(actorContext, AssemblyLoadContext.Default) }));
        if (!ReferenceEquals(context, actorContext))
        {
            throw new InvalidOperationException("The actual Page actor did not load into the adapter's private context.");
        }

        var type = assembly.GetType("GeneratedPageNamesFixture.Entry", throwOnError: true) ?? throw new TypeLoadException("GeneratedPageNamesFixture.Entry");
        var method = type.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static, Type.EmptyTypes) ?? throw new MissingMethodException(type.FullName, methodName);
        if (method.ReturnType != typeof(int))
        {
            throw new InvalidOperationException("The selected public caller must return an integer marker.");
        }

        try
        {
            return method.Invoke(null, null) is int result ? result : throw new InvalidOperationException("Missing caller result.");
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }
}
