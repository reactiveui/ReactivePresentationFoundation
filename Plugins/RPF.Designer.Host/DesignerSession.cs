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

    private static bool IsUiElementCandidate(XElement element, List<Assembly> references, out Type? type)
    {
        type = ResolveType(element, references);
        if (type is not null)
        {
            return typeof(System.Windows.UIElement).IsAssignableFrom(type);
        }

        // Types from the project's own sources are not compiled yet; treat custom elements as designable.
        return element.Name.NamespaceName.StartsWith("clr-namespace:", StringComparison.Ordinal);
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
            original = XDocument.Parse(request.Xaml.TrimStart('﻿'), LoadOptions.SetLineInfo);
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

            if (IsDesignable(src) && IsUiElementCandidate(src, references, out var type))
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

                designables.Add(new Designable(designables.Count, src, field, type?.Name ?? src.Name.LocalName));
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

        MergeApplicationResources(working, request.ProjectDirectory, request.FilePath);
        var rootType = ResolveType(root, references);
        _generation++;
        var className = working.Root!.Attribute(Xaml + "Class")?.Value ?? "RpfDesigner.Preview" + _generation.ToString(CultureInfo.InvariantCulture);
        working.Root.SetAttributeValue(Xaml + "Class", className);

        var assemblies = BuildAll(request, working, className, rootType, references, root);
        var loadContext = new AssemblyLoadContext("rpf-design-" + _generation, isCollectible: true);
        try
        {
            Assembly loaded = null!;
            foreach (var (_, image) in assemblies)
            {
                using var stream = new MemoryStream(image);
                loaded = loadContext.LoadFromStream(stream);
            }

            var type = loaded.GetType(className, throwOnError: true)!;
            var instance = Activator.CreateInstance(type)!;
            _ = type.GetMethod("InitializeComponent", BindingFlags.Public | BindingFlags.Instance)!.Invoke(instance, null);
            RenderInstance(request, response, instance, type, designables, designSize);
            response.RootType = root.Name.LocalName;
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

        // Like the WPF designer, a UserControl/Page with no explicit or design-time size is sized to its content.
        if (designSize is null && instance is System.Windows.FrameworkElement { } auto and not System.Windows.Window)
        {
            var fixedWidth = !double.IsNaN(auto.Width) && auto.Width > 0;
            var fixedHeight = !double.IsNaN(auto.Height) && auto.Height > 0;
            surface.Measure(new System.Windows.Size(fixedWidth ? width : double.PositiveInfinity, fixedHeight ? height : double.PositiveInfinity));
            var desired = surface.DesiredSize;
            if (!fixedWidth && desired.Width >= 1 && !double.IsInfinity(desired.Width))
            {
                width = Math.Min(Math.Max(desired.Width, 32), width);
            }

            if (!fixedHeight && desired.Height >= 1 && !double.IsInfinity(desired.Height))
            {
                height = Math.Min(Math.Max(desired.Height, 32), height);
            }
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
            var runtimeType = target.GetType();
            if (!response.Types.TryGetValue(designable.TypeName, out var properties))
            {
                properties = Metadata.Describe(runtimeType);
                response.Types[designable.TypeName] = properties;
            }

            response.Elements.Add(new ElementInfo(
                designable.Index,
                designable.TypeName,
                source.Attribute(Xaml + "Name")?.Value ?? source.Attribute("Name")?.Value,
                GetLine(source),
                GetColumn(source),
                x,
                y,
                size.Width,
                size.Height,
                depthOf[designable.Index],
                parentOf[designable.Index])
            {
                Values = Metadata.ReadValues(target, properties),
            });
        }
    }

    private sealed record Designable(int Index, XElement Source, string Field, string TypeName);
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
