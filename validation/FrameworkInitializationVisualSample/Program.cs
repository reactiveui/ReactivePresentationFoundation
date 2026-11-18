// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
using RPF.Platform;
using RPF.Presentation;

namespace FrameworkInitializationVisualSample;

/// <summary>Runs bounded genuine desktop initialization and compiled template observations.</summary>
internal static class Program
{
    /// <summary>The external capture acknowledgment deadline.</summary>
    private const int DeadlineMilliseconds = 30000;

    /// <summary>The bounded native/dispatcher poll interval.</summary>
    private const int PollMilliseconds = 5;

    /// <summary>Stores reusable receipt formatting.</summary>
    private static readonly JsonSerializerOptions ReceiptOptions = new() { WriteIndented = true };

    /// <summary>Rejects an unmet actual observation.</summary>
    /// <param name="condition">The actual independently expected condition.</param>
    /// <param name="message">The concrete failed observation.</param>
    internal static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    /// <summary>Requires a fresh output folder and records a report only after real desktop closure completes.</summary>
    /// <param name="args">The fresh output directory.</param>
    private static void Main(string[] args)
    {
        Require(args.Length == 1, "Supply one fresh output directory.");
        var directory = Path.GetFullPath(args[0]);
        Require(!Directory.Exists(directory), "The output directory must be fresh.");
        using var reservation = new FileStream(directory + ".reservation", FileMode.CreateNew, FileAccess.Write, FileShare.None);
        _ = Directory.CreateDirectory(directory);
        var sources = ReadSources();
        RPF.Platform.Linux.LinuxWpfBootstrap.Initialize();
        var originalFactory = PresentationRuntime.HostFactory ?? throw new InvalidOperationException("Native bootstrap did not register a real factory.");
        var factory = new RetainingFactory(originalFactory);
        PresentationRuntime.HostFactory = factory;
        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        PresentationRuntime.ActivateApplication(application);
        ExceptionDispatchInfo? failure = null;
        object? report = null;
        try
        {
            report = Observe(directory, sources, factory);
        }
        catch (Exception exception)
        {
            failure = ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            try
            {
                application.Shutdown();
            }
            catch (Exception exception)
            {
                failure ??= ExceptionDispatchInfo.Capture(exception);
            }

            PresentationRuntime.HostFactory = originalFactory;
        }

        failure?.Throw();
        Require(sources.SequenceEqual(ReadSources()), "Source inputs changed before application cleanup completed.");
        WriteJson(Path.Combine(directory, "report.json"), report ?? throw new InvalidOperationException("The genuine sample produced no observations."));
    }

    /// <summary>Checks automatic and compiled initialization, then awaits one genuine external desktop capture.</summary>
    /// <param name="directory">The exclusively owned fresh receipt folder.</param>
    /// <param name="sources">The exact source snapshot before construction.</param>
    /// <param name="factory">The retaining wrapper around the genuine bootstrap factory.</param>
    /// <returns>The actual observations, published only after application cleanup succeeds.</returns>
    private static object Observe(string directory, SortedDictionary<string, string> sources, RetainingFactory factory)
    {
        var scene = new SampleScene();
        Require(scene.Order.SequenceEqual(["leaf", "content", "border", "panel"]), "Normal C# attachment did not initialize eligible children before their parent.");
        Require(!scene.Window.IsInitialized, "The unattached Window unexpectedly initialized before its layout boundary.");
        VerifyCompiled(scene);
        scene.Window.Show();
        var host = factory.Host ?? throw new InvalidOperationException("Show did not produce a real PlatformWpfWindow.");
        Require(ReferenceEquals(scene.Window.NativeHost, host) && host.IsOpen, "The real Window does not own the actual open native host.");
        Require(scene.Order.SequenceEqual(["leaf", "content", "border", "panel", "window"]), "Window layout did not complete normal C# initialization exactly once.");
        Require(scene.LoadedSawInitialized, "Real Loaded delivery did not see initialized normal construction.");
        var acknowledgment = "ack-" + Guid.NewGuid().ToString("N");
        host.Invalidate();
        PumpUntil(host, () => host.PresentedFrames != 0);
        WriteJson(Path.Combine(directory, "ready.json"), new
        {
            WindowTitle = scene.Window.Title,
            AckName = acknowledgment,
            HostType = host.GetType().FullName,
            host.PresentedFrames,
            NormalInitializationOrder = scene.Order,
            CompiledInitializationOrder = scene.Compiled.InitializationOrder,
        });
        PumpUntil(host, () => File.Exists(Path.Combine(directory, acknowledgment)));
        scene.Window.Close();
        Dispatcher.CurrentDispatcher.Pump();
        Require(scene.ClosedCallbacks == 1 && !scene.Window.IsVisible && !host.IsOpen, "Real Window.Close did not retire its host exactly once.");
        Require(!scene.Window.IsLoaded && !scene.FirstTemplate.IsLoaded && !scene.SecondTemplate.IsLoaded, "Actual deferred unload did not complete after close.");
        var after = ReadSources();
        Require(sources.SequenceEqual(after), "Source inputs changed during the desktop observation.");
        return new
        {
            Status = "passed",
            ObservedUtc = DateTimeOffset.UtcNow,
            NormalInitializationOrder = scene.Order,
            CompiledInitializationOrder = scene.Compiled.InitializationOrder,
            scene.LoadedSawInitialized,
            scene.ClosedCallbacks,
            ActualHostType = host.GetType().FullName,
            host.PresentedFrames,
            SourceFingerprintsStable = true,
            SourceFingerprints = sources,
            Modules = ReadModules(),
            NativeFiles = ReadNativeFiles(),
            ExternalCaptureAcknowledgment = acknowledgment,
            ScreenshotVerificationClaimed = false,
        };
    }

    /// <summary>Checks real generated XAML and two independently created compiled template instances.</summary>
    /// <param name="scene">The actual constructed scene.</param>
    private static void VerifyCompiled(SampleScene scene)
    {
        Require(scene.Compiled.IsInitialized && scene.Compiled.ObservedInitialized, "Compiled markup callbacks did not observe genuine initialized objects.");
        Require(scene.Compiled.InitializationOrder.SequenceEqual(
            ["CompiledLeaf", "CompiledPanel", "compiled root", "TemplateLeaf", "TemplateLeaf"]), "Compiled child/parent or template callback order was incorrect.");
        Require(!ReferenceEquals(scene.FirstTemplate, scene.SecondTemplate) && scene.FirstTemplate.IsInitialized && scene.SecondTemplate.IsInitialized,
            "Compiled DataTemplate did not create two distinct initialized instances.");
    }

    /// <summary>Services the actual dispatcher and host until a concrete observation or bounded deadline.</summary>
    /// <param name="host">The genuine native host.</param>
    /// <param name="ready">The concrete readiness condition.</param>
    private static void PumpUntil(PlatformWpfWindow host, Func<bool> ready)
    {
        var deadline = Environment.TickCount64 + DeadlineMilliseconds;
        while (!ready())
        {
            Require(Environment.TickCount64 < deadline, "Desktop readiness or external capture acknowledgment timed out.");
            Dispatcher.CurrentDispatcher.Pump();
            Require(host.IsOpen, "The actual native window closed before capture acknowledgment.");
            host.Pump();
            Thread.Sleep(PollMilliseconds);
        }
    }

    /// <summary>Captures exact runtime and sample source bytes, without claiming an absent build correspondence.</summary>
    /// <returns>The ordered source fingerprints.</returns>
    private static SortedDictionary<string, string> ReadSources()
    {
        var metadata = typeof(Program).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().ToDictionary(static item => item.Key, static item => item.Value);
        var runtimeRoot = metadata["RpfSourceRoot"] ?? throw new InvalidOperationException("The build omitted its runtime source root.");
        var sampleRoot = metadata["SampleSourceRoot"] ?? throw new InvalidOperationException("The build omitted its sample source root.");
        var viewRoot = metadata["SampleViewRoot"] ?? throw new InvalidOperationException("The build omitted its shared view source root.");
        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var relative in new[]
        {
            "src/RPF.PresentationCore/UIElement.cs", "src/RPF.PresentationCore/Visual.cs", "src/RPF.PresentationCore/Visual.TreeTransactions.cs",
            "src/RPF.PresentationCore/AssemblyInfo.Framework.cs", "src/RPF.PresentationFramework/FrameworkElement.Initialization.cs",
            "src/RPF.PresentationFramework/FrameworkElement.cs", "src/RPF.PresentationFramework/FrameworkElement.Lifecycle.cs",
            "src/RPF.PresentationFramework/Panel.cs", "src/RPF.PresentationFramework/UIElementCollection.cs", "src/RPF.PresentationFramework/Border.cs",
            "src/RPF.PresentationFramework/ContentControl.cs", "src/RPF.PresentationFramework/Application.cs", "src/RPF.PresentationFramework/Window.cs",
            "src/RPF.Xaml.Compiler/XamlEmitter.cs", "src/RPF.Xaml.Compiler/AttributeEmitter.cs",
        })
        {
            var path = Path.Combine(runtimeRoot, relative);
            result.Add(path, HashFile(path));
        }

        foreach (var path in Directory.EnumerateFiles(sampleRoot).Order(StringComparer.Ordinal))
        {
            result.Add(path, HashFile(path));
        }

        foreach (var path in Directory.EnumerateFiles(viewRoot).Order(StringComparer.Ordinal))
        {
            result.Add(path, HashFile(path));
        }

        return result;
    }

    /// <summary>Captures exact deployed loaded first-party module hashes.</summary>
    /// <returns>The actual module evidence.</returns>
    private static object[] ReadModules() => AppDomain.CurrentDomain.GetAssemblies()
        .Where(static assembly => !string.IsNullOrEmpty(assembly.Location) && IsFirstParty(assembly.GetName().Name))
        .OrderBy(static assembly => assembly.Location, StringComparer.Ordinal)
        .Select(static assembly => (object)new { assembly.FullName, Path = assembly.Location, Sha256 = HashFile(assembly.Location) }).ToArray();

    /// <summary>Identifies the actual owned presentation and sample modules.</summary>
    /// <param name="name">The loaded assembly name.</param>
    /// <returns>Whether this is an owned runtime/sample module.</returns>
    private static bool IsFirstParty(string? name) => name is "PresentationCore" or "PresentationFramework" or "WindowsBase" or "System.Xaml" or
        "FrameworkInitializationVisualSample" || (name?.StartsWith("RPF.", StringComparison.Ordinal) ?? false);

    /// <summary>Captures real deployed native binary identities without pretending to inspect their implementation.</summary>
    /// <returns>The actual native file hashes.</returns>
    private static object[] ReadNativeFiles() => Directory.EnumerateFiles(AppContext.BaseDirectory, "*", SearchOption.AllDirectories)
        .Where(static path => path.EndsWith(".so", StringComparison.Ordinal) || path.EndsWith(".dylib", StringComparison.Ordinal) ||
            Path.GetFileName(path).StartsWith("rpf_", StringComparison.OrdinalIgnoreCase) && path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
        .Order(StringComparer.Ordinal).Select(static path => (object)new { Path = path, Sha256 = HashFile(path) }).ToArray();

    /// <summary>Hashes actual file contents.</summary>
    /// <param name="path">The actual file path.</param>
    /// <returns>The exact lowercase SHA-256.</returns>
    private static string HashFile(string path)
    {
        using var input = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(input)).ToLowerInvariant();
    }

    /// <summary>Writes one actual receipt exclusively.</summary>
    /// <param name="path">The fresh receipt path.</param>
    /// <param name="receipt">The actual observations.</param>
    private static void WriteJson(string path, object receipt)
    {
        using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        JsonSerializer.Serialize(output, receipt, ReceiptOptions);
    }

    /// <summary>Retains the original native host rather than substituting a fake positive control.</summary>
    /// <param name="inner">The genuine registered bootstrap factory.</param>
    private sealed class RetainingFactory(IPresentationHostFactory inner) : IPresentationHostFactory
    {
        /// <summary>Gets the actual original native host.</summary>
        internal PlatformWpfWindow? Host { get; private set; }

        /// <inheritdoc/>
        public IWindowHost Create(Window window)
        {
            var host = inner.Create(window);
            Host = host as PlatformWpfWindow ?? throw new InvalidOperationException("Native bootstrap returned an unexpected host.");
            return host;
        }
    }
}
