using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RPF.Designer.Host;

/// <summary>Builds the project that owns a XAML page, and the projects it references, in memory.</summary>
public sealed partial class DesignerSession
{
    private const string ImplicitUsings = "global using global::System; global using global::System.Collections.Generic; global using global::System.IO; global using global::System.Linq; global using global::System.Threading; global using global::System.Threading.Tasks; global using global::System.Net.Http;";

    private sealed record ProjectInfo(string Path, string Directory, string AssemblyName, List<string> ProjectReferences, string Usings = "");

    private sealed record PageOverride(string RelativePath, XDocument Document, string ClassName, Type? RootType, string RootName);

    [GeneratedRegex("<AssemblyName>\\s*([^<\\s]+)\\s*</AssemblyName>", RegexOptions.IgnoreCase)]
    private static partial Regex AssemblyNameElement();

    [GeneratedRegex("<ProjectReference\\s+[^>]*Include\\s*=\\s*\"([^\"]+)\"", RegexOptions.IgnoreCase)]
    private static partial Regex ProjectReferenceElement();

    private static string? FindProjectFile(string? directory)
    {
        var dir = directory;
        for (var depth = 0; dir is { Length: > 0 } && depth < 8; depth++)
        {
            if (Directory.Exists(dir) && Directory.EnumerateFiles(dir, "*.csproj").FirstOrDefault() is { } found)
            {
                return found;
            }

            dir = System.IO.Path.GetDirectoryName(dir);
        }

        return null;
    }

    private static ProjectInfo ReadProject(string path)
    {
        var text = File.ReadAllText(path);
        var name = AssemblyNameElement().Match(text) is { Success: true } match ? match.Groups[1].Value : System.IO.Path.GetFileNameWithoutExtension(path);
        var directory = System.IO.Path.GetDirectoryName(path)!;
        var references = ProjectReferenceElement().Matches(text)
            .Select(m => System.IO.Path.GetFullPath(System.IO.Path.Combine(directory, m.Groups[1].Value.Replace('\\', '/'))))
            .Where(File.Exists)
            .ToList();
        var usings = new System.Text.StringBuilder();
        try
        {
            foreach (var item in DesignerXml.Parse(text).Descendants().Where(static e => e.Name.LocalName == "Using" && e.Attribute("Remove") is null))
            {
                if (item.Attribute("Include")?.Value is not { Length: > 0 } include)
                {
                    continue;
                }

                var alias = item.Attribute("Alias")?.Value;
                var isStatic = string.Equals(item.Attribute("Static")?.Value, "true", StringComparison.OrdinalIgnoreCase);
                _ = usings.Append("global using ").Append(isStatic ? "static " : string.Empty).Append(alias is null ? string.Empty : alias + " = ").Append("global::").Append(include).Append("; ");
            }
        }
        catch (XmlException)
        {
        }

        return new ProjectInfo(path, directory, name, references, usings.ToString());
    }

    /// <summary>Builds referenced projects first, then the page's project; returns assemblies in load order.</summary>
    private List<(string Name, byte[] Image)> BuildAll(RenderRequest request, XDocument working, string className, Type? rootType, List<Assembly> references, XElement root)
    {
        var page = new PageOverride("Preview.xaml", working, className, rootType, root.Name.LocalName);
        var projectFile = FindProjectFile(request.ProjectDirectory);
        var assemblies = new List<(string Name, byte[] Image)>();
        if (projectFile is null)
        {
            assemblies.Add(("RpfDesign", BuildProject(new ProjectInfo(string.Empty, string.Empty, "RpfDesign", []), assemblies, page, references, fullProject: false)));
            return assemblies;
        }

        var main = ReadProject(projectFile);
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { main.Path };
        foreach (var dependency in main.ProjectReferences)
        {
            BuildDependencies(dependency, visited, assemblies, references);
        }

        if (request.FilePath is { Length: > 0 } file)
        {
            var relative = System.IO.Path.GetRelativePath(main.Directory, System.IO.Path.GetFullPath(file));
            if (!relative.StartsWith("..", StringComparison.Ordinal) && !System.IO.Path.IsPathRooted(relative))
            {
                page = page with { RelativePath = relative };
            }
        }

        var baseline = assemblies.Count;
        try
        {
            // Faithful pass: every page and source file of the project, as a normal build sees them.
            assemblies.Add((main.AssemblyName, BuildProject(main, assemblies, page, references, fullProject: true)));
        }
        catch (DesignerException projectError)
        {
            assemblies.RemoveRange(baseline, assemblies.Count - baseline);
            // Sibling pages can be separate features. Keep local converters and controls
            // available when another feature prevents the full project from compiling.
            if (System.IO.Path.GetDirectoryName(page.RelativePath) is { Length: > 0 } folder
                && !folder.Split(System.IO.Path.DirectorySeparatorChar).Any(IsExcludedSegment))
            {
                var local = main with { Directory = System.IO.Path.Combine(main.Directory, folder) };
                var localPage = page with { RelativePath = System.IO.Path.GetFileName(page.RelativePath) };
                try
                {
                    assemblies.Add((main.AssemblyName, BuildProject(local, assemblies, localPage, references, fullProject: true)));
                    return assemblies;
                }
                catch (DesignerException)
                {
                    // Fall back to the standalone page below.
                }
            }

            try
            {
                assemblies.Add((main.AssemblyName, BuildProject(main, assemblies, page, references, fullProject: false)));
            }
            catch (DesignerException pageError)
            {
                throw new DesignerException($"{pageError.Message} (full project build: {projectError.Message})", pageError.Line, pageError.Column);
            }
        }

        return assemblies;
    }

    private void BuildDependencies(string projectPath, HashSet<string> visited, List<(string Name, byte[] Image)> assemblies, List<Assembly> references)
    {
        if (!visited.Add(projectPath))
        {
            return;
        }

        var info = ReadProject(projectPath);
        foreach (var dependency in info.ProjectReferences)
        {
            BuildDependencies(dependency, visited, assemblies, references);
        }

        try
        {
            assemblies.Add((info.AssemblyName, BuildProject(info, assemblies, null, references, fullProject: true)));
        }
        catch (DesignerException error)
        {
            throw new DesignerException($"Referenced project '{info.AssemblyName}' did not build: {error.Message}", error.Line, error.Column);
        }
    }

    private byte[] BuildProject(ProjectInfo project, List<(string Name, byte[] Image)> dependencies, PageOverride? page, List<Assembly> references, bool fullProject)
    {
        // The project controls AssemblyName. Keep it out of filesystem paths so
        // a malformed project cannot redirect the recursive cleanup below.
        var temp = Directory.CreateTempSubdirectory("rpf-designer-").FullName;
        var input = System.IO.Path.Combine(temp, "in");
        var output = System.IO.Path.Combine(temp, "out");
        _ = Directory.CreateDirectory(input);
        _ = Directory.CreateDirectory(output);
        try
        {
            if (project.Directory.Length > 0)
            {
                CopyProjectXaml(project.Directory, input, fullProject);
            }

            if (page is not null)
            {
                var pagePath = System.IO.Path.Combine(input, page.RelativePath);
                _ = Directory.CreateDirectory(System.IO.Path.GetDirectoryName(pagePath)!);
                page.Document.Save(pagePath);
            }

            InvokeCompiler(input, output, project.AssemblyName);

            var trees = new List<SyntaxTree>();
            foreach (var generated in Directory.EnumerateFiles(output, "*.g.cs"))
            {
                trees.Add(CSharpSyntaxTree.ParseText(File.ReadAllText(generated), path: generated));
            }

            var sources = fullProject && project.Directory.Length > 0 ? ReadProjectSources(project.Directory) : [];
            if (page is not null)
            {
                var separator = page.ClassName.LastIndexOf('.');
                var typeName = page.ClassName[(separator + 1)..];
                var ownsCodeBehind = sources.Exists(tree => tree.GetRoot().DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.ClassDeclarationSyntax>()
                    .Any(c => c.Identifier.Text == typeName && c.Modifiers.Any(static m => m.IsKind(SyntaxKind.PartialKeyword)) && c.BaseList is not null));
                if (!ownsCodeBehind)
                {
                    var baseType = page.RootType is null
                        ? throw new DesignerException($"Cannot resolve the root type '{page.RootName}'. Its code-behind must declare the base class.", 1, 1)
                        : page.RootType.FullName!.Replace('+', '.');
                    trees.Add(CSharpSyntaxTree.ParseText($"namespace {page.ClassName[..separator]} {{ public partial class {typeName} : global::{baseType} {{ }} }}"));
                }
            }

            if (sources.Count > 0)
            {
                trees.Add(CSharpSyntaxTree.ParseText(ImplicitUsings + " " + project.Usings));
            }

            trees.AddRange(sources);
            var metadata = _baseReferences.Value
                .Concat(references.Where(static a => !string.IsNullOrEmpty(a.Location)).Select(static a => (MetadataReference)MetadataReference.CreateFromFile(a.Location)))
                .Concat(dependencies.Select(static d => (MetadataReference)MetadataReference.CreateFromImage(d.Image, new MetadataReferenceProperties(aliases: default), documentation: null)))
                .ToList();
            var compilation = CSharpCompilation.Create(
                project.AssemblyName,
                trees,
                metadata,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable, allowUnsafe: true));
            using var stream = new MemoryStream();
            var result = compilation.Emit(stream);
            if (!result.Success)
            {
                var errors = result.Diagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error).Take(5).Select(static d => d.GetMessage());
                throw new DesignerException("Generated code did not compile: " + string.Join(" | ", errors), 1, 1);
            }

            return stream.ToArray();
        }
        finally
        {
            try
            {
                Directory.Delete(temp, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }

    private static bool IsExcludedSegment(string segment) =>
        segment is "bin" or "obj" or "node_modules" || segment.StartsWith('.');

    private static void CopyProjectXaml(string projectDirectory, string input, bool allPages)
    {
        var copied = 0;
        foreach (var file in Directory.EnumerateFiles(projectDirectory, "*.xaml", SearchOption.AllDirectories))
        {
            var relative = System.IO.Path.GetRelativePath(projectDirectory, file);
            var segments = relative.Split(System.IO.Path.DirectorySeparatorChar);
            if (copied >= 300 || segments.Any(IsExcludedSegment))
            {
                continue;
            }

            try
            {
                var document = DesignerXml.Load(file);
                var rootElement = document.Root;
                if (rootElement is null or { Name.LocalName: "Application" })
                {
                    continue;
                }

                var isDictionary = rootElement.Name.LocalName == "ResourceDictionary" && rootElement.Attribute(Xaml + "Class") is null;
                if (allPages || isDictionary)
                {
                    var target = System.IO.Path.Combine(input, relative);
                    _ = Directory.CreateDirectory(System.IO.Path.GetDirectoryName(target)!);
                    File.Copy(file, target, overwrite: true);
                    copied++;
                }
            }
            catch (XmlException)
            {
            }
        }
    }

    private static List<SyntaxTree> ReadProjectSources(string projectDirectory)
    {
        var trees = new List<SyntaxTree>();
        foreach (var file in Directory.EnumerateFiles(projectDirectory, "*.cs", SearchOption.AllDirectories))
        {
            var relative = System.IO.Path.GetRelativePath(projectDirectory, file);
            var segments = relative.Split(System.IO.Path.DirectorySeparatorChar);
            var fileName = System.IO.Path.GetFileName(file);
            if (trees.Count >= 800
                || segments.Any(IsExcludedSegment)
                || fileName.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase)
                || fileName.EndsWith(".Designer.cs", StringComparison.OrdinalIgnoreCase)
                || fileName.Equals("Program.cs", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            trees.Add(CSharpSyntaxTree.ParseText(File.ReadAllText(file), path: file));
        }

        return trees;
    }

    private static void InvokeCompiler(string input, string output, string assemblyName)
    {
        try
        {
            RPF.Xaml.Compiler.Compiler.Compile(input, output, assemblyName);
        }
        catch (Exception error) when (error is InvalidDataException or IOException or System.Xml.XmlException or ArgumentException)
        {
            var message = error.Message;
            var match = DiagnosticLocation().Match(message);
            throw match.Success
                ? new DesignerException(message, int.Parse(match.Groups["l"].Value, CultureInfo.InvariantCulture), int.Parse(match.Groups["c"].Value, CultureInfo.InvariantCulture))
                : new DesignerException(message, 1, 1);
        }
    }

    /// <summary>
    /// Copies the project's <c>Application.Resources</c> into the page so application-level resources resolve without
    /// creating an <c>Application</c> (only one may exist per process).
    /// </summary>
    private static void MergeApplicationResources(XDocument working, string? projectDirectory, string? pageFile)
    {
        if (projectDirectory is not { Length: > 0 } || !Directory.Exists(projectDirectory) || working.Root is not { } pageRoot)
        {
            return;
        }

        var appFile = Directory.EnumerateFiles(projectDirectory, "App.xaml", SearchOption.TopDirectoryOnly).FirstOrDefault();
        if (appFile is null)
        {
            return;
        }

        XDocument app;
        try
        {
            app = DesignerXml.Load(appFile);
        }
        catch (XmlException)
        {
            return;
        }

        var resources = app.Root?.Elements().FirstOrDefault(static e => e.Name.LocalName == "Application.Resources");
        if (resources is null || app.Root is not { Name.LocalName: "Application" } appRoot)
        {
            return;
        }

        var pageDirectory = pageFile is { Length: > 0 } ? System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(pageFile))! : projectDirectory;
        var appDirectory = System.IO.Path.GetDirectoryName(appFile)!;
        var presentation = XNamespace.Get(PresentationNs);
        var dictionary = new XElement(presentation + "ResourceDictionary");
        foreach (var declaration in appRoot.Attributes().Where(static a => a.IsNamespaceDeclaration))
        {
            var existing = pageRoot.Attribute(declaration.Name);
            if (existing is null && declaration.Name.LocalName != "xmlns")
            {
                dictionary.Add(new XAttribute(declaration));
            }
        }

        var source = resources.Elements().ToList();
        // The application's own dictionary (if declared) contributes its merged dictionaries and items directly.
        var items = source.Count == 1 && source[0].Name.LocalName == "ResourceDictionary" ? source[0].Nodes().ToList() : source.Cast<XNode>().ToList();
        foreach (var node in items)
        {
            dictionary.Add(node);
        }

        foreach (var merged in dictionary.DescendantsAndSelf().Where(static e => e.Name.LocalName == "ResourceDictionary" && e.Attribute("Source") is not null))
        {
            var value = merged.Attribute("Source")!.Value;
            if (value.StartsWith('/') || value.Contains(':', StringComparison.Ordinal))
            {
                continue;
            }

            var target = System.IO.Path.GetFullPath(System.IO.Path.Combine(appDirectory, Uri.UnescapeDataString(value)));
            merged.SetAttributeValue("Source", System.IO.Path.GetRelativePath(pageDirectory, target).Replace((char)92, '/'));
        }

        foreach (var attribute in dictionary.DescendantsAndSelf().SelectMany(static e => e.Attributes()).Where(static a => a.Name.NamespaceName is DesignNs or MarkupCompatNs).ToList())
        {
            attribute.Remove();
        }

        var pageResources = pageRoot.Elements().FirstOrDefault(e => e.Name.LocalName == pageRoot.Name.LocalName + ".Resources");
        if (pageResources is null)
        {
            pageResources = new XElement(pageRoot.Name.Namespace + (pageRoot.Name.LocalName + ".Resources"));
            pageRoot.AddFirst(pageResources);
        }

        var pageDictionary = pageResources.Elements().FirstOrDefault(static e => e.Name.LocalName == "ResourceDictionary");
        if (pageDictionary is null)
        {
            pageDictionary = new XElement(presentation + "ResourceDictionary");
            foreach (var child in pageResources.Nodes().ToList())
            {
                pageDictionary.Add(child);
            }

            pageResources.Add(pageDictionary);
        }

        foreach (var declaration in dictionary.Attributes().Where(static a => a.IsNamespaceDeclaration))
        {
            if (pageDictionary.Attribute(declaration.Name) is null && pageRoot.Attribute(declaration.Name) is null)
            {
                pageDictionary.Add(new XAttribute(declaration));
            }
        }

        // Application resources sit below the page's own, so they are inserted ahead of existing content.
        pageDictionary.AddFirst(dictionary.Nodes().ToList());
    }
}
