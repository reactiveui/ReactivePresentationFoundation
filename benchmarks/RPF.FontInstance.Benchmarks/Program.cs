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
        if (args is ["--family-profile", var requests])
        {
            ProfileFamily(requests);
            return;
        }

        if (args is ["--face-profile", var operations])
        {
            ProfileFaces(operations);

            return;
        }

        if (args is ["--contour-profile", var runs])
        {
            ProfileContours(runs);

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

    /// <summary>Profiles family resolution and composite outlines without the timing harness.</summary>
    /// <param name="requests">The requested iteration count.</param>
    private static void ProfileFamily(string requests)
    {
        const int pairs = 16;
        var faces = new VariableInstanceBenchmarks { Pairs = pairs };
        faces.Setup();
        try
        {
            var limit = int.Parse(requests, System.Globalization.CultureInfo.InvariantCulture);
            for (var i = 0; i < limit; i++)
            {
                _ = faces.ReadFamilyComposite();
            }
        }
        finally
        {
            faces.Cleanup();
        }
    }

    /// <summary>Runs the workload outside the timed benchmark for EventPipe collection.</summary>
    /// <param name="operations">The requested iteration count.</param>
    private static void ProfileFaces(string operations)
    {
        const int pairs = 16;
        var installed = new InstalledOutlineBenchmarks { Character = 'é' };
        installed.Setup();
        var faces = new VariableInstanceBenchmarks { Pairs = pairs };
        faces.Setup();
        try
        {
            var limit = int.Parse(operations, System.Globalization.CultureInfo.InvariantCulture);
            for (var i = 0; i < limit; i++)
            {
                _ = installed.ReadInstalledOutline();
                _ = faces.RejectStaticInstance();
                _ = faces.ReadAbsentOutline();
                _ = faces.CreateTrueTypeInstance();
                _ = faces.CreateCff2Instance();
                _ = faces.ReadCff2Control();
            }
        }
        finally
        {
            faces.Cleanup();
        }
    }

    /// <summary>Runs the workload outside the timed benchmark for EventPipe collection.</summary>
    /// <param name="runs">The requested iteration count.</param>
    private static void ProfileContours(string runs)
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
    }
}
