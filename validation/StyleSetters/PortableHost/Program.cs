// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.Cryptography;
using System.Text.Json;
using RPF.Wpf.Compatibility;
using StyleSetterCard;

namespace StyleSetters.PortableHost;

/// <summary>Executes an unchanged WPF binary and shared-source SDK-generated markup.</summary>
internal static class Program
{
    /// <summary>The expected precompiled fixture result.</summary>
    private const int Success = 43;

    /// <summary>The ordinary view width.</summary>
    private const double OrdinaryWidth = 42;

    /// <summary>The triggered view width.</summary>
    private const double TriggerWidth = 84;

    /// <summary>The height that activates the trigger.</summary>
    private const double TriggerHeight = 24;

    /// <summary>The ordinary view height.</summary>
    private const double OrdinaryHeight = 12;

    /// <summary>The tolerance for observed dependency-property numeric values.</summary>
    private const double Tolerance = 0.000001;

    /// <summary>Formats the standalone observation record.</summary>
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>Executes the actual precompiled and compiled-source operations.</summary>
    /// <returns>Zero only after all actual operations pass.</returns>
    private static int Main()
    {
        var fixture = Path.Combine(AppContext.BaseDirectory, "StyleSetterCompatibilityFixture.dll");
        var before = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(fixture)));
        var marker = WpfCompatibilityHost.Run(fixture, "StyleSetterCompatibilityFixture.Entry", "Probe");
        var view = new StyleSetterView();
        var ordinary = view.Width;
        view.Height = TriggerHeight;
        var triggered = view.Width;
        view.Height = OrdinaryHeight;
        var restored = view.Width;
        var sealedGraph = view.Style is { IsSealed: true, Setters.IsSealed: true };
        var passed = marker == Success && IsExpected(ordinary, OrdinaryWidth) && IsExpected(triggered, TriggerWidth) && IsExpected(restored, OrdinaryWidth) && sealedGraph;
        var after = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(fixture)));
        var observation = new
        {
            passed,
            marker,
            ordinary,
            triggered,
            restored,
            sealedGraph,
            fixtureSha256Before = before,
            fixtureSha256After = after,
            scope = "Unchanged Microsoft-reference binary through the real loader; actual portable SDK Page output from identical XAML/code-behind. No native Windows execution.",
        };
        var json = JsonSerializer.Serialize(observation, JsonOptions);
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "observed.json"), json);
        return passed && before == after ? 0 : 1;
    }

    /// <summary>Compares observed values with the declared numeric expectation.</summary>
    /// <param name="actual">The observed effective value.</param>
    /// <param name="expected">The expected declared value.</param>
    /// <returns>Whether the observed value meets the expectation.</returns>
    private static bool IsExpected(double actual, double expected) => Math.Abs(actual - expected) < Tolerance;
}
