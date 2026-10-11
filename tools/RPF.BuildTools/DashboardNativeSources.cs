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
        var repository = Path.GetFullPath(repositoryRoot);
        var baseline = Path.GetFullPath(baselineRoot);
        var workspace = Path.GetDirectoryName(baseline) ?? throw new InvalidDataException("The native baseline has no workspace directory.");
        CopyLinkedInputs(repository, baseline, workspace);
        CopyNativeProjects(repository, baseline, workspace);
    }

    /// <summary>Copies external sources and assets declared by the native dashboard project.</summary>
    /// <param name="repositoryRoot">The repository root.</param>
    /// <param name="baselineRoot">The native-baseline sample directory.</param>
    /// <param name="workspaceRoot">The native-baseline workspace directory.</param>
    private static void CopyLinkedInputs(string repositoryRoot, string baselineRoot, string workspaceRoot)
    {
        var samples = Path.Combine(repositoryRoot, Samples);
        var projectDirectory = Path.Combine(samples, "OperationsDashboard", "OperationsDashboard.App");
        var project = Path.Combine(projectDirectory, "OperationsDashboard.App.csproj.before");
        EnsureNoReparsePoints(repositoryRoot, project);
        var document = System.Xml.Linq.XDocument.Load(project);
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
                    CopyLinkedPattern(repositoryRoot, samples, projectDirectory, include, baselineRoot, workspaceRoot);
                }
            }
        }
    }

    /// <summary>Expands one linked file pattern and preserves its sample-relative location.</summary>
    /// <param name="repositoryRoot">The repository root.</param>
    /// <param name="samples">The source sample root.</param>
    /// <param name="projectDirectory">The dashboard project directory.</param>
    /// <param name="include">The linked input pattern.</param>
    /// <param name="baselineRoot">The native-baseline sample directory.</param>
    /// <param name="workspaceRoot">The native-baseline workspace directory.</param>
    private static void CopyLinkedPattern(string repositoryRoot, string samples, string projectDirectory, string include, string baselineRoot, string workspaceRoot)
    {
        var source = Path.GetFullPath(Path.Combine(projectDirectory, include));
        var directory = Path.GetDirectoryName(source) ?? throw new InvalidDataException("Linked source has no directory.");
        var validation = Path.Combine(repositoryRoot, "validation");
        if (!IsWithin(samples, directory) && !IsWithin(validation, directory))
        {
            throw new InvalidDataException("Linked source is outside the allowed sample and validation directories.");
        }

        EnsureNoReparsePoints(repositoryRoot, directory);
        foreach (var file in Directory.EnumerateFiles(directory, Path.GetFileName(source)))
        {
            CopyFile(file, Path.Combine(baselineRoot, Path.GetRelativePath(samples, file)), repositoryRoot, workspaceRoot);
        }
    }

    /// <summary>Copies the native compatibility library and signed bitmap fixture inputs.</summary>
    /// <param name="repositoryRoot">The repository root.</param>
    /// <param name="baselineRoot">The native-baseline sample directory.</param>
    /// <param name="workspaceRoot">The native-baseline workspace directory.</param>
    private static void CopyNativeProjects(string repositoryRoot, string baselineRoot, string workspaceRoot)
    {
        CopyFiles(repositoryRoot, baselineRoot, CompatibilityControls, ["*.cs", "*.xaml"], workspaceRoot);
        string[] fixtureInputs =
        [
            "validation/BitmapSignedComponentResources/BitmapSignedComponentResources.csproj",
            "validation/BitmapSignedComponentResources/SignedBitmapMarker.cs",
            "validation/BitmapSourcePixelOracle/ApplicationBitmap.g.resources",
            "build/keys/microsoft-wpf-public.snk",
        ];
        foreach (var relative in fixtureInputs)
        {
            CopyFile(Path.Combine(repositoryRoot, relative), Path.Combine(baselineRoot, "..", relative), repositoryRoot, workspaceRoot);
        }

        var compatibility = Path.Combine(baselineRoot, CompatibilityControls);
        CopyFile(
            Path.Combine(repositoryRoot, Samples, CompatibilityControls, "CompatibilityControls.csproj.before"),
            Path.Combine(compatibility, "CompatibilityControls.csproj"),
            repositoryRoot,
            workspaceRoot);
        CopyFile(
            Path.Combine(repositoryRoot, Samples, "Directory.Build.props"),
            Path.Combine(compatibility, "Directory.Build.props"),
            repositoryRoot,
            workspaceRoot);
        CreateSafeDirectory(workspaceRoot, Path.Combine(compatibility, Themes));
        CopyFile(
            Path.Combine(repositoryRoot, Samples, CompatibilityControls, Themes, "Colors.xaml"),
            Path.Combine(compatibility, Themes, "Colors.xaml"),
            repositoryRoot,
            workspaceRoot);
    }

    /// <summary>Copies one input, refreshing an existing baseline file when present.</summary>
    /// <param name="source">The source file.</param>
    /// <param name="destination">The destination file.</param>
    /// <param name="repositoryRoot">The repository root allowed for sources.</param>
    /// <param name="workspaceRoot">The native-baseline workspace allowed for destinations.</param>
    private static void CopyFile(string source, string destination, string repositoryRoot, string workspaceRoot)
    {
        var input = Path.GetFullPath(source);
        var output = Path.GetFullPath(destination);
        EnsureNoReparsePoints(repositoryRoot, input);
        var directory = Path.GetDirectoryName(output) ?? throw new InvalidDataException("Baseline source has no destination directory.");
        EnsureNoReparsePoints(workspaceRoot, directory);
        _ = Directory.CreateDirectory(directory);
        EnsureNoReparsePoints(workspaceRoot, output);

        // Delete removes a leaf link itself if one appears after validation.
        // The non-overwriting copy fails if another link then takes its place.
        File.Delete(output);
        File.Copy(input, output, overwrite: false);
    }

    /// <summary>Copies the selected top-level source files for one dashboard dependency.</summary>
    /// <param name="repositoryRoot">The repository root.</param>
    /// <param name="baselineRoot">The native-baseline parent directory.</param>
    /// <param name="name">The sample source directory.</param>
    /// <param name="patterns">The source file patterns.</param>
    /// <param name="workspaceRoot">The native-baseline workspace directory.</param>
    private static void CopyFiles(string repositoryRoot, string baselineRoot, string name, IEnumerable<string> patterns, string workspaceRoot)
    {
        var source = Path.Combine(repositoryRoot, Samples, name);
        var destination = Path.Combine(baselineRoot, name);
        EnsureNoReparsePoints(repositoryRoot, source);
        CreateSafeDirectory(workspaceRoot, destination);
        foreach (var pattern in patterns)
        {
            foreach (var file in Directory.EnumerateFiles(source, pattern, SearchOption.TopDirectoryOnly))
            {
                CopyFile(file, Path.Combine(destination, Path.GetFileName(file)), repositoryRoot, workspaceRoot);
            }
        }
    }

    /// <summary>Creates a destination directory only when its existing components are not links.</summary>
    /// <param name="workspaceRoot">The native-baseline workspace directory.</param>
    /// <param name="directory">The directory to create.</param>
    private static void CreateSafeDirectory(string workspaceRoot, string directory)
    {
        EnsureNoReparsePoints(workspaceRoot, directory);
        _ = Directory.CreateDirectory(directory);
        EnsureNoReparsePoints(workspaceRoot, directory);
    }

    /// <summary>Rejects a path outside the root or through a link below that root.</summary>
    /// <param name="root">The trusted source or destination root.</param>
    /// <param name="path">The candidate path.</param>
    private static void EnsureNoReparsePoints(string root, string path)
    {
        if (!IsWithin(root, path))
        {
            throw new InvalidDataException("Native baseline source or destination escapes its workspace.");
        }

        var relative = Path.GetRelativePath(root, path);
        if (relative == ".")
        {
            return;
        }

        var current = root;
        var start = 0;
        for (var index = 0; index <= relative.Length; index++)
        {
            if (index < relative.Length && relative[index] != Path.DirectorySeparatorChar && relative[index] != Path.AltDirectorySeparatorChar)
            {
                continue;
            }

            current = Path.Combine(current, relative[start..index]);
            try
            {
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                {
                    throw new InvalidDataException("Native baseline source or destination contains a symbolic link.");
                }
            }
            catch (FileNotFoundException)
            {
                return;
            }
            catch (DirectoryNotFoundException)
            {
                return;
            }

            start = index + 1;
        }
    }

    /// <summary>Checks containment after normalizing absolute paths.</summary>
    /// <param name="root">The trusted root.</param>
    /// <param name="path">The candidate path.</param>
    /// <returns>Whether the path is at or below the root.</returns>
    private static bool IsWithin(string root, string path)
    {
        var relative = Path.GetRelativePath(root, path);
        return !Path.IsPathRooted(relative)
            && relative != ".."
            && (relative.Length < 3 || relative[0] != '.' || relative[1] != '.' || (relative[2] != Path.DirectorySeparatorChar && relative[2] != Path.AltDirectorySeparatorChar));
    }
}
