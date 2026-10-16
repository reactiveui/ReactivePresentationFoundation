using System.Reflection;
using System.Runtime.Loader;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;
using RPF.Wpf.Compatibility;

namespace DecoratorRecovery.PortableHost;

/// <summary>Runs one unchanged genuine-reference entry through the actual compatibility host.</summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length is not (4 or 5))
        {
            throw new ArgumentException("Supply fixture, entry type, method, a new output directory and an optional required assembly name.", nameof(args));
        }

        var requiredOwner = args.Length == 5 ? args[4] : "PresentationFramework";
        if (requiredOwner is not ("PresentationFramework" or "PresentationCore" or "System.Xaml" or "WindowsBase" or "RPF.WindowsBase" or "RPF.Core"))
        {
            throw new ArgumentException("The required assembly must be a supported framework family.", nameof(args));
        }

        var fixture = Path.GetFullPath(args[0]);
        var output = Path.GetFullPath(args[3]);
        if (!File.Exists(fixture) || Directory.Exists(output) || File.Exists(output))
        {
            throw new ArgumentException("The fixture must exist and the evidence output must be new.", nameof(args));
        }

        Directory.CreateDirectory(output);
        var before = Hash(fixture);
        var expectedFramework = Path.Combine(Path.GetDirectoryName(fixture)!, "PresentationFramework.dll");
        var expectedFrameworkHash = Hash(expectedFramework);
        var expectedRequiredOwner = Path.Combine(Path.GetDirectoryName(fixture)!, requiredOwner + ".dll");
        var expectedRequiredOwnerHash = requiredOwner == "PresentationFramework" ? expectedFrameworkHash : Hash(expectedRequiredOwner);
        int? marker = null;
        object? failure = null;
        var observedActors = new List<ActorReceipt>();
        var observerFailures = new List<object>();
        AppDomain.CurrentDomain.AssemblyLoad += ObserveAssemblyLoad;
        try
        {
            marker = RunFixture(fixture, args[1], args[2]);
        }
        catch (Exception error)
        {
            failure = Describe(error);
        }
        finally
        {
            AppDomain.CurrentDomain.AssemblyLoad -= ObserveAssemblyLoad;
        }

        var after = Hash(fixture);
        var actualPrivateFramework = observedActors.Any(actor => actor.Name == "PresentationFramework" && !actor.IsDefaultContext && actor.Path == expectedFramework && actor.Sha256 == expectedFrameworkHash);
        var actualPrivateRequiredOwner = observedActors.Any(actor => actor.Name == requiredOwner && !actor.IsDefaultContext && actor.Path == expectedRequiredOwner && actor.Sha256 == expectedRequiredOwnerHash);
        var passed = failure is null && marker == 31 && before == after && observerFailures.Count == 0 && actualPrivateRequiredOwner;
        var postRunActors = AssemblyLoadContext.All.SelectMany(context => context.Assemblies.Select(assembly => new { context, assembly }))
            .Where(actor => IsActor(actor.assembly.GetName().Name))
            .Select(actor => new
            {
                context = actor.context.Name,
                isDefaultContext = actor.context == AssemblyLoadContext.Default,
                identity = actor.assembly.FullName,
                path = actor.assembly.Location,
                sha256 = Hash(actor.assembly.Location),
            }).OrderBy(actor => actor.path, StringComparer.Ordinal).ThenBy(actor => actor.isDefaultContext).ToArray();
        var observation = new
        {
            passed,
            marker,
            fixture,
            fixtureSha256Before = before,
            fixtureSha256After = after,
            entryType = args[1],
            method = args[2],
            error = failure,
            expectedFramework,
            expectedFrameworkHash,
            actualPrivateFramework,
            requiredOwner,
            expectedRequiredOwner,
            expectedRequiredOwnerHash,
            actualPrivateRequiredOwner,
            observedActorsDuringRun = observedActors,
            observerFailures,
            postRunActors,
            scope = "One genuine Microsoft-reference binary entry on actual RPF actors via real WpfCompatibilityHost; no Microsoft runtime or native UI claim.",
        };
        using var stream = new FileStream(Path.Combine(output, "observation.json"), FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(stream, observation, new JsonSerializerOptions { WriteIndented = true });
        Console.WriteLine(JsonSerializer.Serialize(observation));
        return passed ? 0 : 1;

        void ObserveAssemblyLoad(object? sender, AssemblyLoadEventArgs eventArgs)
        {
            try
            {
                var assembly = eventArgs.LoadedAssembly;
                var name = assembly.GetName().Name;
                if (!IsActor(name)) return;
                var context = AssemblyLoadContext.GetLoadContext(assembly);
                var receipt = new ActorReceipt(name!, assembly.FullName!, assembly.Location, Hash(assembly.Location), context?.Name, context == AssemblyLoadContext.Default);
                lock (observedActors) observedActors.Add(receipt);
            }
            catch (Exception error)
            {
                lock (observerFailures) observerFailures.Add(Describe(error)!);
            }
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int RunFixture(string fixture, string entryType, string method) => WpfCompatibilityHost.Run(fixture, entryType, method);

    private static bool IsActor(string? name) => name is "WindowsBase" or "PresentationCore" or "PresentationFramework" or "System.Xaml" || name?.StartsWith("RPF.", StringComparison.Ordinal) == true;

    private static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));

    private static object? Describe(Exception? error) => error is null ? null : new { type = error.GetType().FullName, error.Message, error.StackTrace, inner = Describe(error.InnerException) };

    private sealed record ActorReceipt(string Name, string Identity, string Path, string Sha256, string? ContextName, bool IsDefaultContext);
}
