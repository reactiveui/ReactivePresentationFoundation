// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;

namespace RPF.FontInstance.Benchmarks;

/// <summary>Runs the font catalog and variable font instance benchmarks.</summary>
internal static class Program
{
    /// <summary>Runs the selected benchmarks.</summary>
    /// <param name="args">BenchmarkDotNet arguments.</param>
    private static void Main(string[] args)
    {
        if (args is ["--contour-profile", var runs])
        {
            const int glyphs = 32;
            var contours = new RunContourBenchmarks { Count = glyphs, Sideways = true };
            var tabs = new FormattedTabBenchmarks();
            contours.Setup();
            try
            {
                var limit = int.Parse(runs, System.Globalization.CultureInfo.InvariantCulture);
                for (var i = 0; i < limit; i++)
                {
                    _ = contours.Build();
                    _ = contours.BuildAndMeasure();
                    _ = tabs.Draw();
                }
            }
            finally
            {
                contours.Cleanup();
            }

            return;
        }

        if (args is ["--installed-profile", var repeats])
        {
            var installed = new InstalledFontBenchmarks();
            installed.Setup();
            var limit = int.Parse(repeats, System.Globalization.CultureInfo.InvariantCulture);
            for (var i = 0; i < limit; i++)
            {
                GC.KeepAlive(installed.BuildInstalledCatalog());
                _ = installed.ReadInstalledFaces();
            }

            return;
        }

        if (args is ["--catalog-profile", var iterations, var customFamilies])
        {
            var workload = new SystemCompositeCatalogBenchmarks { CustomFamilies = int.Parse(customFamilies, System.Globalization.CultureInfo.InvariantCulture) };
            workload.Setup();
            try
            {
                var count = int.Parse(iterations, System.Globalization.CultureInfo.InvariantCulture);
                long checksum = 0;
                for (var i = 0; i < count; i++)
                {
                    checksum += workload.EnumerateInstalledComposites();
                }

                GC.KeepAlive(checksum);
            }
            finally
            {
                workload.Cleanup();
            }

            return;
        }

        _ = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}
