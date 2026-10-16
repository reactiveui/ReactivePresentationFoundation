using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using RPF.Wpf.Compatibility;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args is not [var fixtureArgument, var newOutput])
        {
            throw new ArgumentException("Supply the unchanged service fixture and a new output file.");
        }

        var fixture = Path.GetFullPath(fixtureArgument);
        var before = Hash(fixture);
        var mainThread = Environment.CurrentManagedThreadId;
        var workerThread = 0;
        var marker = 0;
        Assembly? observedFixture = null;
        ExceptionDispatchInfo? failure = null;
        AppDomain.CurrentDomain.AssemblyLoad += Observe;
        try
        {
            var worker = new Thread(() =>
            {
                try
                {
                    workerThread = Environment.CurrentManagedThreadId;
                    marker = WpfCompatibilityHost.Run(fixture, "XamlServiceContracts.Calls", "Exchange");
                }
                catch (Exception error)
                {
                    failure = ExceptionDispatchInfo.Capture(error);
                }
            });
            worker.IsBackground = true;
            worker.Start();
            if (!worker.Join(TimeSpan.FromSeconds(10)))
            {
                throw new TimeoutException("The independent service exchange did not finish.");
            }
        }
        finally
        {
            AppDomain.CurrentDomain.AssemblyLoad -= Observe;
        }

        failure?.Throw();
        var assembly = observedFixture ?? throw new InvalidOperationException("The private fixture was not observed.");
        var context = AssemblyLoadContext.GetLoadContext(assembly);
        var state = CreateLifetimeState(assembly);
        Collect();
        var retained = state.References.All(reference => reference.IsAlive);
        Release(state);
        Collect();
        var released = state.References.All(reference => !reference.IsAlive);
        var after = Hash(fixture);
        var passed = marker == 31 && mainThread != workerThread && context != AssemblyLoadContext.Default
            && retained && released && before == after;
        var report = new
        {
            passed,
            marker,
            mainThread,
            workerThread,
            fixture,
            fixtureSha256Before = before,
            fixtureSha256After = after,
            privateContext = context?.Name,
            isDefaultContext = context == AssemblyLoadContext.Default,
            retainedAllFive = retained,
            releasedAllFive = released,
            framework = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            scope = "One real user-provided four-service markup exchange on a physical worker, then provider/extension/root/target/property ownership controls. No framework parser producer or native oracle claim.",
        };
        using var output = new FileStream(newOutput, FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(output, report, new JsonSerializerOptions { WriteIndented = true });
        GC.KeepAlive(state);
        return passed ? 0 : 1;

        void Observe(object? sender, AssemblyLoadEventArgs arguments)
        {
            if (arguments.LoadedAssembly.Location == fixture)
            {
                observedFixture = arguments.LoadedAssembly;
            }
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static LifetimeState CreateLifetimeState(Assembly assembly)
    {
        var root = new object();
        var target = new object();
        var property = new object();
        var providerType = assembly.GetType("XamlServiceContracts.ContextProvider", throwOnError: true)
            ?? throw new InvalidOperationException("The actual user provider is missing.");
        var extensionType = assembly.GetType("XamlServiceContracts.ContextExtension", throwOnError: true)
            ?? throw new InvalidOperationException("The actual user extension is missing.");
        var provider = Activator.CreateInstance(providerType, root, target, property)
            ?? throw new InvalidOperationException("The actual user provider was not constructed.");
        var extension = Activator.CreateInstance(extensionType)
            ?? throw new InvalidOperationException("The actual user extension was not constructed.");
        var provideValue = extensionType.GetMethod("ProvideValue")
            ?? throw new InvalidOperationException("The user extension method is missing.");
        if (!ReferenceEquals(provideValue.Invoke(extension, [provider]), root))
        {
            throw new InvalidOperationException("The real user markup exchange lost root identity.");
        }

        return new(provider, extension, [new(root), new(target), new(property), new(provider), new(extension)]);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Release(LifetimeState state)
    {
        state.Provider = null;
        state.Extension = null;
    }

    private static void Collect()
    {
        for (var attempt = 0; attempt < 4; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }

    private static string Hash(string path)
    {
        using var input = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(input));
    }

    private sealed class LifetimeState(object provider, object extension, WeakReference[] references)
    {
        internal object? Provider { get; set; } = provider;

        internal object? Extension { get; set; } = extension;

        internal WeakReference[] References { get; } = references;
    }
}
