// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Dashboard.Benchmarks;

/// <summary>Resolves the loaded harness project without scanning unrelated checkouts.</summary>
internal sealed class DashboardProjectGenerator : CsProjGenerator
{
    /// <summary>The harness project file.</summary>
    private const string ProjectFileName = "RPF.Dashboard.Benchmarks.csproj";

    /// <summary>Initializes a new instance of the <see cref="DashboardProjectGenerator"/> class.</summary>
    public DashboardProjectGenerator()
        : base("net10.0-windows", string.Empty, string.Empty, string.Empty)
    {
    }

    /// <inheritdoc/>
    protected override FileInfo GetProjectFilePath(Type benchmarkTarget, ILogger logger)
    {
        var directory = new DirectoryInfo(Path.GetDirectoryName(benchmarkTarget.Assembly.Location)
            ?? throw new InvalidOperationException("The benchmark assembly requires a file location."));
        for (var current = directory; current is not null; current = current.Parent)
        {
            var project = new FileInfo(Path.Combine(current.FullName, ProjectFileName));
            if (project.Exists)
            {
                return project;
            }
        }

        throw new FileNotFoundException("The loaded benchmark harness project could not be resolved.", ProjectFileName);
    }
}
