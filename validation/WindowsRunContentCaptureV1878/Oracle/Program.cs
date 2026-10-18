using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Documents;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length != 1) throw new ArgumentException("Usage: Oracle NEW_OUTPUT_DIRECTORY");
        var output = Path.GetFullPath(args[0]);
        if (Directory.Exists(output)) throw new IOException("Oracle output directory must be new.");
        Directory.CreateDirectory(output);
        string status = "HOLD";
        object? failure = null;
        try
        {
            if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64 ||
                RuntimeInformation.OSArchitecture != Architecture.X64 || Thread.CurrentThread.GetApartmentState() != ApartmentState.STA)
                throw new PlatformNotSupportedException("Requires Windows x64 and an STA main thread.");
            if (Environment.Version != new Version(10, 0, 13)) throw new InvalidDataException("Requires actual Microsoft.NETCore.App 10.0.13; observed " + Environment.Version);
            Evidence.RetainCaller(Assembly.GetExecutingAssembly().Location, Path.Combine(output, "caller"));
            VerifyReferences(output);
            var actors = new[] { typeof(Run).Assembly, typeof(System.Windows.Media.Visual).Assembly, typeof(DependencyObject).Assembly, typeof(System.Xaml.XamlReader).Assembly };
            foreach (var actor in actors)
            {
                var path = actor.Location.Replace('\\', '/');
                if (!path.EndsWith("/Microsoft.WindowsDesktop.App/10.0.13/" + actor.GetName().Name + ".dll", StringComparison.OrdinalIgnoreCase) ||
                    actor.GetName().Version != new Version(10, 0, 0, 0) ||
                    actor.GetCustomAttributesData().Any(a => a.AttributeType.FullName == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute"))
                    throw new InvalidDataException("Unexpected physical WPF runtime actor: " + path);
            }
            RejectProduct();
            var originalCulture = CultureInfo.CurrentCulture.Name;
            var originalUiCulture = CultureInfo.CurrentUICulture.Name;
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
            Evidence.Write(Path.Combine(output, "culture.json"), new { originalCulture, originalUiCulture, executionCulture = CultureInfo.CurrentCulture.Name, executionUiCulture = CultureInfo.CurrentUICulture.Name });
            var cases = Cases.Capture();
            Evidence.Write(Path.Combine(output, "observations.json"), new { schema = "run-content-windows-observations/v1", cases });
            File.WriteAllText(Path.Combine(output, "observations-readable.txt"), System.Text.Json.JsonSerializer.Serialize(cases, Evidence.Json));
            RejectProduct();
            if (cases.Any(c => c.SetupError != null)) throw new InvalidDataException("One or more case setups failed; retain partial observations for review.");
            status = "CAPTURED_REVIEW_REQUIRED";
        }
        catch (Exception error) { failure = Evidence.Error(error); Console.Error.WriteLine(error); }
        finally
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location)).OrderBy(a => a.FullName, StringComparer.Ordinal).ToArray();
            Evidence.Write(Path.Combine(output, "receipt.json"), new
            {
                status, failure, utc = DateTimeOffset.UtcNow,
                os = RuntimeInformation.OSDescription, osVersion = Environment.OSVersion.ToString(),
                osArchitecture = RuntimeInformation.OSArchitecture.ToString(), processArchitecture = RuntimeInformation.ProcessArchitecture.ToString(),
                runtime = RuntimeInformation.FrameworkDescription, environmentVersion = Environment.Version.ToString(),
                apartment = Thread.CurrentThread.GetApartmentState().ToString(),
                process = Environment.ProcessPath, commandLine = Environment.CommandLine,
                frameworkPhysicalDirectory = RuntimeEnvironment.GetRuntimeDirectory(),
                unexpectedProductDependency = assemblies.Any(IsProduct),
                assemblies = assemblies.Select(a => Evidence.AssemblyIdentity(a.Location)).ToArray(),
                acceptance = "Observed public WPF outcomes only. No expected results or RPF parity decision. Source guidance v10.0.0 is not runtime 10.0.13 execution evidence."
            });
        }
        return status == "CAPTURED_REVIEW_REQUIRED" ? 0 : 2;
    }

    private static bool IsProduct(Assembly assembly) => assembly.GetName().Name?.StartsWith("RPF.", StringComparison.Ordinal) == true;
    private static void RejectProduct()
    {
        if (AppDomain.CurrentDomain.GetAssemblies().Any(IsProduct)) throw new InvalidDataException("RPF assembly found in Windows oracle process.");
    }
    private static void VerifyReferences(string output)
    {
        var pins = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["PresentationFramework.dll"] = "bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8",
            ["PresentationCore.dll"] = "bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5",
            ["WindowsBase.dll"] = "f1d0d54f72c01996d00c3b2705af5a43640e011b109b058430995c44c58a732c",
            ["System.Xaml.dll"] = "84ed34ca62f1121c29d608f5907648a06150f24037b054db562f6b9ec013990f"
        };
        var references = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "compile-references.txt"));
        Evidence.Write(Path.Combine(output, "compile-reference-identities.json"), references.Select(Evidence.AssemblyIdentity).ToArray());
        foreach (var (name, sha256) in pins)
        {
            var path = references.Single(p => Path.GetFileName(p).Equals(name, StringComparison.OrdinalIgnoreCase));
            if (!path.Replace('\\', '/').Contains("/Microsoft.WindowsDesktop.App.Ref/10.0.13/ref/net10.0/", StringComparison.OrdinalIgnoreCase) || Evidence.Hash(path) != sha256)
                throw new InvalidDataException("Reference pack physical path/hash mismatch: " + name);
        }
        foreach (var name in new[] { "compile-references.txt", "compile-sources.txt" }) File.Copy(Path.Combine(AppContext.BaseDirectory, name), Path.Combine(output, name));
        Evidence.Write(Path.Combine(output, "compile-source-identities.json"), File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "compile-sources.txt")).Select(Evidence.FileIdentity).ToArray());
    }
}
