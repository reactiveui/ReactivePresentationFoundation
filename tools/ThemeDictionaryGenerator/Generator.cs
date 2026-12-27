using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace ThemeDictionaryGenerator;

/// <summary>The options of one run.</summary>
internal sealed class Options
{
    public string Xaml { get; set; } = string.Empty;

    public string OutDir { get; set; } = string.Empty;

    public string ClassName { get; set; } = string.Empty;

    public string Namespace { get; set; } = "Microsoft.Windows.Themes";

    public string AssemblyName { get; set; } = string.Empty;

    public string ResourceName { get; set; } = string.Empty;

    public string SourceLabel { get; set; } = string.Empty;

    /// <summary>Gets the controls whose resource keys use exact, scoped C# identifiers.</summary>
    public HashSet<string> NamedControls { get; } = new(StringComparer.Ordinal);

    public bool TestMode { get; set; }

    public bool InitializerOnly { get; set; }

    public string? ExternAlias { get; set; }

    public List<string> Uris { get; } = [];

    public HashSet<string> SkipUsings { get; } = new(StringComparer.Ordinal);

    public List<string> RefDirectories { get; } = [];

    public List<string> ThemeAssemblies { get; } = [];

    public string Prefix { get; set; } = "Theme";

    public int MaxFileLines { get; set; } = 850;
}

/// <summary>A scope of names and types of a style or a template.</summary>
internal sealed class Scope
{
    public Scope? Parent { get; init; }

    public Type? SelfType { get; set; }

    public Type? TemplateTarget { get; set; }

    public Dictionary<string, Type> Names { get; set; } = new(StringComparer.Ordinal);

    public HashSet<string> Animated { get; set; } = new(StringComparer.Ordinal);

    public Dictionary<string, LocalResource> Locals { get; } = new(StringComparer.Ordinal);

    public Scope Child() => new() { Parent = this, SelfType = SelfType, TemplateTarget = TemplateTarget, Names = Names, Animated = Animated };

    public bool TryLocal(string key, out LocalResource? found)
    {
        for (var s = this; s is not null; s = s.Parent)
        {
            if (!s.Locals.TryGetValue(key, out found))
            {
                continue;
            }

            if (!found.Hidden)
            {
                return true;
            }

            s = found.Scope;
        }

        found = null;
        return false;
    }
}

/// <summary>A resource of a local dictionary, which is built the first time something refers to it.</summary>
internal sealed class LocalResource(XElement element, Scope scope, Type type, string key)
{
    public string Key { get; } = key;

    public bool Hidden { get; init; }

    public XElement Element { get; } = element;

    public Scope Scope { get; } = scope;

    public Type Type { get; } = type;

    public MethodW? Method { get; set; }
}

internal enum VKind
{
    Plain,
    Dynamic,
    TemplateBinding,
    Binding,
}

internal readonly record struct Val(string Expr, VKind Kind, Type? Type = null);

/// <summary>Generates the C# of a theme dictionary from its XAML.</summary>
internal sealed partial class Generator
{
    private const string XamlNs = "http://schemas.microsoft.com/winfx/2006/xaml";
    private const int ChunkSize = 24;
    private const int MethodLimit = 28;
    private const int SpillSize = 2;

    private readonly Options _o;
    private readonly TypeModel _m;
    private readonly Interner _i = new();
    private readonly List<MethodW> _methods = [];
    private readonly HashSet<Type> _factoryTypes = [];
    private readonly Dictionary<string, MethodW> _methodByName = new(StringComparer.Ordinal);
    private int _methodCounter;

    public Generator(Options options, TypeModel model)
    {
        _o = options;
        _m = model;
    }

    public void Run()
    {
        var doc = XDocument.Load(_o.Xaml, LoadOptions.SetLineInfo);
        var root = doc.Root!;
        var top = new Scope();
        var adds = new List<string>();
        var count = 0;
        foreach (var child in InDependencyOrder(root.Elements().ToList()))
        {
            try
            {
                var key = ResourceKey(child, top, null!);
                if (string.Equals(child.Name.LocalName, "DynamicResource", StringComparison.Ordinal))
                {
                    // A resource that refers to a system color is the color of the system when the dictionary is built, which is what a static reference to it reads.
                    var system = SystemValue(Attr(child, "ResourceKey") ?? string.Empty, child) ?? throw Fail(child, "a dynamic resource entry that is no system value");
                    adds.Add($"_resources.Add({key}, {system.Expr});");
                    continue;
                }

                var type = _m.ResolveElement(child.Name) ?? throw Fail(child, "unknown element type");
                if (IsLiteralResource(child, type))
                {
                    adds.Add($"_resources.Add({key}, {Literal(child.Value.Trim(), type, child)});");
                    continue;
                }

                var method = NewMethod(_m.CsName(type), $"Creates top level resource {++count} of the dictionary", child);
                var result = Obj(child, top, method, true);
                method.Add($"return {result.Var};");
                method.ReturnType = _m.CsName(result.Type);
                adds.Add($"_resources.Add({key}, {method.Name}());");
            }
            catch (GeneratorException ex)
            {
                Console.Error.WriteLine("ERROR " + ex.Message);
                Errors++;
            }
        }

        var buildMethods = new List<MethodW>();
        for (var i = 0; i < adds.Count; i += ChunkSize)
        {
            var chunk = NewRaw("void", $"Adds the top level resources {i + 1} to {Math.Min(i + ChunkSize, adds.Count)} to the dictionary");
            chunk.UsesInstance = true;
            foreach (var add in adds.Skip(i).Take(ChunkSize))
            {
                chunk.Add(add);
            }

            buildMethods.Add(chunk);
        }

        _buildChunks = buildMethods;
        Layout();
    }

    /// <summary>Puts a style after the style it is based on when that one is defined later in the file, because a static resource reads only what is already in the dictionary.</summary>
    private static List<XElement> InDependencyOrder(List<XElement> children)
    {
        var byKey = new Dictionary<string, XElement>(StringComparer.Ordinal);
        foreach (var child in children)
        {
            var target = Attr(child, "TargetType");
            byKey.TryAdd(NormalKey(KeyOf(child) ?? (target is null || target.StartsWith('{') ? target ?? string.Empty : "{x:Type " + target + "}")), child);
        }

        var ordered = new List<XElement>();
        var done = new HashSet<XElement>();
        foreach (var child in children)
        {
            Emit(child);
        }

        return ordered;

        void Emit(XElement child)
        {
            if (!done.Add(child))
            {
                return;
            }

            var basedOn = Attr(child, "BasedOn");
            if (basedOn is not null && basedOn.StartsWith("{StaticResource ", StringComparison.Ordinal) && byKey.TryGetValue(NormalKey(basedOn["{StaticResource ".Length..^1]), out var parent))
            {
                Emit(parent);
            }

            ordered.Add(child);
        }
    }

    /// <summary>Gets the text that stands for a key, the same for the type written with or without the markup extension.</summary>
    private static string NormalKey(string key)
    {
        var text = key.Trim();
        if (text.StartsWith("{x:Type ", StringComparison.Ordinal))
        {
            text = text["{x:Type ".Length..^1];
        }

        return text.Trim();
    }

    public int Errors { get; private set; }

    public List<string> Warnings { get; } = [];

    private List<MethodW> _buildChunks = [];

    private static GeneratorException Fail(XObject node, string message)
    {
        var info = node as IXmlLineInfo ?? node.Parent as IXmlLineInfo;
        var line = info?.LineNumber ?? 0;
        return new GeneratorException($"line {line}: {message}");
    }

    /// <summary>Continues the statements that add to an object in a new method when the current one is full.</summary>
    private MethodW MaybeContinue(MethodW w, string variable, Type type, XElement at)
    {
        if (w.Statements < MethodLimit)
        {
            return w;
        }

        var next = NewMethod("void", "Adds more to an object of an earlier method", at);
        next.Params.Add((_m.CsName(type), variable, "The object to add to."));
        next.Counter = w.Counter;
        w.Add($"{next.Name}({variable});");
        w.Call(next);
        return next;
    }

    private MethodW NewRaw(string returnType, string summary)
    {
        var m = new MethodW($"Build{++_methodCounter}", returnType, summary);
        _methods.Add(m);
        return m;
    }

    private MethodW NewMethod(string returnType, string summary, XElement at)
    {
        var line = (at as IXmlLineInfo)?.LineNumber ?? 0;
        var m = new MethodW($"Create{++_methodCounter}", returnType, $"{summary} (line {line.ToString(CultureInfo.InvariantCulture)} of the XAML)");
        _methods.Add(m);
        _methodByName[m.Name] = m;
        return m;
    }

    private static string? Attr(XElement e, string name) =>
        e.Attribute(name)?.Value ?? e.Attribute(XName.Get(name, XamlNs))?.Value;

    private static string? NameOf(XElement e) => Attr(e, "Name") ?? e.Attribute(XName.Get("Name", XamlNs))?.Value;

    private static string? KeyOf(XElement e) => e.Attribute(XName.Get("Key", XamlNs))?.Value;

    private static bool IsPropertyElement(XElement e) => e.Name.LocalName.Contains('.', StringComparison.Ordinal);

    private static int Size(XElement e)
    {
        var n = 1;
        foreach (var c in e.Elements())
        {
            n += Size(c);
        }

        return n;
    }

    /// <summary>Gets the expression of the key of a resource.</summary>
    private string ResourceKey(XElement e, Scope sc, MethodW w)
    {
        var key = KeyOf(e);
        if (key is not null)
        {
            return KeyExpr(key, e);
        }

        var type = _m.ResolveElement(e.Name);
        var targetText = Attr(e, "TargetType");
        if (string.Equals(e.Name.LocalName, "Style", StringComparison.Ordinal) && targetText is not null)
        {
            return $"typeof({_m.CsName(ParseTypeRef(targetText, e))})";
        }

        var dataType = Attr(e, "DataType");
        if (dataType is not null && type is not null && string.Equals(type.Name, "DataTemplate", StringComparison.Ordinal))
        {
            return $"new {_m.CsName(_m.FindType("System.Windows", "DataTemplateKey")!)}(typeof({_m.CsName(ParseTypeRef(dataType, e))}))";
        }

        throw Fail(e, "a resource without a key");
    }

    /// <summary>Gets the expression of a key written in XAML: a string, an x:Type, an x:Static or a ComponentResourceKey.</summary>
    private string KeyExpr(string key, XElement ctx)
    {
        if (!MarkupExtensionText.IsMarkup(key))
        {
            if (_o.NamedControls.Any(control => key.StartsWith(control, StringComparison.Ordinal)
                || key.StartsWith("Default" + control, StringComparison.Ordinal)))
            {
                _ = _i.ResourceKeys.Add(key);
            }

            return _i.Str(key);
        }

        var ext = MarkupExtensionText.Parse(key);
        switch (ext.Name)
        {
            case "x:Type":
                return $"typeof({_m.CsName(ParseTypeRef(ext.Positional[0], ctx))})";
            case "x:Static":
                return StaticExpr(ext.Positional[0], ctx, out _);
            case "ComponentResourceKey":
                {
                    var typeText = ext.Get("TypeInTargetAssembly") ?? throw new GeneratorException("ComponentResourceKey without a type");
                    var id = ext.Get("ResourceId") ?? throw new GeneratorException("ComponentResourceKey without an id");
                    var type = ParseTypeRef(typeText, ctx);
                    return $"new {_m.CsName(_m.FindType("System.Windows", "ComponentResourceKey")!)}(typeof({_m.CsName(type)}), {_i.Str(id)})";
                }

            default:
                throw new GeneratorException("unsupported key " + key);
        }
    }

    private Type ParseTypeRef(string text, XElement ctx)
    {
        var t = text.Trim();
        if (MarkupExtensionText.IsMarkup(t))
        {
            var ext = MarkupExtensionText.Parse(t);
            t = ext.Positional[0];
        }

        return _m.ResolveTypeName(t, ctx) ?? throw new GeneratorException("unknown type " + text);
    }

    private string StaticExpr(string member, XElement ctx, out Type? type)
    {
        var dot = member.LastIndexOf('.');
        var ownerName = member[..dot];
        var name = member[(dot + 1)..];
        var owner = _m.ResolveTypeName(ownerName, ctx) ?? throw new GeneratorException("unknown type of x:Static " + member);
        type = _m.StaticMemberType(owner, name);
        if (type is null)
        {
            throw new GeneratorException("unknown static member " + member);
        }

        return $"{_m.CsName(owner)}.{name}";
    }
}

/// <summary>An error of the generator that names the XAML the generator could not translate.</summary>
internal sealed class GeneratorException(string message) : Exception(message);
