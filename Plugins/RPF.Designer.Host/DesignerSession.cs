using System.Globalization;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using SkiaSharp;

namespace RPF.Designer.Host;

/// <summary>Compiles one XAML document with the RPF compiler and renders it with the portable Skia renderer.</summary>
public sealed partial class DesignerSession
{
    private const string PresentationNs = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private const string MarkupCompatNs = "http://schemas.openxmlformats.org/markup-compatibility/2006";
    private const string DesignNs = "http://schemas.microsoft.com/expression/blend/2008";
    private const string NamePrefix = "__rpf";
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static readonly string[] NonDesignParents = ["Resources", "Style", "Template", "Triggers", "Setters", "Storyboard", "Behaviors"];

    private static readonly HashSet<string> NonDesignTypes = new(StringComparer.Ordinal)
    {
        "ResourceDictionary", "Style", "ControlTemplate", "DataTemplate", "ItemsPanelTemplate", "Setter", "Trigger", "DataTrigger", "EventTrigger", "MultiTrigger",
        "Binding", "RowDefinition", "ColumnDefinition",
    };

    private static readonly string[] DefaultNamespaces =
    [
        "System.Windows.Controls.", "System.Windows.", "System.Windows.Shapes.", "System.Windows.Controls.Primitives.", "System.Windows.Documents.", "System.Windows.Media.",
    ];

    private static readonly Lazy<Assembly[]> DefaultAssemblies = new(static () => [typeof(System.Windows.UIElement).Assembly, typeof(System.Windows.FrameworkElement).Assembly]);

    private readonly Lazy<MetadataReference[]> _baseReferences = new(LoadBaseReferences);
    private readonly HashSet<string> _eventNames = LoadEventNames();
    private int _generation;

    /// <summary>Handles one request.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The response; failures are reported as diagnostics.</returns>
    public RenderResponse Handle(RenderRequest request)
    {
        var response = new RenderResponse { Id = request.Id };
        try
        {
            Render(request, response);
        }
        catch (DesignerException error)
        {
            response.Ok = false;
            response.Diagnostics.Add(new Diagnostic("error", error.Message, error.Line, error.Column));
        }
        catch (Exception error)
        {
            response.Ok = false;
            response.Diagnostics.Add(new Diagnostic("error", error.GetType().Name + ": " + error.Message, 1, 1));
        }

        return response;
    }

    private static int GetLine(XElement element) => ((IXmlLineInfo)element).LineNumber;

    private static int GetColumn(XElement element) => ((IXmlLineInfo)element).LinePosition;

    private static bool IsDesignable(XElement element)
    {
        if (element.Name.LocalName.Contains('.', StringComparison.Ordinal) || NonDesignTypes.Contains(element.Name.LocalName))
        {
            return false;
        }

        for (var parent = element.Parent; parent is not null; parent = parent.Parent)
        {
            var name = parent.Name.LocalName;
            if (NonDesignTypes.Contains(name))
            {
                return false;
            }

            var isPropertyElement = name.Contains('.', StringComparison.Ordinal);
            if (isPropertyElement && NonDesignParents.Any(p => name.EndsWith(p, StringComparison.Ordinal)))
            {
                return false;
            }

            if (!isPropertyElement && name.EndsWith("Template", StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static HashSet<string> GetIgnorablePrefixes(XElement root)
    {
        var set = new HashSet<string>(StringComparer.Ordinal) { "d", "mc" };
        var value = root.Attributes().FirstOrDefault(static a => a.Name.LocalName == "Ignorable" && a.Name.NamespaceName == MarkupCompatNs)?.Value;
        if (value is not null)
        {
            foreach (var prefix in value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                set.Add(prefix);
            }
        }

        return set;
    }

    private static bool IsIgnorable(XName name, XElement scope, HashSet<string> ignorable)
    {
        if (name.Namespace == XNamespace.None)
        {
            return false;
        }

        if (name.NamespaceName is DesignNs or MarkupCompatNs)
        {
            return true;
        }

        var prefix = scope.GetPrefixOfNamespace(name.Namespace);
        return prefix is not null && ignorable.Contains(prefix);
    }

    private static (double W, double H)? ReadDesignSize(XElement root)
    {
        var width = root.Attribute(XName.Get("DesignWidth", DesignNs))?.Value;
        var height = root.Attribute(XName.Get("DesignHeight", DesignNs))?.Value;
        if (double.TryParse(width, NumberStyles.Float, CultureInfo.InvariantCulture, out var w) && double.TryParse(height, NumberStyles.Float, CultureInfo.InvariantCulture, out var h))
        {
            return (w, h);
        }

        return null;
    }

    private static Type? ResolveType(XElement element, List<Assembly> references)
    {
        var ns = element.Name.NamespaceName;
        var name = element.Name.LocalName;
        if (ns == PresentationNs)
        {
            foreach (var assembly in DefaultAssemblies.Value)
            {
                foreach (var prefix in DefaultNamespaces)
                {
                    if (assembly.GetType(prefix + name) is { } type)
                    {
                        return type;
                    }
                }
            }

            return null;
        }

        if (ns.StartsWith("clr-namespace:", StringComparison.Ordinal))
        {
            var parts = ns["clr-namespace:".Length..].Split(';');
            var clr = parts[0];
            var assemblyName = parts.Skip(1).Select(static p => p.Trim()).FirstOrDefault(static p => p.StartsWith("assembly=", StringComparison.Ordinal))?["assembly=".Length..];
            foreach (var assembly in references.Where(a => assemblyName is null || string.Equals(a.GetName().Name, assemblyName, StringComparison.OrdinalIgnoreCase)))
            {
                if (assembly.GetType(clr + "." + name) is { } found)
                {
                    return found;
                }
            }
        }

        return null;
    }

    private static List<Assembly> LoadProjectAssemblies(string[] paths)
    {
        var list = new List<Assembly>();
        foreach (var path in paths)
        {
            try
            {
                list.Add(AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(path)));
            }
            catch (Exception error) when (error is BadImageFormatException or IOException or FileLoadException)
            {
            }
        }

        return list;
    }

    private static MetadataReference[] LoadBaseReferences()
    {
        var trusted = (string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? string.Empty;
        var list = new List<MetadataReference>();
        foreach (var path in trusted.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            if (!path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            try
            {
                list.Add(MetadataReference.CreateFromFile(path));
            }
            catch (Exception error) when (error is BadImageFormatException or IOException)
            {
            }
        }

        return [.. list];
    }

    private static HashSet<string> LoadEventNames()
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        try
        {
            var type = Assembly.Load("RPF.Xaml.Compiler").GetType("RPF.Xaml.Compiler.AttributeEmitter");
            if (type?.GetField("EventNames", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) is IDictionary<string, string> names)
            {
                set.UnionWith(names.Keys);
            }
        }
        catch (Exception error) when (error is IOException or BadImageFormatException)
        {
        }

        set.UnionWith(["Click", "Loaded", "Unloaded", "Closed", "Closing", "Initialized", "SizeChanged", "MouseDown", "MouseUp", "MouseMove", "MouseEnter", "MouseLeave", "MouseLeftButtonDown", "MouseLeftButtonUp", "MouseRightButtonDown", "MouseRightButtonUp", "MouseWheel", "PreviewMouseDown", "PreviewMouseUp", "PreviewKeyDown", "PreviewKeyUp", "PreviewTextInput", "Drop", "DragEnter", "DragLeave", "DragOver", "ContextMenuOpening", "ToolTipOpening", "ToolTipClosing", "Activated", "Deactivated", "StateChanged", "ContentRendered"]);
        return set;
    }

    [GeneratedRegex(@"\((?<l>\d+),\s*(?<c>\d+)\)")]
    private static partial Regex DiagnosticLocation();

    private static void CopyProjectXaml(string projectDirectory, string input, bool allPages)
    {
        var copied = 0;
        foreach (var file in Directory.EnumerateFiles(projectDirectory, "*.xaml", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(projectDirectory, file);
            var segments = relative.Split(Path.DirectorySeparatorChar);
            if (copied >= 200 || segments.Any(static s => s is "bin" or "obj" or "node_modules" || s.StartsWith('.')))
            {
                continue;
            }

            try
            {
                var document = XDocument.Load(file);
                if (document.Root is { Name.LocalName: "Application" })
                {
                    continue;
                }

                if (allPages || (document.Root is { Name.LocalName: "ResourceDictionary" } dictionary && dictionary.Attribute(Xaml + "Class") is null))
                {
                    var target = Path.Combine(input, relative);
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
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
            var relative = Path.GetRelativePath(projectDirectory, file);
            var segments = relative.Split(Path.DirectorySeparatorChar);
            var fileName = Path.GetFileName(file);
            if (trees.Count >= 500
                || segments.Any(static s => s is "bin" or "obj" or "node_modules" || s.StartsWith('.'))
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

    private static void InvokeCompiler(string input, string output)
    {
        var assembly = Assembly.Load("RPF.Xaml.Compiler");
        var type = assembly.GetType("RPF.Xaml.Compiler.Compiler", throwOnError: true)!;
        var method = type.GetMethod("Compile", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static)!;
        try
        {
            _ = method.Invoke(null, [input, output, "RpfDesign", null]);
        }
        catch (TargetInvocationException error) when (error.InnerException is not null)
        {
            var message = error.InnerException.Message;
            var match = DiagnosticLocation().Match(message);
            throw match.Success
                ? new DesignerException(message, int.Parse(match.Groups["l"].Value, CultureInfo.InvariantCulture), int.Parse(match.Groups["c"].Value, CultureInfo.InvariantCulture))
                : new DesignerException(message, 1, 1);
        }
    }

    private static (double X, double Y) AbsoluteOrigin(System.Windows.Media.Visual visual, System.Windows.Media.Visual stop)
    {
        double x = 0, y = 0;
        for (var current = visual; current is not null && !ReferenceEquals(current, stop); current = current.VisualParent)
        {
            x += current.Bounds.X;
            y += current.Bounds.Y;
        }

        return (x, y);
    }

    private void Render(RenderRequest request, RenderResponse response)
    {
        XDocument original;
        try
        {
            original = XDocument.Parse(request.Xaml, LoadOptions.SetLineInfo);
        }
        catch (XmlException error)
        {
            throw new DesignerException(error.Message, error.LineNumber, error.LinePosition);
        }

        var root = original.Root ?? throw new DesignerException("The document has no root element.", 1, 1);
        if (root.Name.LocalName is "Application" or "ResourceDictionary")
        {
            throw new DesignerException($"'{root.Name.LocalName}' has no design surface. Open a Window, UserControl, Page or other visual root.", 1, 1);
        }

        var references = LoadProjectAssemblies(request.References);
        var working = new XDocument(original);
        var pairs = original.Root!.DescendantsAndSelf().Zip(working.Root!.DescendantsAndSelf(), static (o, w) => (Source: o, Copy: w)).ToList();
        var ignorable = GetIgnorablePrefixes(root);
        var designSize = ReadDesignSize(root);
        var designables = new List<Designable>();

        foreach (var (src, copy) in pairs)
        {
            if (IsIgnorable(src.Name, src, ignorable))
            {
                continue;
            }

            if (IsDesignable(src) && ResolveType(src, references) is { } type && typeof(System.Windows.UIElement).IsAssignableFrom(type))
            {
                string field;
                if (copy.Attribute(Xaml + "Name") is { } named)
                {
                    field = named.Value;
                }
                else if (copy.Attribute("Name") is { } plain && src != root)
                {
                    field = plain.Value;
                }
                else
                {
                    field = NamePrefix + designables.Count.ToString(CultureInfo.InvariantCulture);
                    copy.SetAttributeValue(Xaml + "Name", field);
                }

                designables.Add(new Designable(designables.Count, src, field, type));
            }

            foreach (var attribute in copy.Attributes().ToList())
            {
                if (attribute.IsNamespaceDeclaration)
                {
                    continue;
                }

                var isDesign = attribute.Name.Namespace != Xaml && IsIgnorable(attribute.Name, copy, ignorable);
                var isEvent = attribute.Name.Namespace == XNamespace.None && _eventNames.Contains(attribute.Name.LocalName);
                if (isDesign || isEvent)
                {
                    attribute.Remove();
                }
            }
        }

        foreach (var element in working.Root!.Descendants().ToList())
        {
            if (IsIgnorable(element.Name, element, ignorable))
            {
                element.Remove();
            }
        }

        var rootType = ResolveType(root, references)
            ?? throw new DesignerException($"Cannot resolve the root type '{root.Name.LocalName}'. Build the project so its controls can be loaded.", GetLine(root), GetColumn(root));
        _generation++;
        var className = working.Root!.Attribute(Xaml + "Class")?.Value ?? "RpfDesigner.Preview" + _generation.ToString(CultureInfo.InvariantCulture);
        working.Root.SetAttributeValue(Xaml + "Class", className);

        var assemblyBytes = Compile(request, working, className, rootType, references);
        var loadContext = new AssemblyLoadContext("rpf-design-" + _generation, isCollectible: true);
        try
        {
            using var stream = new MemoryStream(assemblyBytes);
            var loaded = loadContext.LoadFromStream(stream);
            var type = loaded.GetType(className, throwOnError: true)!;
            var instance = Activator.CreateInstance(type)!;
            _ = type.GetMethod("InitializeComponent", BindingFlags.Public | BindingFlags.Instance)!.Invoke(instance, null);
            RenderInstance(request, response, instance, type, designables, designSize);
            response.RootType = rootType.Name;
            response.Ok = true;
        }
        catch (TargetInvocationException error) when (error.InnerException is not null)
        {
            throw new DesignerException("Initialization failed: " + error.InnerException.Message, 1, 1);
        }
        finally
        {
            loadContext.Unload();
        }
    }

    private byte[] Compile(RenderRequest request, XDocument working, string className, Type rootType, List<Assembly> references)
    {
        var hasProject = request.ProjectDirectory is { Length: > 0 } directory && Directory.Exists(directory);
        if (hasProject)
        {
            try
            {
                // Faithful pass: every project page and source file, as a normal build would see them.
                return CompileCore(request, working, className, rootType, references, fullProject: true);
            }
            catch (DesignerException projectError)
            {
                // Fall back to the isolated page when another file does not build; keep both reasons for the user.
                try
                {
                    return CompileCore(request, working, className, rootType, references, fullProject: false);
                }
                catch (DesignerException pageError)
                {
                    throw new DesignerException($"{pageError.Message} (full project build: {projectError.Message})", pageError.Line, pageError.Column);
                }
            }
        }

        return CompileCore(request, working, className, rootType, references, fullProject: false);
    }

    private byte[] CompileCore(RenderRequest request, XDocument working, string className, Type rootType, List<Assembly> references, bool fullProject)
    {
        var temp = Path.Combine(Path.GetTempPath(), "rpf-designer", Environment.ProcessId.ToString(CultureInfo.InvariantCulture), _generation.ToString(CultureInfo.InvariantCulture));
        var input = Path.Combine(temp, "in");
        var output = Path.Combine(temp, "out");
        _ = Directory.CreateDirectory(input);
        _ = Directory.CreateDirectory(output);
        try
        {
            var pageRelative = "Preview.xaml";
            var projectDirectory = request.ProjectDirectory is { Length: > 0 } candidate && Directory.Exists(candidate) ? candidate : null;
            if (projectDirectory is not null)
            {
                CopyProjectXaml(projectDirectory, input, fullProject);
                if (request.FilePath is { Length: > 0 } file)
                {
                    var relative = Path.GetRelativePath(projectDirectory, Path.GetFullPath(file));
                    if (!relative.StartsWith("..", StringComparison.Ordinal) && !Path.IsPathRooted(relative))
                    {
                        pageRelative = relative;
                    }
                }
            }

            var pagePath = Path.Combine(input, pageRelative);
            _ = Directory.CreateDirectory(Path.GetDirectoryName(pagePath)!);
            working.Save(pagePath);
            InvokeCompiler(input, output);

            var trees = new List<SyntaxTree>();
            foreach (var generated in Directory.EnumerateFiles(output, "*.g.cs"))
            {
                trees.Add(CSharpSyntaxTree.ParseText(File.ReadAllText(generated), path: generated));
            }

            var separator = className.LastIndexOf('.');
            var typeName = className[(separator + 1)..];
            var sources = fullProject && projectDirectory is not null ? ReadProjectSources(projectDirectory) : [];
            var ownsCodeBehind = sources.Exists(tree => tree.GetRoot().DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.ClassDeclarationSyntax>()
                .Any(c => c.Identifier.Text == typeName && c.Modifiers.Any(static m => m.IsKind(SyntaxKind.PartialKeyword)) && c.BaseList is not null));
            if (!ownsCodeBehind)
            {
                trees.Add(CSharpSyntaxTree.ParseText($"namespace {className[..separator]} {{ public partial class {typeName} : global::{rootType.FullName!.Replace('+', '.')} {{ }} }}"));
            }

            if (sources.Count > 0)
            {
                trees.Add(CSharpSyntaxTree.ParseText("global using global::System; global using global::System.Collections.Generic; global using global::System.IO; global using global::System.Linq; global using global::System.Threading; global using global::System.Threading.Tasks; global using global::System.Net.Http;"));
            }

            trees.AddRange(sources);
            var metadata = _baseReferences.Value
                .Concat(references.Where(static a => !string.IsNullOrEmpty(a.Location)).Select(static a => (MetadataReference)MetadataReference.CreateFromFile(a.Location)))
                .ToList();
            var compilation = CSharpCompilation.Create(
                "RpfDesign" + _generation.ToString(CultureInfo.InvariantCulture),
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

    private static void RenderInstance(RenderRequest request, RenderResponse response, object instance, Type generated, List<Designable> designables, (double W, double H)? designSize)
    {
        var surface = (System.Windows.UIElement)instance;
        var background = request.Dark ? new SKColor(0x1e, 0x1f, 0x22) : SKColors.White;
        var width = designSize?.W ?? (request.Width > 0 ? request.Width : 640);
        var height = designSize?.H ?? (request.Height > 0 ? request.Height : 400);

        if (instance is System.Windows.FrameworkElement element)
        {
            if (!double.IsNaN(element.Width) && element.Width > 0)
            {
                width = element.Width;
            }

            if (!double.IsNaN(element.Height) && element.Height > 0)
            {
                height = element.Height;
            }
        }

        if (instance is System.Windows.Window { Background: System.Windows.Media.SolidColorBrush brush })
        {
            background = new SKColor(brush.Color.R, brush.Color.G, brush.Color.B, brush.Color.A);
        }

        width = Math.Clamp(Math.Ceiling(width), 16, 4096);
        height = Math.Clamp(Math.Ceiling(height), 16, 4096);
        surface.Measure(new System.Windows.Size(width, height));
        surface.Arrange(new System.Windows.Rect(0, 0, width, height));

        var scale = Math.Clamp(request.Scale, 0.25, 4);
        using var bitmap = new SKBitmap((int)Math.Ceiling(width * scale), (int)Math.Ceiling(height * scale));
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(background);
            canvas.Scale((float)scale);
            new RPF.Wpf.Skia.SkiaVisualRenderer().Render(surface, canvas);
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        response.Png = Convert.ToBase64String(data.ToArray());
        response.Width = (int)width;
        response.Height = (int)height;

        var parentOf = new Dictionary<int, int>();
        foreach (var designable in designables)
        {
            parentOf[designable.Index] = designables.LastOrDefault(d => d.Index < designable.Index && designable.Source.Ancestors().Contains(d.Source))?.Index ?? -1;
        }

        var depthOf = new Dictionary<int, int>();
        foreach (var designable in designables)
        {
            var parent = parentOf[designable.Index];
            depthOf[designable.Index] = parent < 0 ? 0 : depthOf[parent] + 1;
        }

        foreach (var designable in designables)
        {
            var field = generated.GetField(designable.Field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            var target = field?.GetValue(instance) as System.Windows.UIElement ?? (designable.Index == 0 ? surface : null);
            if (target is null)
            {
                continue;
            }

            var (x, y) = AbsoluteOrigin(target, surface);
            var size = target.RenderSize;
            var source = designable.Source;
            response.Elements.Add(new ElementInfo(
                designable.Index,
                designable.Type.Name,
                source.Attribute(Xaml + "Name")?.Value ?? source.Attribute("Name")?.Value,
                GetLine(source),
                GetColumn(source),
                x,
                y,
                size.Width,
                size.Height,
                depthOf[designable.Index],
                parentOf[designable.Index]));
        }
    }

    private sealed record Designable(int Index, XElement Source, string Field, Type Type);
}

/// <summary>A user-facing designer failure with a source position.</summary>
/// <param name="message">The message.</param>
/// <param name="line">The 1-based line.</param>
/// <param name="column">The 1-based column.</param>
public sealed class DesignerException(string message, int line, int column) : Exception(message)
{
    /// <summary>Gets the 1-based line.</summary>
    public int Line { get; } = line;

    /// <summary>Gets the 1-based column.</summary>
    public int Column { get; } = column;
}
