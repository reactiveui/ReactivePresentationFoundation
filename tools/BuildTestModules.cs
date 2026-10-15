// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Tools;

/// <summary>Selects compiled test modules without implicit MSBuild discovery.</summary>
internal static class BuildTestModules
{
    /// <summary>Bounds competing test hosts while GUI fixtures process live input.</summary>
    private const string MaximumParallelModules = "1";

    /// <summary>Creates the bounded test command for already built assemblies.</summary>
    /// <param name="root">The repository directory.</param>
    /// <param name="solutionFile">The solution XML filename.</param>
    /// <param name="solution">Whether to include all solution test projects.</param>
    /// <param name="results">The absolute results directory.</param>
    /// <returns>The Microsoft Testing Platform arguments.</returns>
    internal static string[] CreateArguments(string root, string solutionFile, bool solution, string results) =>
    [
        "test", "--test-modules", Create(root, solutionFile, solution), "--root-directory", root,
        "--max-parallel-test-modules", MaximumParallelModules,
        "--minimum-expected-tests", "1", "--coverage", "--coverage-output-format", "cobertura",
        "--results-directory", results,
    ];

    /// <summary>Collects relative patterns for the freshly built solution or smoke fixture.</summary>
    /// <param name="root">The repository directory.</param>
    /// <param name="solutionFile">The solution XML filename.</param>
    /// <param name="solution">Whether to include all solution test projects.</param>
    /// <returns>Semicolon-separated module patterns.</returns>
    private static string Create(string root, string solutionFile, bool solution)
    {
        var projects = SelectProjects(solutionFile, solution);
        if (projects.Count == 0)
        {
            throw new InvalidDataException("The solution contains no test projects.");
        }

        var patterns = new List<string>(projects.Count);
        foreach (var project in projects)
        {
            var directory = Path.GetDirectoryName(project)?.Replace('\\', '/') ?? throw new InvalidDataException("Test project directory is missing.");
            var assembly = $"{Path.GetFileNameWithoutExtension(project)}.dll";
            var relative = $"{directory}/bin/Release";
            if (!ContainsModule(Path.Combine(root, relative), assembly))
            {
                throw new FileNotFoundException("Build the test project before running its modules.", project);
            }

            patterns.Add($"{relative}/*/{assembly}");
        }

        return string.Join(';', patterns);
    }

    /// <summary>Collects the test project paths declared by the solution.</summary>
    /// <param name="solutionFile">The solution XML filename.</param>
    /// <param name="solution">Whether to include all solution test projects.</param>
    /// <returns>The selected project paths.</returns>
    private static List<string> SelectProjects(string solutionFile, bool solution)
    {
        if (!solution)
        {
            return ["tests/RPF.App.Smoke.Tests/RPF.App.Smoke.Tests.csproj"];
        }

        var projects = new List<string>();
        foreach (var node in System.Xml.Linq.XDocument.Load(solutionFile).Descendants("Project"))
        {
            var path = (string?)node.Attribute(nameof(Path));
            if (path?.StartsWith("tests/", StringComparison.Ordinal) == true && path.EndsWith(".Tests.csproj", StringComparison.Ordinal))
            {
                projects.Add(path);
            }
        }

        return projects;
    }

    /// <summary>Checks that a compiled framework directory contains the named test assembly.</summary>
    /// <param name="output">The project Release directory.</param>
    /// <param name="assembly">The test assembly filename.</param>
    /// <returns>Whether at least one compiled module exists.</returns>
    private static bool ContainsModule(string output, string assembly)
    {
        if (!Directory.Exists(output))
        {
            return false;
        }

        foreach (var framework in Directory.EnumerateDirectories(output))
        {
            if (File.Exists(Path.Combine(framework, assembly)))
            {
                return true;
            }
        }

        return false;
    }
}
