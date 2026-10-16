using System.Reflection;
using System.Runtime.Loader;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;
using RPF.Wpf.Compatibility;

namespace DispatcherPriorityValidation.Observer;

/// <summary>Runs one unchanged genuine-reference entry through the actual compatibility host.</summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length != 4)
        {
            throw new ArgumentException("Supply fixture, entry type, method and a new output directory.", nameof(args));
        }

        var fixture = Path.GetFullPath(args[0]);
        var output = Path.GetFullPath(args[3]);
        if (!File.Exists(fixture) || Directory.Exists(output) || File.Exists(output))
        {
            throw new ArgumentException("The fixture must exist and the evidence output must be new.", nameof(args));
        }

        Directory.CreateDirectory(output);
        var before = Hash(fixture);
        var expectedWindowsBase = Path.Combine(Path.GetDirectoryName(fixture)!, "RPF.WindowsBase.dll");
        var expectedWindowsBaseHash = Hash(expectedWindowsBase);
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
        var actualPrivateWindowsBase = observedActors.Any(actor => actor.Name == "RPF.WindowsBase" && !actor.IsDefaultContext && actor.Path == expectedWindowsBase && actor.Sha256 == expectedWindowsBaseHash);
        var passed = failure is null && marker == 31 && before == after && observerFailures.Count == 0 && actualPrivateWindowsBase;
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
            expectedWindowsBase,
            expectedWindowsBaseHash,
            actualPrivateWindowsBase,
            observedActorsDuringRun = observedActors,
            observerFailures,
            postRunActors,
            scope = "One unchanged caller entry through real WpfCompatibilityHost; exact private WindowsBase path, hash and nondefault context required. PresentationFramework need not load for a pure static WindowsBase call; no Microsoft runtime or native UI claim.",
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
