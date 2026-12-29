// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using BenchmarkDotNet.Running;

namespace RPF.HotPaths.Benchmarks;

/// <summary>Runs the framework hot-path workloads.</summary>
internal static class Program
{
    /// <summary>The number of controls of the scene in a trace run.</summary>
    private const int TraceControls = 500;

    /// <summary>The number of commands in a trace run.</summary>
    private const int TraceCommands = 200;

    /// <summary>The number of commands with gestures in a trace run.</summary>
    private const int TraceGestureCommands = 40;

    /// <summary>Runs BenchmarkDotNet, or one workload in a loop for an EventPipe trace.</summary>
    /// <param name="args">BenchmarkDotNet arguments, or <c>--trace</c>, the workload name and the number of operations.</param>
    private static void Main(string[] args)
    {
        if (args is ["--trace", var workload, var count] && int.TryParse(count, NumberStyles.None, CultureInfo.InvariantCulture, out var operations))
        {
            var operation = CreateWorkload(workload);
            var result = 0D;
            for (var index = 0; index < operations; index++)
            {
                result += operation();
            }

            GC.KeepAlive(result);
            return;
        }

        _ = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }

    /// <summary>Sets up one workload for a trace run.</summary>
    /// <param name="workload">The workload name.</param>
    /// <returns>One operation of the workload.</returns>
    private static Func<double> CreateWorkload(string workload)
    {
        switch (workload)
        {
            case "system-frames":
                return new SystemParameterDimensionsBenchmarks().ReadFrames;
            case "system-icons":
                return new SystemParameterDimensionsBenchmarks().ReadIcons;
            case "freeze-solid" or "freeze-gradient":
            {
                var freeze = new FreezeBenchmarks();
                freeze.Setup();
                return workload == "freeze-solid" ? () => freeze.FreezeSolidBrush() ? 1 : 0 : () => freeze.FreezeGradientBrush() ? 1 : 0;
            }

            case "requery":
            {
                var requery = new CommandRequeryBenchmarks { Commands = TraceCommands };
                requery.Setup();
                return () => requery.Requery();
            }

            case "glyph-widths" or "glyph-run":
            {
                var glyphs = new GlyphMetricsBenchmarks();
                glyphs.Setup();
                return workload == "glyph-run" ? glyphs.ToGlyphRun : glyphs.ReadAdvanceWidths;
            }

            case "menu-requery":
            {
                var menu = new MenuRequeryBenchmarks { Commands = TraceCommands };
                menu.Setup();
                return () => menu.RequeryMenu();
            }

            case "key-gesture":
            {
                var keys = new KeyGestureBenchmarks { Commands = TraceGestureCommands };
                keys.Setup();
                return () => keys.PressUnmatchedKey() ? 1 : 0;
            }

            case "typing" or "typing-new":
            {
                var typing = new TextBoxTypingBenchmarks();
                typing.Setup();
                return workload == "typing" ? () => typing.TypeAndErase() : () => typing.TypeNewAndErase();
            }

            default:
            {
                var scene = new SceneBenchmarks { Controls = TraceControls };
                scene.Setup();
                return workload switch
                {
                    "render" => scene.Render,
                    "relayout" => scene.Relayout,
                    "animate" => scene.AnimateBrush,
                    _ => throw new ArgumentException("Unknown workload.", nameof(workload)),
                };
            }
        }
    }
}
