// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.BuildTools;

/// <summary>Copies the dashboard's external source dependencies for its native WPF baseline.</summary>
public static class DashboardNativeSources
{
    /// <summary>The repository sample directory.</summary>
    private const string Samples = "samples";

    /// <summary>The reusable control library directory.</summary>
    private const string CompatibilityControls = "CompatibilityControls";

    /// <summary>The theme resource directory.</summary>
    private const string Themes = "Themes";

    /// <summary>Copies linked sources and native project dependencies, refreshing existing destination files.</summary>
    /// <remarks>The destination mirrors the repository's samples directory; validation and signing inputs are copied to sibling directories under its parent.</remarks>
    /// <param name="repositoryRoot">The repository root.</param>
    /// <param name="baselineRoot">The native-baseline sample directory inside an isolated baseline workspace.</param>
    public static void Copy(string repositoryRoot, string baselineRoot)
    {
        CopyLinkedInputs(repositoryRoot, baselineRoot);
        CopyNativeProjects(repositoryRoot, baselineRoot);
    }

    /// <summary>Copies external sources and assets declared by the native dashboard project.</summary>
    /// <param name="repositoryRoot">The repository root.</param>
    /// <param name="baselineRoot">The native-baseline sample directory.</param>
    private static void CopyLinkedInputs(string repositoryRoot, string baselineRoot)
    {
        var samples = Path.Combine(repositoryRoot, Samples);
        var projectDirectory = Path.Combine(samples, "OperationsDashboard", "OperationsDashboard.App");
        var document = System.Xml.Linq.XDocument.Load(Path.Combine(projectDirectory, "OperationsDashboard.App.csproj.before"));
        foreach (var element in document.Descendants())
        {
            if (element.Name.LocalName is not ("Compile" or "Page" or "None"))
            {
                continue;
            }

            foreach (var include in (element.Attribute("Include")?.Value ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (include.StartsWith("../../", StringComparison.Ordinal))
                {
                    CopyLinkedPattern(samples, projectDirectory, include, baselineRoot);
                }
            }
        }
    }

    /// <summary>Expands one linked file pattern and preserves its sample-relative location.</summary>
    /// <param name="samples">The source sample root.</param>
    /// <param name="projectDirectory">The dashboard project directory.</param>
    /// <param name="include">The linked input pattern.</param>
    /// <param name="baselineRoot">The native-baseline sample directory.</param>
    private static void CopyLinkedPattern(string samples, string projectDirectory, string include, string baselineRoot)
    {
        var source = Path.GetFullPath(Path.Combine(projectDirectory, include));
        var directory = Path.GetDirectoryName(source) ?? throw new InvalidDataException("Linked source has no directory.");
        foreach (var file in Directory.EnumerateFiles(directory, Path.GetFileName(source)))
        {
            CopyFile(file, Path.Combine(baselineRoot, Path.GetRelativePath(samples, file)));
        }
    }

    /// <summary>Copies the native compatibility library and signed bitmap fixture inputs.</summary>
    /// <param name="repositoryRoot">The repository root.</param>
    /// <param name="baselineRoot">The native-baseline sample directory.</param>
    private static void CopyNativeProjects(string repositoryRoot, string baselineRoot)
    {
        CopyFiles(repositoryRoot, baselineRoot, CompatibilityControls, ["*.cs", "*.xaml"]);
        string[] fixtureInputs =
        [
            "validation/BitmapSignedComponentResources/BitmapSignedComponentResources.csproj",
            "validation/BitmapSignedComponentResources/SignedBitmapMarker.cs",
            "validation/BitmapSourcePixelOracle/ApplicationBitmap.g.resources",
            "build/keys/microsoft-wpf-public.snk",
        ];
        foreach (var relative in fixtureInputs)
        {
            CopyFile(Path.Combine(repositoryRoot, relative), Path.Combine(baselineRoot, "..", relative));
        }

        var compatibility = Path.Combine(baselineRoot, CompatibilityControls);
        CopyFile(Path.Combine(repositoryRoot, Samples, CompatibilityControls, "CompatibilityControls.csproj.before"), Path.Combine(compatibility, "CompatibilityControls.csproj"));
        CopyFile(Path.Combine(repositoryRoot, Samples, "Directory.Build.props"), Path.Combine(compatibility, "Directory.Build.props"));
        _ = Directory.CreateDirectory(Path.Combine(compatibility, Themes));
        CopyFile(Path.Combine(repositoryRoot, Samples, CompatibilityControls, Themes, "Colors.xaml"), Path.Combine(compatibility, Themes, "Colors.xaml"));
    }

    /// <summary>Copies one input, refreshing an existing baseline file when present.</summary>
    /// <param name="source">The source file.</param>
    /// <param name="destination">The destination file.</param>
    private static void CopyFile(string source, string destination)
    {
        _ = Directory.CreateDirectory(Path.GetDirectoryName(destination) ?? throw new InvalidDataException("Baseline source has no destination directory."));
        File.Copy(source, destination, overwrite: true);
    }

    /// <summary>Copies the selected top-level source files for one dashboard dependency.</summary>
    /// <param name="repositoryRoot">The repository root.</param>
    /// <param name="baselineRoot">The native-baseline parent directory.</param>
    /// <param name="name">The sample source directory.</param>
    /// <param name="patterns">The source file patterns.</param>
    private static void CopyFiles(string repositoryRoot, string baselineRoot, string name, IEnumerable<string> patterns)
    {
        var source = Path.Combine(repositoryRoot, Samples, name);
        var destination = Path.Combine(baselineRoot, name);
        _ = Directory.CreateDirectory(destination);
        foreach (var pattern in patterns)
        {
            foreach (var file in Directory.EnumerateFiles(source, pattern, SearchOption.TopDirectoryOnly))
            {
                CopyFile(file, Path.Combine(destination, Path.GetFileName(file)));
            }
        }
    }
}
