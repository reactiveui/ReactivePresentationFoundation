using System.Globalization;
using System.Reflection;
using System.Runtime.Versioning;
using System.Xml.Linq;

namespace RPF.Designer.Host;

/// <summary>A property the property editor can offer. <c>K</c> is the editor kind: string, bool, number, enum, brush, thickness.</summary>
public sealed record PropInfo(string N, string K, string C, string[]? E = null);

/// <summary>What this host can do on the current operating system; sent once in the ready message.</summary>
public sealed record Capabilities(string Platform, string[] Supported);

/// <summary>Reflection-based discovery of supported element types and editable properties, filtered for the current OS.</summary>
public static class Metadata
{
    private const string PresentationNs = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static readonly string[] CategoryOrder = ["Common", "Text", "Brush", "Layout", "Other"];

    private static readonly HashSet<string> Layout = new(StringComparer.Ordinal)
    {
        "Width", "Height", "MinWidth", "MinHeight", "MaxWidth", "MaxHeight", "Margin", "Padding", "HorizontalAlignment", "VerticalAlignment",
        "HorizontalContentAlignment", "VerticalContentAlignment", "Visibility", "ClipToBounds", "FlowDirection", "Orientation", "Stretch",
    };

    private static readonly HashSet<string> Brush = new(StringComparer.Ordinal)
    {
        "Background", "Foreground", "BorderBrush", "BorderThickness", "Fill", "Stroke", "StrokeThickness", "Opacity", "CornerRadius",
    };

    private static readonly HashSet<string> Common = new(StringComparer.Ordinal)
    {
        "Name", "IsEnabled", "ToolTip", "Tag", "Content", "Header", "Text", "IsChecked", "Value", "Minimum", "Maximum", "Source", "GroupName", "IsReadOnly",
    };

    private static readonly HashSet<string> Excluded = new(StringComparer.Ordinal)
    {
        "DataContext", "Resources", "Template", "Style", "Parent", "Dispatcher", "DependencyObjectType", "ContextMenu", "InputScope", "Cursor", "Language",
        "CaretIndex", "SelectedText", "SelectionStart", "SelectionLength", "Triggers", "CommandBindings", "InputBindings", "LayoutTransform", "RenderTransform", "RenderTransformOrigin", "Effect", "OpacityMask", "Clip", "BindingGroup",
    };

    private static readonly HashSet<string> ObjectAsString = new(StringComparer.Ordinal) { "Content", "Header", "ToolTip", "Tag" };

    private static readonly string[] FontWeights = ["Normal", "Bold", "Light", "SemiBold", "ExtraBold", "Thin", "Black"];

    private static readonly string[] FontStyles = ["Normal", "Italic", "Oblique"];

    // Controls backed by RPF's native Rust libraries; they cannot render unless the host ships the library for this OS.
    private static readonly Dictionary<string, string> NativeBacked = new(StringComparer.Ordinal)
    {
        ["MediaElement"] = "rpf_media",
        ["WebBrowser"] = "rpf_servo",
        ["Viewport3D"] = "rpf_viewport",
    };

    private static readonly Lazy<Func<XElement, string?>> ResolveWithCompiler = new(CreateCompilerProbe);

    /// <summary>Gets the platform name used by the plugin: windows, linux or macos.</summary>
    public static string Platform => OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "macos" : "linux";

    /// <summary>Computes the element types the compiler accepts and that work on this OS.</summary>
    public static Capabilities GetCapabilities()
    {
        var names = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var assembly in new[] { typeof(System.Windows.UIElement).Assembly, typeof(System.Windows.FrameworkElement).Assembly }.Distinct())
        {
            Type[] types;
            try
            {
                types = assembly.GetExportedTypes();
            }
            catch (ReflectionTypeLoadException error)
            {
                types = [.. error.Types.Where(static t => t is not null)!];
            }

            foreach (var type in types)
            {
                if (!type.IsAbstract && typeof(System.Windows.UIElement).IsAssignableFrom(type) && type.GetConstructor(Type.EmptyTypes) is not null
                    && IsSupportedOnThisPlatform(type) && NativeLibraryAvailable(type.Name) && CompilerAccepts(type.Name))
                {
                    names.Add(type.Name);
                }
            }
        }

        return new Capabilities(Platform, [.. names]);
    }

    private static bool NativeLibraryAvailable(string typeName)
    {
        if (!NativeBacked.TryGetValue(typeName, out var library))
        {
            return true;
        }

        try
        {
            return Directory.EnumerateFiles(AppContext.BaseDirectory, "*" + library + "*", SearchOption.AllDirectories)
                .Any(static f => f.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".so", StringComparison.Ordinal) || f.EndsWith(".dylib", StringComparison.Ordinal));
        }
        catch (IOException)
        {
            return false;
        }
    }

    private static bool CompilerAccepts(string name)
    {
        try
        {
            return ResolveWithCompiler.Value(new XElement(XName.Get(name, PresentationNs))) is not null;
        }
        catch (Exception error) when (error is InvalidDataException or TargetInvocationException or ArgumentException)
        {
            return false;
        }
    }

    private static Func<XElement, string?> CreateCompilerProbe()
    {
        var type = Assembly.Load("RPF.Xaml.Compiler").GetType("RPF.Xaml.Compiler.XamlTypes", throwOnError: true)!;
        var method = type.GetMethod("Resolve", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static, [typeof(XElement)])!;
        return element =>
        {
            try
            {
                return method.Invoke(null, [element]) as string;
            }
            catch (TargetInvocationException)
            {
                return null;
            }
        };
    }

    /// <summary>Honours [SupportedOSPlatform]/[UnsupportedOSPlatform] and treats Win32 interop as Windows-only.</summary>
    public static bool IsSupportedOnThisPlatform(MemberInfo member)
    {
        if (!OperatingSystem.IsWindows() && member is Type { Namespace: { } ns } && ns.StartsWith("System.Windows.Interop", StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var attribute in member.GetCustomAttributes(inherit: false))
        {
            switch (attribute)
            {
                case SupportedOSPlatformAttribute supported when !OperatingSystem.IsOSPlatform(PlatformName(supported.PlatformName)):
                case UnsupportedOSPlatformAttribute unsupported when OperatingSystem.IsOSPlatform(PlatformName(unsupported.PlatformName)):
                    return false;
            }
        }

        return true;
    }

    private static string PlatformName(string value)
    {
        var end = value.IndexOfAny(['0', '1', '2', '3', '4', '5', '6', '7', '8', '9']);
        return (end < 0 ? value : value[..end]).ToUpperInvariant();
    }

    /// <summary>Lists the editable properties of a runtime type.</summary>
    public static List<PropInfo> Describe(Type type)
    {
        var result = new List<PropInfo>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.GetIndexParameters().Length > 0 || property.GetSetMethod() is not { IsPublic: true }
                || Excluded.Contains(property.Name) || !seen.Add(property.Name) || !IsSupportedOnThisPlatform(property)
                || !IsSupportedOnThisPlatform(property.PropertyType))
            {
                continue;
            }

            if (Classify(property) is not var (kind, values))
            {
                continue;
            }

            result.Add(new PropInfo(property.Name, kind, CategoryOf(property.Name), values));
        }

        return [.. result.OrderBy(static p => Array.IndexOf(CategoryOrder, p.C)).ThenBy(static p => p.N, StringComparer.Ordinal)];
    }

    private static (string Kind, string[]? Values)? Classify(PropertyInfo property)
    {
        var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
        if (type == typeof(string) || (type == typeof(object) && ObjectAsString.Contains(property.Name)))
        {
            return ("string", null);
        }

        if (type == typeof(bool))
        {
            return ("bool", ["True", "False"]);
        }

        if (type.IsEnum)
        {
            return ("enum", Enum.GetNames(type));
        }

        if (type == typeof(double) || type == typeof(float) || type == typeof(int) || type == typeof(long) || type == typeof(decimal))
        {
            return ("number", null);
        }

        return type.Name switch
        {
            "Thickness" or "CornerRadius" => ("thickness", null),
            "FontWeight" => ("enum", FontWeights),
            "FontStyle" => ("enum", FontStyles),
            "FontFamily" => ("string", null),
            _ when typeof(System.Windows.Media.Brush).IsAssignableFrom(type) => ("brush", null),
            _ => null,
        };
    }

    private static string CategoryOf(string name) =>
        name.StartsWith("Font", StringComparison.Ordinal) || name.StartsWith("Text", StringComparison.Ordinal) ? "Text"
        : Brush.Contains(name) ? "Brush"
        : Layout.Contains(name) ? "Layout"
        : Common.Contains(name) ? "Common"
        : "Other";

    /// <summary>Reads the current runtime value of each property as XAML-style text.</summary>
    public static Dictionary<string, string> ReadValues(object target, List<PropInfo> properties)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var type = target.GetType();
        foreach (var info in properties)
        {
            try
            {
                if (type.GetProperty(info.N, BindingFlags.Public | BindingFlags.Instance)?.GetValue(target) is { } value && Format(value) is { } text)
                {
                    values[info.N] = text;
                }
            }
            catch (Exception error) when (error is TargetInvocationException or InvalidOperationException or NotSupportedException or PlatformNotSupportedException)
            {
            }
        }

        return values;
    }

    private static string? Format(object value) => value switch
    {
        string text => text,
        bool flag => flag ? "True" : "False",
        double number => double.IsNaN(number) ? "Auto" : double.IsInfinity(number) ? null : number.ToString("0.##", CultureInfo.InvariantCulture),
        float number => number.ToString("0.##", CultureInfo.InvariantCulture),
        System.Windows.Media.SolidColorBrush { Color: var c } => c.A == 255 ? $"#{c.R:X2}{c.G:X2}{c.B:X2}" : $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}",
        System.Windows.Media.Brush => null,
        Enum e => e.ToString(),
        System.Windows.Thickness t => $"{t.Left:0.##},{t.Top:0.##},{t.Right:0.##},{t.Bottom:0.##}".Replace(' ', ','),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.GetType().Name is "FontFamily" or "FontWeight" or "FontStyle" ? value.ToString() : null,
    };
}
