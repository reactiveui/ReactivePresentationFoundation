// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Compiles project XAML pages into partial C# classes.</summary>
internal static class Compiler
{
    /// <summary>The XAML class attribute name.</summary>
    private const string ClassAttribute = "Class";

    /// <summary>Replaces generated page sources after parsing all project XAML.</summary>
    /// <param name="projectDirectory">The source project directory.</param>
    /// <param name="outputDirectory">The destination for generated partial classes.</param>
    internal static void Compile(string projectDirectory, string outputDirectory)
    {
        _ = Directory.CreateDirectory(outputDirectory);
        foreach (var generatedFile in Directory.EnumerateFiles(outputDirectory, "*.g.cs"))
        {
            File.Delete(generatedFile);
        }

        var pages = LoadPages(projectDirectory);
        foreach (var page in pages)
        {
            var syntax = new XamlSyntax(page.File);
            var className = GetClassName(page.Root, syntax);
            var emitter = new XamlEmitter(syntax);
            _ = emitter.Emit(page.Root, "this", false);
            if (page.Root.Name.LocalName == "Application")
            {
                RegisterWindows(emitter, syntax, pages, projectDirectory);
            }

            var source = CreateSource(page.Root, className, emitter);
            File.WriteAllText(Path.Combine(outputDirectory, $"{className}.g.cs"), source);
        }
    }

    /// <summary>Loads source pages in deterministic path order.</summary>
    /// <param name="projectDirectory">The source directory to enumerate.</param>
    /// <returns>The parsed source paths and root elements.</returns>
    private static List<(string File, XElement Root)> LoadPages(string projectDirectory)
    {
        var paths = new List<string>();
        foreach (var file in Directory.EnumerateFiles(projectDirectory, "*.xaml", SearchOption.AllDirectories))
        {
            if (!IsBuildOutput(file))
            {
                paths.Add(file);
            }
        }

        paths.Sort(StringComparer.Ordinal);
        var pages = new List<(string File, XElement Root)>(paths.Count);
        foreach (var file in paths)
        {
            pages.Add((file, LoadRoot(file)));
        }

        return pages;
    }

    /// <summary>Excludes XAML beneath generated build directories.</summary>
    /// <param name="path">The source candidate path.</param>
    /// <returns>True if a path segment is bin or obj.</returns>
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

    /// <summary>Parses XML while retaining source line information.</summary>
    /// <param name="file">The source path.</param>
    /// <returns>The document root.</returns>
    private static XElement LoadRoot(string file)
    {
        try
        {
            return XDocument.Load(file, LoadOptions.SetLineInfo).Root
                ?? throw new InvalidDataException($"{file}(1,1): error RPF1001: Document requires a root element.");
        }
        catch (XmlException exception)
        {
            throw new InvalidDataException($"{file}({exception.LineNumber},{exception.LinePosition}): error RPF1001: {exception.Message}", exception);
        }
    }

    /// <summary>Requires a namespace-qualified valid class name.</summary>
    /// <param name="root">The page root.</param>
    /// <param name="syntax">The page diagnostics.</param>
    /// <returns>The validated class name.</returns>
    private static string GetClassName(XElement root, XamlSyntax syntax)
    {
        var className = (string?)root.Attribute(XamlSyntax.Language + ClassAttribute)
            ?? throw syntax.Error(root, "Root requires x:Class.");
        if (className.LastIndexOf('.') < 1)
        {
            throw syntax.Error(root, "x:Class must contain a namespace.");
        }

        foreach (var part in className.Split('.'))
        {
            if (!XamlSyntax.IsIdentifier(part))
            {
                throw syntax.Error(root, "x:Class must contain a namespace.");
            }
        }

        return className;
    }

    /// <summary>Adds factories for application window pages.</summary>
    /// <param name="emitter">The application's statement emitter.</param>
    /// <param name="syntax">The application diagnostics.</param>
    /// <param name="pages">All parsed project pages.</param>
    /// <param name="projectDirectory">The source project directory.</param>
    private static void RegisterWindows(XamlEmitter emitter, XamlSyntax syntax, List<(string File, XElement Root)> pages, string projectDirectory)
    {
        foreach (var window in pages)
        {
            if (window.Root.Name.LocalName != "Window")
            {
                continue;
            }

            var windowClass = (string?)window.Root.Attribute(XamlSyntax.Language + ClassAttribute)
                ?? throw syntax.Error(window.Root, "Window requires x:Class.");
            var pagePath = XamlSyntax.Quote(Path.GetRelativePath(projectDirectory, window.File).Replace('\\', '/'));
            _ = emitter.Statements.AppendLine(CultureInfo.InvariantCulture, $"RegisterPage({pagePath}, static () => new global::{windowClass}());");
        }
    }

    /// <summary>Wraps emitted members in the page's partial class.</summary>
    /// <param name="root">The page root deciding whether to emit an entry point.</param>
    /// <param name="className">The qualified generated class name.</param>
    /// <param name="emitter">The emitted fields and initialization statements.</param>
    /// <returns>The generated C# source.</returns>
    private static string CreateSource(XElement root, string className, XamlEmitter emitter)
    {
        var separator = className.LastIndexOf('.');
        var typeName = className[(separator + 1)..];
        var main = root.Name.LocalName == "Application"
            ? $"[global::System.STAThread] public static void Main() {{ var app = new {typeName}(); "
                + "global::RPF.Presentation.PresentationRuntime.ActivateApplication(app); app.InitializeComponent(); app.Run(); }"
            : string.Empty;
        return $"// Generated by the independently authored RPF XML compiler.\n#nullable enable\nnamespace {className[..separator]};\n"
            + $"public partial class {typeName} {{\n{emitter.Fields}\nprivate bool _rpfInitialized;\n"
            + $"public void InitializeComponent() {{ if (_rpfInitialized) return; _rpfInitialized = true;\n{emitter.Statements}\n}}\n{main}\n}}";
    }
}
