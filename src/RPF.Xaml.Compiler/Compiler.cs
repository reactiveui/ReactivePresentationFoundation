// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Compiles project XAML pages into partial C# classes.</summary>
internal static class Compiler
{
    /// <summary>The XAML class attribute name.</summary>
    private const string ClassAttribute = "Class";

    /// <summary>The application root element name.</summary>
    private const string ApplicationElement = "Application";

    /// <summary>The dictionary root element name.</summary>
    private const string DictionaryElement = "ResourceDictionary";

    /// <summary>Replaces generated page sources after parsing all project XAML.</summary>
    /// <param name="projectDirectory">The source project directory.</param>
    /// <param name="outputDirectory">The destination for generated partial classes.</param>
    /// <param name="assemblyName">The assembly identity used by component resource URIs.</param>
    /// <param name="pageManifest">The optional authoritative physical-path and Link-path manifest.</param>
    /// <param name="semanticManifest">The optional authoritative C# source and reference input manifest.</param>
    internal static void Compile(string projectDirectory, string outputDirectory, string? assemblyName = null, string? pageManifest = null, string? semanticManifest = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);
        projectDirectory = Path.GetFullPath(projectDirectory);
        assemblyName = GetAssemblyName(projectDirectory, assemblyName);
        var pages = CompilerInputs.Load(projectDirectory, pageManifest, assemblyName);
        var semantics = CompiledBindingSemantics.Load(semanticManifest, assemblyName);
        _ = Directory.CreateDirectory(outputDirectory);
        foreach (var generatedFile in Directory.EnumerateFiles(outputDirectory, "*.g.cs"))
        {
            File.Delete(generatedFile);
        }

        var registry = new StringBuilder();
        var factories = new StringBuilder();
        var resourceIndex = 0;
        var usesCustomLiteralConverter = false;
        foreach (var page in pages)
        {
            var syntax = new XamlSyntax(page.File, semantics);
            var emitter = new XamlEmitter(
                syntax,
                page.LogicalPath,
                pageNames: page.Root.Name.LocalName is not (ApplicationElement or DictionaryElement),
                classFields: page.Root.Name.LocalName != DictionaryElement,
                pageAssembly: assemblyName);
            if (page.Root.Name.LocalName == DictionaryElement)
            {
                var method = $"Create{resourceIndex.ToString(CultureInfo.InvariantCulture)}";
                resourceIndex++;
                var dictionary = emitter.Emit(page.Root, null, false);
                usesCustomLiteralConverter |= emitter.UsesCustomLiteralConverter;
                _ = factories.AppendLine(
                    CultureInfo.InvariantCulture,
                    $"private static global::System.Windows.ResourceDictionary {method}() {{\n{emitter.CompleteInitialization(dictionary)}\n}}");
                var relative = page.LogicalPath;
                foreach (var alias in new[] { relative, $"/{assemblyName};component/{relative}" })
                {
                    _ = registry.Append("global::System.Windows.ResourceDictionary.RegisterSource(new global::System.Uri(");
                    _ = registry.AppendLine(CultureInfo.InvariantCulture, $"{XamlSyntax.Quote(alias)}, global::System.UriKind.RelativeOrAbsolute), {method});");
                }

                if (page.Root.Attribute(XamlSyntax.Language + ClassAttribute) is null)
                {
                    continue;
                }

                emitter = new(syntax, page.LogicalPath, pageNames: false, classFields: true, pageAssembly: assemblyName);
            }

            var className = GetClassName(page.Root, syntax);
            _ = emitter.Emit(page.Root, "this", false);
            usesCustomLiteralConverter |= emitter.UsesCustomLiteralConverter;
            if (page.Root.Name.LocalName == ApplicationElement)
            {
                RegisterWindows(emitter, pages);
                RegisterCompiledRoots(emitter, pages, assemblyName);
            }

            var source = CreateSource(page.Root, className, emitter, pages.Exists(static page => page.Root.Name.LocalName == DictionaryElement));
            File.WriteAllText(Path.Combine(outputDirectory, $"{className}.g.cs"), source);
        }

        WriteSupportSources(outputDirectory, usesCustomLiteralConverter, resourceIndex, registry, factories);
    }

    /// <summary>Writes project-wide generated helpers required by emitted pages.</summary>
    /// <param name="outputDirectory">The generated-source destination.</param>
    /// <param name="usesCustomLiteralConverter">Whether custom CLR literals were emitted.</param>
    /// <param name="resourceCount">The number of generated resource dictionary factories.</param>
    /// <param name="registry">The logical resource URI registrations.</param>
    /// <param name="factories">The generated dictionary construction methods.</param>
    private static void WriteSupportSources(
        string outputDirectory,
        bool usesCustomLiteralConverter,
        int resourceCount,
        StringBuilder registry,
        StringBuilder factories)
    {
        if (usesCustomLiteralConverter)
        {
            WriteCustomLiteralConverter(outputDirectory);
        }

        if (resourceCount == 0)
        {
            return;
        }

        WriteResourceRegistry(outputDirectory, registry, factories);
    }

    /// <summary>Writes the shared typed converter used by application-defined CLR property literals.</summary>
    /// <param name="outputDirectory">The generated-source destination.</param>
    private static void WriteCustomLiteralConverter(string outputDirectory)
    {
        const string Source = """
            // Generated by the independently authored RPF XML compiler.
            #nullable enable
            namespace RPF.Xaml.Generated;

            internal static class XamlLiteralConverter
            {
                internal static void Set<TTarget, TValue>(
                    TTarget target,
                    global::System.Func<TTarget, TValue> valueType,
                    global::System.Action<TTarget, TValue> setter,
                    string text)
                {
                    setter(target, Convert(target, valueType, text));
                }

                internal static void SetWithOwner<TTarget, TValue>(
                    TTarget target,
                    global::System.Func<TTarget, TValue> valueType,
                    global::System.Action<TTarget, TValue> setter,
                    string text,
                    global::System.Type owner,
                    string attribute,
                    string file,
                    int line,
                    int position)
                {
                    _ = valueType;
                    object? converted = typeof(TValue) == typeof(global::System.Windows.Input.ICommand)
                        ? (object?)global::RPF.CompiledCommandResolver.Resolve(text, owner, attribute, file, line, position)
                        : Convert(target, valueType, text);
                    setter(target, (TValue)converted!);
                }

                internal static TValue Convert<TTarget, TValue>(
                    TTarget target,
                    global::System.Func<TTarget, TValue> valueType,
                    string text)
                {
                    _ = target;
                    _ = valueType;
                    object? converted = typeof(TValue) == typeof(string) || typeof(TValue) == typeof(object)
                        ? text
                        : global::RPF.RuntimeTypeRegistry.GetConverter(typeof(TValue)).ConvertFromInvariantString(text);
                    return (TValue)converted!;
                }
            }
            """;
        File.WriteAllText(Path.Combine(outputDirectory, "RpfXamlLiteralConverter.g.cs"), Source);
    }

    /// <summary>Writes the generated registration methods and dictionary factories.</summary>
    /// <param name="outputDirectory">The generated-source destination.</param>
    /// <param name="registry">The logical resource URI registrations.</param>
    /// <param name="factories">The generated dictionary construction methods.</param>
    private static void WriteResourceRegistry(string outputDirectory, StringBuilder registry, StringBuilder factories)
    {
        var source = "// Generated by the independently authored RPF XML compiler.\n#nullable enable\n"
            + "internal static class RpfResourceRegistry {\nprivate static bool _registered;\n"
            + "[global::System.Runtime.CompilerServices.ModuleInitializer]\ninternal static void Initialize() {\n"
            + "if (global::System.Runtime.Loader.AssemblyLoadContext.GetLoadContext(global::System.Reflection.Assembly.GetExecutingAssembly()) "
            + "!= global::System.Runtime.Loader.AssemblyLoadContext.Default) Register();\n}\n"
            + "[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]\n"
            + "internal static void Register() { if (_registered) return; _registered = true;\n"
            + registry + "}\n" + factories + "}\n";
        File.WriteAllText(Path.Combine(outputDirectory, "RpfResourceRegistry.g.cs"), source);
    }

    /// <summary>Validates a supplied assembly identity or preserves the legacy project-directory default.</summary>
    /// <param name="projectDirectory">The source project directory.</param>
    /// <param name="assemblyName">The optional caller-supplied assembly identity.</param>
    /// <returns>The nonempty resource assembly identity.</returns>
    private static string GetAssemblyName(string projectDirectory, string? assemblyName)
    {
        if (assemblyName is null)
        {
            return new DirectoryInfo(projectDirectory).Name;
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(assemblyName);
        return assemblyName;
    }

    /// <summary>Requires a namespace-qualified valid class name.</summary>
    /// <param name="root">The page root.</param>
    /// <param name="syntax">The page diagnostics.</param>
    /// <returns>The validated class name.</returns>
    private static string GetClassName(XamlElement root, XamlSyntax syntax)
    {
        var className = root.Attribute(XamlSyntax.Language + ClassAttribute)?.Value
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

    /// <summary>Adds the registration of a compiled root, which navigation and <c>Application.LoadComponent</c> use to create it without reflection.</summary>
    /// <param name="roots">The registration statements.</param>
    /// <param name="page">The page.</param>
    /// <param name="className">The qualified class name of the root.</param>
    /// <param name="assemblyName">The assembly that holds the resource.</param>
    private static void AppendRootRegistration(StringBuilder roots, CompilerPage page, string className, string assemblyName)
    {
        _ = roots.AppendLine(
            CultureInfo.InvariantCulture,
            $"global::RPF.Presentation.CompiledRoots.Register({XamlSyntax.Quote(assemblyName)}, {XamlSyntax.Quote(page.LogicalPath)}, "
            + $"static () => {{ var root = new global::{className}(); root.InitializeComponent(); return root; }}, "
            + $"static root => ((global::{className})root).InitializeComponent());");
    }

    /// <summary>Adds the registration of every compiled root of the project to the application's initialization, next to the window registrations.</summary>
    /// <param name="emitter">The application's statement emitter.</param>
    /// <param name="pages">All parsed project pages.</param>
    /// <param name="assemblyName">The assembly that holds the resources.</param>
    private static void RegisterCompiledRoots(XamlEmitter emitter, List<CompilerPage> pages, string assemblyName)
    {
        foreach (var page in pages)
        {
            if (page.Root.Name.LocalName != ApplicationElement && page.Root.Attribute(XamlSyntax.Language + ClassAttribute) is not null)
            {
                AppendRootRegistration(emitter.Statements, page, GetClassName(page.Root, new(page.File)), assemblyName);
            }
        }
    }

    /// <summary>Adds factories for application window pages.</summary>
    /// <param name="emitter">The application's statement emitter.</param>
    /// <param name="pages">All parsed project pages.</param>
    private static void RegisterWindows(XamlEmitter emitter, List<CompilerPage> pages)
    {
        foreach (var window in pages)
        {
            if (window.Root.Name.LocalName != "Window")
            {
                continue;
            }

            var windowClass = GetClassName(window.Root, new(window.File));
            var pagePath = XamlSyntax.Quote(window.LogicalPath);
            _ = emitter.Statements.AppendLine(CultureInfo.InvariantCulture, $"RegisterPage({pagePath}, static () => new global::{windowClass}());");
        }
    }

    /// <summary>Wraps emitted members in the page's partial class.</summary>
    /// <param name="root">The page root deciding whether to emit an entry point.</param>
    /// <param name="className">The qualified generated class name.</param>
    /// <param name="emitter">The emitted fields and initialization statements.</param>
    /// <param name="hasResources">Whether generated dictionary sources require registration.</param>
    /// <returns>The generated C# source.</returns>
    private static string CreateSource(XamlElement root, string className, XamlEmitter emitter, bool hasResources)
    {
        var separator = className.LastIndexOf('.');
        var typeName = className[(separator + 1)..];
        var main = root.Name.LocalName == ApplicationElement
            ? "/// <summary>Runs the generated portable application.</summary>\n"
                + $"public static global::System.Threading.Tasks.Task<int> RunPortable() => global::RPF.Sdk.Internal.WpfBootstrap.RunAsync(static () => new {typeName}(), "
                + $"static app => (({typeName})app).InitializeComponent());"
            : string.Empty;

        // A Task-returning Main gets a synthesized CLR entry point without STAThread.
        // Keep the synchronous entry on STA while awaiting the bootstrap's asynchronous cleanup.
        // The compatibility host loads the application by file path, which a Native AOT executable cannot do, so the launcher
        // calls the entry directly when dynamic code is not supported (the compiler removes the host call there).
        return $"// Generated by the independently authored RPF XML compiler.\n#nullable enable\nnamespace {className[..separator]};\n"
            + $"public partial class {typeName} {{\n{emitter.Fields}\nprivate bool _rpfInitialized;\n"
            + "/// <summary>Constructs the elements declared in this XAML page.</summary>\n"
            + "public void InitializeComponent() { if (_rpfInitialized) return; _rpfInitialized = true;\n"
            + (hasResources ? "global::RpfResourceRegistry.Register();\n" : string.Empty)
            + $"{emitter.CompleteInitialization()}\n}}\n{main}\n}}"
            + (root.Name.LocalName == ApplicationElement
                ? "\ninternal static class RpfApplicationLauncher { [global::System.STAThread] public static int Main() => "
                    + "global::System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported ? Launch() : "
                    + $"global::{className}.RunPortable().GetAwaiter().GetResult();\n"
                    + "private static int Launch() => "
                    + "global::RPF.Wpf.Compatibility.WpfCompatibilityHost.LaunchAsync(global::System.Reflection.Assembly.GetExecutingAssembly(), "
                    + $"{XamlSyntax.Quote(className)}, \"RunPortable\").GetAwaiter().GetResult(); }}\n"
                : string.Empty);
    }
}
