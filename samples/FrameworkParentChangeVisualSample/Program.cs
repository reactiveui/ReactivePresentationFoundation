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

namespace FrameworkParentChangeVisualSample;

/// <summary>Runs one bounded real native observation with optional external desktop capture acknowledgment.</summary>
internal static class Program
{
    /// <summary>The bounded presentation/capture deadline.</summary>
    private const int DeadlineMilliseconds = 30000;

    /// <summary>The native/dispatcher poll interval.</summary>
    private const int PollMilliseconds = 5;

    /// <summary>The shared receipt formatting.</summary>
    private static readonly JsonSerializerOptions ReceiptOptions = new() { WriteIndented = true };

    /// <summary>Runs the genuine cases and publishes their immutable evidence only after normal cleanup.</summary>
    /// <param name="args">A fresh output directory and optional --no-capture flag.</param>
    /// <returns>Zero for matching repaired behavior; one for an observed mismatch.</returns>
    private static int Main(string[] args)
    {
        Require(args.Length is 1 or 2 && (args.Length == 1 || args[1] == "--no-capture"), "Supply a fresh output directory and optional --no-capture.");
        var directory = Path.GetFullPath(args[0]);
        Require(!Directory.Exists(directory), "The output directory must be fresh.");
        using var reservation = new FileStream(directory + ".reservation", FileMode.CreateNew, FileAccess.Write, FileShare.None);
        _ = Directory.CreateDirectory(directory);
        var sources = ReadSources();
        var ownerThread = Environment.CurrentManagedThreadId;
        RPF.Platform.Linux.LinuxWpfBootstrap.Initialize();
        var originalFactory = PresentationRuntime.HostFactory ?? throw new InvalidOperationException("Native bootstrap did not register a factory.");
        var factory = new RetainingFactory(originalFactory);
        PresentationRuntime.HostFactory = factory;
        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        PresentationRuntime.ActivateApplication(application);
        SampleScene? scene = null;
        ExceptionDispatchInfo? failure = null;
        object? report = null;
        var passed = false;
        try
        {
            scene = new();
            scene.Window.Show();
            var host = factory.Host ?? throw new InvalidOperationException("Show did not create PlatformWpfWindow.");
            Require(ReferenceEquals(scene.Window.NativeHost, host) && host.IsOpen, "Window does not own the actual open native host.");
            var observations = scene.Observe();
            passed = observations.All(static item => item.Passed);
            var frames = host.PresentedFrames;
            host.Invalidate();
            PumpUntil(host, () => host.PresentedFrames > frames);
            var acknowledgment = args.Length == 1 ? "ack-" + Guid.NewGuid().ToString("N") : null;
            WriteJson(Path.Combine(directory, "ready.json"), new
            {
                scene.Window.Title,
                AckName = acknowledgment,
                CaptureRequested = acknowledgment is not null,
                OwnerThread = ownerThread,
                ActualHostType = host.GetType().AssemblyQualifiedName,
                host.PresentedFrames,
                Status = passed ? "passed" : "differs",
                ObservationsBeforeCleanup = observations,
            });
            if (acknowledgment is not null)
            {
                PumpUntil(host, () => File.Exists(Path.Combine(directory, acknowledgment)));
            }

            scene.Window.Close();
            Dispatcher.CurrentDispatcher.Pump();
            Require(!scene.Window.IsVisible && !scene.Window.IsLoaded && !host.IsOpen, "Ordinary Close did not unload the source and release its native host.");
            report = new
            {
                Status = passed ? "passed" : "differs",
                ObservedUtc = TimeProvider.System.GetUtcNow(),
                OwnerThread = ownerThread,
                ObservationsBeforeCleanup = observations,
                ActualHostType = host.GetType().AssemblyQualifiedName,
                host.PresentedFrames,
                HostClosed = !host.IsOpen,
                SourceFingerprintsStable = true,
                SourceFingerprintScope = "12 listed runtime C# inputs and all top-level authored sample files; build closure recorded externally",
                SourceFingerprints = sources,
                Modules = ReadModules(),
                NativeFiles = ReadNativeFiles(),
                ExternalCaptureAcknowledgment = acknowledgment,
                ScreenshotVerificationClaimed = false,
            };
        }
        catch (Exception exception)
        {
            failure = ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            scene?.PrepareCleanup();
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
        Require(ownerThread == Environment.CurrentManagedThreadId, "Native observation/cleanup left the owner thread.");
        Require(sources.SequenceEqual(ReadSources()), "Source inputs changed during observation or cleanup.");
        WriteJson(Path.Combine(directory, "report.json"), report ?? throw new InvalidOperationException("No real native observations were obtained."));
        return passed ? 0 : 1;
    }

    /// <summary>Pumps the genuine host/dispatcher until the actual readiness boundary or bounded deadline.</summary>
    /// <param name="host">The actual native host.</param>
    /// <param name="ready">The independently observed readiness condition.</param>
    private static void PumpUntil(PlatformWpfWindow host, Func<bool> ready)
    {
        var deadline = Environment.TickCount64 + DeadlineMilliseconds;
        while (!ready())
        {
            Require(Environment.TickCount64 < deadline, "Native readiness or external capture acknowledgment timed out.");
            Dispatcher.CurrentDispatcher.Pump();
            Require(host.IsOpen, "Actual native window closed before readiness/acknowledgment.");
            host.Pump();
            Thread.Sleep(PollMilliseconds);
        }
    }

    /// <summary>Reads exact source hashes from the explicit build metadata; does not claim binary/source correspondence.</summary>
    /// <returns>The stable ordered actual source fingerprints.</returns>
    private static SortedDictionary<string, string> ReadSources()
    {
        var metadata = typeof(Program).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().ToDictionary(static item => item.Key, static item => item.Value);
        var runtimeRoot = metadata["RpfSourceRoot"] ?? throw new InvalidOperationException("Missing runtime source root metadata.");
        var sampleRoot = metadata["SampleSourceRoot"] ?? throw new InvalidOperationException("Missing sample source root metadata.");
        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        Require(Directory.Exists(Path.Combine(runtimeRoot, "src")), "Runtime source metadata does not identify an actual source checkout.");
        foreach (var relative in new[]
        {
            "src/RPF.PresentationCore/Visual.cs", "src/RPF.PresentationCore/Visual.TreeTransactions.cs", "src/RPF.PresentationCore/UIElement.cs",
            "src/RPF.PresentationFramework/FrameworkElement.cs", "src/RPF.PresentationFramework/FrameworkElement.Initialization.cs",
            "src/RPF.PresentationFramework/FrameworkElement.Lifecycle.cs", "src/RPF.PresentationFramework/UIElementCollection.cs",
            "src/RPF.PresentationFramework/Panel.cs", "src/RPF.PresentationFramework/Application.cs", "src/RPF.PresentationFramework/Window.cs",
            "src/RPF.Platform/PlatformWpfBootstrap.cs", "src/RPF.Platform/PlatformWpfWindow.cs",
        })
        {
            var path = Path.GetFullPath(Path.Combine(runtimeRoot, relative));
            result.Add(path, HashFile(path));
        }

        foreach (var path in Directory.EnumerateFiles(sampleRoot).Order(StringComparer.Ordinal))
        {
            result.Add(Path.GetFullPath(path), HashFile(path));
        }

        return result;
    }

    /// <summary>Records actual deployed loaded module identities and exact module bytes.</summary>
    /// <returns>The actual first-party assembly evidence.</returns>
    private static object[] ReadModules() => AppDomain.CurrentDomain.GetAssemblies()
        .Where(static assembly => !string.IsNullOrEmpty(assembly.Location) &&
            (assembly.GetName().Name is "PresentationCore" or "PresentationFramework" or "WindowsBase" or "System.Xaml" or "FrameworkParentChangeVisualSample" ||
             (assembly.GetName().Name?.StartsWith("RPF.", StringComparison.Ordinal) ?? false)))
        .OrderBy(static assembly => assembly.Location, StringComparer.Ordinal)
        .Select(static assembly => (object)new { assembly.FullName, ModuleVersionId = assembly.ManifestModule.ModuleVersionId, Path = assembly.Location, Sha256 = HashFile(assembly.Location) }).ToArray();

    /// <summary>Records actual deployed native file bytes without claiming loaded-library introspection.</summary>
    /// <returns>The deployed native evidence.</returns>
    private static object[] ReadNativeFiles() => Directory.EnumerateFiles(AppContext.BaseDirectory, "*", SearchOption.AllDirectories)
        .Where(static path => path.EndsWith(".so", StringComparison.Ordinal) || path.EndsWith(".dylib", StringComparison.Ordinal) ||
            Path.GetFileName(path).StartsWith("rpf_", StringComparison.OrdinalIgnoreCase) && path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
        .Order(StringComparer.Ordinal).Select(static path => (object)new { Path = path, Sha256 = HashFile(path) }).ToArray();

    /// <summary>Hashes the actual bytes of one source/module/native input.</summary>
    /// <param name="path">The actual file path.</param>
    /// <returns>The lowercase SHA-256.</returns>
    private static string HashFile(string path)
    {
        using var input = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(input)).ToLowerInvariant();
    }

    /// <summary>Writes a fresh exclusive receipt.</summary>
    /// <param name="path">The actual fresh receipt path.</param>
    /// <param name="receipt">The actual retained evidence.</param>
    private static void WriteJson(string path, object receipt)
    {
        using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        JsonSerializer.Serialize(output, receipt, ReceiptOptions);
    }

    /// <summary>Rejects an unmet real infrastructure requirement.</summary>
    /// <param name="condition">The observed condition.</param>
    /// <param name="message">The concrete failure.</param>
    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    /// <summary>Retains the genuine bootstrap-created host rather than substituting a fake.</summary>
    /// <param name="inner">The original real native factory.</param>
    private sealed class RetainingFactory(IPresentationHostFactory inner) : IPresentationHostFactory
    {
        /// <summary>Gets the actual owned host.</summary>
        internal PlatformWpfWindow? Host { get; private set; }

        /// <inheritdoc/>
        public IWindowHost Create(Window window)
        {
            var host = inner.Create(window);
            Host = host as PlatformWpfWindow ?? throw new InvalidOperationException("Bootstrap returned an unexpected native host.");
            return host;
        }
    }
}
