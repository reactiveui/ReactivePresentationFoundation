// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;

namespace RPF.Xaml.Compiler;

/// <summary>Loads either legacy directory pages or authoritative MSBuild page manifest entries.</summary>
internal static class CompilerInputs
{
    /// <summary>The page count from which reading pages in parallel is faster than reading them in order.</summary>
    internal const int ParallelPageThreshold = 8;

    /// <summary>The path comparer appropriate for physical file identity on the current operating system.</summary>
    internal static readonly StringComparer PathComparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    /// <summary>The reserved characters that cannot appear in logical resource identities.</summary>
    private static readonly SearchValues<char> InvalidLogicalPathCharacters = SearchValues.Create(":?#\0");

    /// <summary>Loads every selected source page before generated files are replaced.</summary>
    /// <param name="projectDirectory">The absolute project directory.</param>
    /// <param name="manifest">The optional authoritative page manifest, relative to the project directory or absolute.</param>
    /// <param name="assemblyName">The assembly identity used by component resource URIs.</param>
    /// <returns>The deterministic selected page set.</returns>
    internal static List<CompilerPage> Load(string projectDirectory, string? manifest, string assemblyName)
    {
        if (!Directory.Exists(projectDirectory))
        {
            throw InputError(projectDirectory, 1, "The project source directory does not exist.");
        }

        var inputs = manifest is null ? Enumerate(projectDirectory) : ReadManifest(projectDirectory, manifest);
        inputs.Sort(static (first, second) => StringComparer.Ordinal.Compare(first.LogicalPath, second.LogicalPath));
        Dictionary<string, string> sources = [with(capacity: inputs.Count, comparer: PathComparer)];
        foreach (var input in inputs)
        {
            sources.Add(input.File, input.LogicalPath);
        }

        var parsed = ParseAll(inputs, projectDirectory, assemblyName, sources);
        List<CompilerPage> pages = [with(capacity: inputs.Count)];
        Dictionary<string, string> classes = [with(comparer: StringComparer.Ordinal)];
        for (var index = 0; index < inputs.Count; index++)
        {
            // Failures surface in page order, so a duplicate class on an earlier page still wins over a later parse error.
            var root = parsed[index].Root ?? throw parsed[index].Failure!;
            ValidateClassIdentity(root, inputs[index].File, classes);
            pages.Add(new(inputs[index].File, inputs[index].LogicalPath, root));
        }

        return pages;
    }

    /// <summary>Reads every selected page, in parallel once there are enough pages to repay the scheduling cost.</summary>
    /// <param name="inputs">The selected physical and logical page paths.</param>
    /// <param name="projectDirectory">The project source directory.</param>
    /// <param name="assemblyName">The assembly identity used by component resource URIs.</param>
    /// <param name="sources">The selected physical-to-logical path map.</param>
    /// <returns>Each page's root element or the failure raised while reading it, in input order.</returns>
    private static (XamlElement? Root, Exception? Failure)[] ParseAll(
        List<(string File, string LogicalPath)> inputs,
        string projectDirectory,
        string assemblyName,
        Dictionary<string, string> sources)
    {
        var results = new (XamlElement? Root, Exception? Failure)[inputs.Count];
        if (inputs.Count < ParallelPageThreshold)
        {
            for (var index = 0; index < results.Length; index++)
            {
                results[index] = ParseOne(inputs[index].File, projectDirectory, assemblyName, sources);
            }

            return results;
        }

        _ = Parallel.For(0, results.Length, index => results[index] = ParseOne(inputs[index].File, projectDirectory, assemblyName, sources));
        return results;
    }

    /// <summary>Reads one page and captures an expected input failure instead of throwing it.</summary>
    /// <param name="file">The absolute source page path.</param>
    /// <param name="projectDirectory">The project source directory.</param>
    /// <param name="assemblyName">The assembly identity used by component resource URIs.</param>
    /// <param name="sources">The selected physical-to-logical path map.</param>
    /// <returns>The page root, or the failure that prevented reading it.</returns>
    private static (XamlElement? Root, Exception? Failure) ParseOne(
        string file,
        string projectDirectory,
        string assemblyName,
        Dictionary<string, string> sources)
    {
        try
        {
            return (LoadRoot(file, new SourceRebaser(file, projectDirectory, assemblyName, sources).Rewrite), null);
        }
        catch (Exception failure) when (failure is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return (null, failure);
        }
    }

    /// <summary>Loads the legacy recursive directory selection, excluding generated build directories.</summary>
    /// <param name="projectDirectory">The project source directory.</param>
    /// <returns>The selected physical and logical paths.</returns>
    private static List<(string File, string LogicalPath)> Enumerate(string projectDirectory)
    {
        List<(string File, string LogicalPath)> inputs = [];
        foreach (var file in Directory.EnumerateFiles(projectDirectory, "*.xaml", SearchOption.AllDirectories))
        {
            if (!IsBuildOutput(file))
            {
                inputs.Add((file, Path.GetRelativePath(projectDirectory, file).Replace('\\', '/')));
            }
        }

        return inputs;
    }

    /// <summary>Reads one physical path per line, optionally followed by a pipe and its logical Link path.</summary>
    /// <param name="projectDirectory">The project source directory.</param>
    /// <param name="manifest">The authoritative input manifest path.</param>
    /// <returns>The validated unique physical and logical input paths.</returns>
    private static List<(string File, string LogicalPath)> ReadManifest(string projectDirectory, string manifest)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(manifest);
        var manifestFile = Path.GetFullPath(manifest, projectDirectory);
        if (!File.Exists(manifestFile))
        {
            throw InputError(manifestFile, 1, "The page input manifest does not exist.");
        }

        List<(string File, string LogicalPath)> inputs = [];
        HashSet<string> files = [with(comparer: PathComparer)];
        HashSet<string> logicalPaths = [with(comparer: StringComparer.OrdinalIgnoreCase)];
        var lineNumber = 0;
        foreach (var line in File.ReadLines(manifestFile))
        {
            lineNumber++;
            if (line.Length == 0)
            {
                continue;
            }

            var input = ParseEntry(line, projectDirectory, manifestFile, lineNumber);
            ValidateUniqueEntry(input, files, logicalPaths, manifestFile, lineNumber);
            inputs.Add(input);
        }

        return inputs;
    }

    /// <summary>Validates one input entry while retaining both physical and manifest diagnostic locations.</summary>
    /// <param name="line">The original manifest line.</param>
    /// <param name="projectDirectory">The directory resolving relative physical inputs.</param>
    /// <param name="manifest">The manifest diagnostic path.</param>
    /// <param name="lineNumber">The manifest entry line.</param>
    /// <returns>The canonical physical path and normalized logical path.</returns>
    private static (string File, string LogicalPath) ParseEntry(string line, string projectDirectory, string manifest, int lineNumber)
    {
        var parts = line.Split('|');
        if (parts.Length > 2 || string.IsNullOrWhiteSpace(parts[0]))
        {
            throw InputError(manifest, lineNumber, "Expected a physical page path optionally followed by |Link-path.");
        }

        var file = NormalizePhysicalPath(parts[0], projectDirectory, manifest, lineNumber);
        if (!File.Exists(file))
        {
            throw InputError(file, 1, $"Source page does not exist; listed by {manifest}({lineNumber},1).");
        }

        var link = parts.Length == 2 && parts[1].Length != 0 ? parts[1] : DefaultLogicalPath(file, projectDirectory);
        return (file, NormalizeLogicalPath(link, manifest, lineNumber));
    }

    /// <summary>Normalizes a physical path and reports malformed input at its manifest entry.</summary>
    /// <param name="file">The unmodified physical path.</param>
    /// <param name="projectDirectory">The base for a relative source path.</param>
    /// <param name="manifest">The manifest diagnostic path.</param>
    /// <param name="lineNumber">The manifest entry line.</param>
    /// <returns>The absolute source file path.</returns>
    private static string NormalizePhysicalPath(string file, string projectDirectory, string manifest, int lineNumber)
    {
        try
        {
            return Path.GetFullPath(file, projectDirectory);
        }
        catch (ArgumentException exception)
        {
            throw InputError(manifest, lineNumber, $"Invalid source page path: {exception.Message}");
        }
    }

    /// <summary>Checks physical and logical duplicates before any selected source is compiled.</summary>
    /// <param name="input">The canonical page entry.</param>
    /// <param name="files">The selected physical identities.</param>
    /// <param name="logicalPaths">The selected logical resource identities.</param>
    /// <param name="manifest">The manifest diagnostic path.</param>
    /// <param name="lineNumber">The manifest entry line.</param>
    private static void ValidateUniqueEntry(
        (string File, string LogicalPath) input,
        HashSet<string> files,
        HashSet<string> logicalPaths,
        string manifest,
        int lineNumber)
    {
        if (!files.Add(input.File))
        {
            throw InputError(manifest, lineNumber, $"Duplicate source page '{input.File}'. Include each physical page only once.");
        }

        if (logicalPaths.Add(input.LogicalPath))
        {
            return;
        }

        throw InputError(manifest, lineNumber, $"Duplicate logical page path '{input.LogicalPath}'. Set distinct Link metadata.");
    }

    /// <summary>Chooses the project-relative path for local pages and the filename for unlinked external pages.</summary>
    /// <param name="file">The absolute physical page.</param>
    /// <param name="projectDirectory">The absolute project directory.</param>
    /// <returns>The default logical resource path.</returns>
    private static string DefaultLogicalPath(string file, string projectDirectory)
    {
        var relative = Path.GetRelativePath(projectDirectory, file).Replace('\\', '/');
        return relative.StartsWith("../", StringComparison.Ordinal) ? Path.GetFileName(file) : relative;
    }

    /// <summary>Normalizes relative resource paths and rejects traversal, rooted paths, queries, and fragments.</summary>
    /// <param name="link">The supplied logical Link path.</param>
    /// <param name="manifest">The manifest diagnostic path.</param>
    /// <param name="lineNumber">The manifest entry line.</param>
    /// <returns>The normalized application-relative path.</returns>
    private static string NormalizeLogicalPath(string link, string manifest, int lineNumber)
    {
        var normalized = link.Replace('\\', '/');
        if (string.IsNullOrWhiteSpace(normalized) || normalized.StartsWith('/') || normalized.AsSpan().IndexOfAny(InvalidLogicalPathCharacters) >= 0)
        {
            throw InputError(manifest, lineNumber, "Link must be an application-relative resource path without a query or fragment.");
        }

        List<string> components = [];
        foreach (var component in normalized.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (component == "..")
            {
                throw InputError(manifest, lineNumber, "Link must not be empty or traverse outside the application resource root.");
            }

            if (component != ".")
            {
                components.Add(component);
            }
        }

        if (components.Count == 0)
        {
            throw InputError(manifest, lineNumber, "Link must not be empty or traverse outside the application resource root.");
        }

        return string.Join('/', components);
    }

    /// <summary>Rejects duplicate generated partial-class identities with diagnostics on their actual XAML sources.</summary>
    /// <param name="root">The parsed page root.</param>
    /// <param name="file">The physical source diagnostic path.</param>
    /// <param name="classes">The previously selected class identities.</param>
    private static void ValidateClassIdentity(XamlElement root, string file, Dictionary<string, string> classes)
    {
        if (root.Attribute(XamlSyntax.Language + "Class") is not { } attribute)
        {
            return;
        }

        if (classes.TryAdd(attribute.Value, file))
        {
            return;
        }

        throw new XamlSyntax(file).Error(attribute, $"Duplicate x:Class '{attribute.Value}' also declared in '{classes[attribute.Value]}'.");
    }

    /// <summary>Excludes recursively discovered XAML beneath generated build directories.</summary>
    /// <param name="path">The candidate source path.</param>
    /// <returns>Whether any path component is a build output directory.</returns>
    private static bool IsBuildOutput(string path)
    {
        foreach (var part in path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
        {
            if (part is "obj" or "bin")
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Parses selected XML while preserving physical file and source line information.</summary>
    /// <param name="file">The absolute source page path.</param>
    /// <param name="rewriter">Rewrites attribute values as the page is read.</param>
    /// <returns>The parsed document root.</returns>
    private static XamlElement LoadRoot(string file, Func<XamlElement, XamlName, string, string> rewriter)
    {
        try
        {
            return XamlDocument.Load(file, rewriter);
        }
        catch (XmlException exception)
        {
            throw new InvalidDataException($"{file}({exception.LineNumber},{exception.LinePosition}): error RPF1001: {exception.Message}", exception);
        }
    }

    /// <summary>Creates a source-located diagnostic for input validation.</summary>
    /// <param name="file">The source or manifest diagnostic file.</param>
    /// <param name="line">The original input line.</param>
    /// <param name="message">The actionable validation message.</param>
    /// <returns>The compiler diagnostic exception.</returns>
    private static InvalidDataException InputError(string file, int line, string message) => new($"{file}({line},1): error RPF1001: {message}");
}
