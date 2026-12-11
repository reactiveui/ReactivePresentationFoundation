// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Attributes;
using RPF.FolderLinkAot.Tests;

namespace RPF.FolderPlaces.Benchmarks;

/// <summary>Measures drive-relative and control custom-place inputs.</summary>
public class DrivePlaceBenchmarks
{
    /// <summary>The original baseline expectation.</summary>
    private const string Accept = "accept";

    /// <summary>The candidate separator expectation.</summary>
    private const string Separator = "separator";

    /// <summary>The candidate rooted-drive expectation.</summary>
    private const string Rooted = "rooted";

    /// <summary>The candidate rooted-component length expectation.</summary>
    private const string RootedLength = "rooted-length";

    /// <summary>The representative longer input length.</summary>
    private const int LongPrefixLength = 128;

    /// <summary>The observed maximum first component length.</summary>
    private const int RootedComponentLimit = 255;

    /// <summary>The component size for a long two-component control.</summary>
    private const int NestedComponentLength = 130;

    /// <summary>The prepared production-entry adapter.</summary>
    private SingleDotBenchmarkAdapter _adapter = null!;

    /// <summary>Gets or sets the representative input kind.</summary>
    [Params(
        "drive",
        "short",
        "empty",
        "namespace",
        "invalid",
        "unicode",
        "multi",
        "normal",
        "scheme",
        "absolute",
        "long-normal",
        "long-invalid",
        "long-valid",
        "slash-colon",
        "backslash-colon",
        "slash-normal",
        "rooted-slash",
        "rooted-colon",
        "rooted-control",
        "rooted-short",
        "rooted-long",
        "rooted-late-colon",
        "rooted-255",
        "rooted-256",
        "rooted-nested-long")]
    public string Input { get; set; } = string.Empty;

    /// <summary>Constructs inputs and validates the selected baseline or candidate.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var path = GetInput(Input);
        _adapter = new(path);
        var expectation = Environment.GetEnvironmentVariable("RPF_BENCHMARK_DRIVE_EXPECTATION");
        var expected = ExpectedAcceptance(Input, expectation);
        if (!IsKnownExpectation(expectation)
            || _adapter.RunGtk() != expected || _adapter.RunShared() != expected)
        {
            throw new InvalidOperationException("The benchmark loaded unexpected resolver behavior.");
        }

        VerifyRootedControl(path);
    }

    /// <summary>Runs the GTK probe through the production worker entry point.</summary>
    /// <returns>Whether the input was accepted.</returns>
    [Benchmark]
    public bool Gtk() => _adapter.RunGtk();

    /// <summary>Runs the shared custom-place resolver.</summary>
    /// <returns>Whether the input was accepted.</returns>
    [Benchmark]
    public bool Shared() => _adapter.RunShared();

    /// <summary>Constructs the representative long or short input.</summary>
    /// <param name="input">The selected input kind.</param>
    /// <returns>The custom-place spelling.</returns>
    private static string GetInput(string input) => input switch
    {
        "long-normal" => new string('a', LongPrefixLength),
        "long-invalid" => $"{new string('a', LongPrefixLength)}_:first",
        "long-valid" => $"{new string('a', LongPrefixLength)}:first",
        "rooted-long" => $"C:\\{new string('a', LongPrefixLength)}",
        "rooted-late-colon" => $"C:\\{new string('a', LongPrefixLength)}:first",
        "rooted-255" => $"C:\\{new string('a', RootedComponentLimit)}",
        "rooted-256" => $"C:\\{new string('a', RootedComponentLimit + 1)}",
        "rooted-nested-long" => $"C:\\{new string('a', NestedComponentLength)}\\{new string('b', NestedComponentLength)}",
        _ => GetShortInput(input),
    };

    /// <summary>Constructs a short representative input.</summary>
    /// <param name="input">The selected input kind.</param>
    /// <returns>The custom-place spelling.</returns>
    private static string GetShortInput(string input) => input switch
    {
        "drive" => "C:first",
        "short" => "1:first",
        "empty" => ":first",
        "namespace" => "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}",
        "invalid" => "a_:first",
        "unicode" => "éé:first",
        "multi" => "11:first",
        "normal" => "folder",
        "scheme" => "rpf:folder",
        "slash-colon" => "missing-rpf/a:first",
        "backslash-colon" => "missing-rpf\\a:first",
        "slash-normal" => "missing-rpf/child",
        "rooted-slash" => "C:/Windows",
        "rooted-colon" => "C:\\a:first",
        "rooted-control" => "C:\\nonexistent-rpf\\child",
        "rooted-short" => "C:\\x",
        "absolute" => $"{System.IO.Path.Combine(System.IO.Path.GetPathRoot(Environment.CurrentDirectory)!, "folder")}{System.IO.Path.DirectorySeparatorChar}C:first",
        _ => throw new InvalidOperationException("Unknown benchmark input."),
    };

    /// <summary>Computes the expected result for the selected source snapshot.</summary>
    /// <param name="input">The selected input kind.</param>
    /// <param name="expectation">The source-snapshot selector.</param>
    /// <returns>Whether resolution is expected to succeed.</returns>
    private static bool ExpectedAcceptance(string input, string? expectation) => input switch
    {
        "drive" => expectation == Accept,
        "short" or "empty" => expectation is Accept or "previous",
        "invalid" or "unicode" or "long-invalid" => IsPrePrefixValidation(expectation),
        "slash-colon" => IsPreSeparatorValidation(expectation),
        var value when IsRootedRejectedInput(value) => expectation is not Rooted and not RootedLength,
        "rooted-256" => expectation != RootedLength,
        "slash-normal" => false,
        "namespace" => expectation != "middle",
        _ => true,
    };

    /// <summary>Checks that a known source-snapshot expectation was selected.</summary>
    /// <param name="expectation">The source-snapshot selector.</param>
    /// <returns>Whether the selector is supported.</returns>
    private static bool IsKnownExpectation(string? expectation) =>
        expectation is Accept or "previous" or "middle" or "reject" or "extended" or Separator or Rooted or RootedLength;

    /// <summary>Checks whether the selected snapshot predates prefix validation.</summary>
    /// <param name="expectation">The source-snapshot selector.</param>
    /// <returns>Whether the invalid prefix is accepted.</returns>
    private static bool IsPrePrefixValidation(string? expectation) => expectation is not "extended" and not Separator and not Rooted and not RootedLength;

    /// <summary>Checks whether the selected snapshot predates separator validation.</summary>
    /// <param name="expectation">The source-snapshot selector.</param>
    /// <returns>Whether the slash-colon spelling is accepted.</returns>
    private static bool IsPreSeparatorValidation(string? expectation) => expectation is not Separator and not Rooted and not RootedLength;

    /// <summary>Identifies the tested rejected rooted-drive cases.</summary>
    /// <param name="input">The selected input kind.</param>
    /// <returns>Whether the input is rejected by rooted-drive validation.</returns>
    private static bool IsRootedRejectedInput(string input) => input is "rooted-slash" or "rooted-colon" or "rooted-late-colon";

    /// <summary>Verifies accepted Unix control results outside the timed operation.</summary>
    /// <param name="path">The prepared place.</param>
    private void VerifyRootedControl(string path)
    {
        if (!OperatingSystem.IsWindows() && Input is "rooted-short" or "rooted-control" or "rooted-long" or "rooted-255" or "rooted-nested-long")
        {
            var gtkPaths = _adapter.InspectGtk();
            var sharedPath = _adapter.InspectShared();
            if (sharedPath != path || gtkPaths.Length != 1 || gtkPaths[0] != path)
            {
                throw new InvalidOperationException($"Unexpected paths: input={path}; shared={sharedPath}; gtk={string.Join('|', gtkPaths)}.");
            }
        }
    }
}
