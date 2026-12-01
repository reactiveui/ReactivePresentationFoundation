// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;
using RPF.Platform.Linux;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures recent-file updates and scans of an unchanged GTK theme.</summary>
public class LinuxDesktopStorageBenchmarks
{
    /// <summary>The prebuilt bookmark file and its scratch directory.</summary>
    private string _directory = string.Empty;

    /// <summary>The file whose use is recorded on each operation.</summary>
    private string _path = string.Empty;

    /// <summary>The production bookmark updater.</summary>
    private Action<string>? _add;

    /// <summary>The production palette capture with stable symbol values.</summary>
    private Action? _capture;

    /// <summary>Gets or sets the number of bookmarks in the source file.</summary>
    [Params(10, 1000)]
    public int Bookmarks { get; set; }

    /// <summary>Creates a realistic repeated update with bound methods outside the timed operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _directory = Directory.CreateTempSubdirectory("rpf-xbel-").FullName;
        _path = Path.Combine(_directory, "bookmark-0");
        var type = typeof(LinuxWpfBootstrap).Assembly.GetType("RPF.Platform.Linux.RecentlyUsedXbel", throwOnError: true)!;
        var store = Activator.CreateInstance(
            type,
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            [Path.Combine(_directory, "recently-used.xbel"), "benchmark", "benchmark %u", TimeProvider.System],
            culture: null);
        _add = type.GetMethod("Add", BindingFlags.Instance | BindingFlags.NonPublic)!.CreateDelegate<Action<string>>(store);
        for (var index = 0; index < Bookmarks; index++)
        {
            _add(Path.Combine(_directory, $"bookmark-{index}"));
        }

        var roles = typeof(System.Windows.SystemColors).Assembly.GetType("RPF.Presentation.GtkSystemColorRoles", throwOnError: true)!;
        var method = roles.GetMethod("Capture", BindingFlags.Static | BindingFlags.NonPublic)!;
        Func<string, Color?> lookup = static _ => Colors.White;
        if (method.GetParameters().Length == 1)
        {
            var capture = method.CreateDelegate<Func<Func<string, Color?>, Dictionary<string, Color>>>();
            _capture = () => _ = capture(lookup);
        }
        else
        {
            var capture = method.CreateDelegate<Action<Func<string, Color?>, Dictionary<string, Color>>>();
            Dictionary<string, Color> scratch = [with(comparer: StringComparer.Ordinal)];
            _capture = () => capture(lookup, scratch);
        }
    }

    /// <summary>Removes only the benchmark's temporary files.</summary>
    [GlobalCleanup]
    public void Cleanup() => Directory.Delete(_directory, recursive: true);

    /// <summary>Updates the first entry and publishes the rewritten file.</summary>
    [Benchmark]
    public void WriteRecentFile() => (_add ?? throw new InvalidOperationException("The workload has not been set up."))(_path);

    /// <summary>Captures the palette with values that do not change.</summary>
    [Benchmark]
    public void CapturePalette() => (_capture ?? throw new InvalidOperationException("The workload has not been set up."))();
}
