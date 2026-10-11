using System.Globalization;
using System.Xml.Linq;

namespace ThemeDictionaryGenerator;

internal sealed partial class Generator
{
    private const string Support = "ThemeBuildSupport";

    /// <summary>The static values that a XAML binding reads, with the support method that returns each.</summary>
    private static readonly Dictionary<string, string> StaticSources = new(StringComparer.Ordinal)
    {
        ["Utility.IsOSWindows11OrNewer"] = "IsWindows11OrNewer",
        ["FrameworkAppContextSwitches.DisableFluentThemeWindowBackdrop"] = "DisableFluentThemeWindowBackdrop",
    };

    private static readonly Dictionary<string, bool> ConstantSwitches = new(StringComparer.Ordinal)
    {
        ["AccessibilitySwitches.UseNetFx47CompatibleAccessibilityFeatures"] = false,
        ["AccessibilitySwitches.UseNetFx471CompatibleAccessibilityFeatures"] = false,
        ["AccessibilitySwitches.UseNetFx472CompatibleAccessibilityFeatures"] = false,
        ["FrameworkAppContextSwitches.UseAdornerForTextboxSelectionRendering"] = true,
    };

    /// <summary>Converts the text of an attribute to the expression of a value of the target type.</summary>
    private Val Value(string text, Type target, Scope sc, MethodW w, XElement ctx)
    {
        if (MarkupExtensionText.IsMarkup(text))
        {
            return MarkupValue(text, target, sc, w, ctx);
        }

        if (text.StartsWith("{}", StringComparison.Ordinal))
        {
            text = text[2..];
        }

        return new Val(Literal(text, target, ctx), VKind.Plain, target);
    }

    private Val MarkupValue(string text, Type target, Scope sc, MethodW w, XElement ctx)
    {
        var ext = MarkupExtensionText.Parse(text);
        switch (ext.Name)
        {
            case "x:Null":
                return new Val("null", VKind.Plain);
            case "x:Type":
                return new Val($"typeof({_m.CsName(ParseTypeRef(ext.Positional[0], ctx))})", VKind.Plain);
            case "x:Static":
                {
                    var expr = StaticExpr(ext.Positional[0], ctx, out var type);
                    return new Val(expr, VKind.Plain, type);
                }

            case "StaticResource":
                return StaticResource(ext, target, sc, w, ctx);
            case "DynamicResource":
                return new Val(KeyExpr(ext.Get("ResourceKey", 0)!, ctx), VKind.Dynamic);
            case "TemplateBinding":
                return TemplateBindingValue(ext.Get("Property", 0)!, sc, ctx);
            case "Binding":
                return new Val(BindingExpr(ext, sc, ctx, w, out var inferred), VKind.Binding, inferred);
            case "ComponentResourceKey":
                return new Val(KeyExpr(text, ctx), VKind.Plain);
            case "RelativeSource":
                return new Val(RelativeSourceExpr(text, sc, ctx, out _), VKind.Plain);
            default:
                throw new GeneratorException("unsupported markup extension " + text);
        }
    }

    private Val StaticResource(MarkupExtensionText ext, Type target, Scope sc, MethodW w, XElement ctx)
    {
        var keyText = ext.Get("ResourceKey", 0)!;
        if (sc.TryLocal(keyText, out var local))
        {
            if (IsLiteralResource(local!.Element, local.Type))
            {
                return new Val(Literal(local.Element.Value.Trim(), local.Type, local.Element), VKind.Plain, local.Type);
            }

            var method = EnsureLocal(local!);
            w.Call(method);
            return new Val($"{method.Name}()", VKind.Plain, local!.Type);
        }

        var system = SystemValue(keyText, ctx);
        if (system is not null)
        {
            return system.Value;
        }

        w.UsesInstance = true;
        var key = KeyExpr(keyText, ctx);
        var cast = string.Equals(target.FullName, "System.Object", StringComparison.Ordinal) ? string.Empty : $"({_m.CsName(Unwrap(target))})";
        return new Val($"{cast}_resources[{key}]!", VKind.Plain, target);
    }

    /// <summary>Gets the value a static reference to a key of the system colors, parameters or fonts reads when the dictionary is built.</summary>
    private Val? SystemValue(string keyText, XElement ctx)
    {
        if (!MarkupExtensionText.IsMarkup(keyText))
        {
            return null;
        }

        var ext = MarkupExtensionText.Parse(keyText);
        if (!string.Equals(ext.Name, "x:Static", StringComparison.Ordinal))
        {
            return null;
        }

        var member = ext.Positional[0];
        var dot = member.LastIndexOf('.');
        var owner = _m.ResolveTypeName(member[..dot], ctx);
        var name = member[(dot + 1)..];
        if (owner is null || owner.FullName is not ("System.Windows.SystemColors" or "System.Windows.SystemParameters" or "System.Windows.SystemFonts") || !name.EndsWith("Key", StringComparison.Ordinal))
        {
            return null;
        }

        var valueName = name[..^3];
        var property = _m.FindStaticProperty(owner, valueName);
        return property is null ? null : new Val($"{_m.CsName(owner)}.{valueName}", VKind.Plain, property.PropertyType);
    }

    private Val TemplateBindingValue(string name, Scope sc, XElement ctx)
    {
        var prop = _m.FindProperty(sc.TemplateTarget, name, ctx) ?? throw new GeneratorException($"TemplateBinding {name} is not a property of {sc.TemplateTarget?.Name}");
        if (!prop.HasDp)
        {
            throw new GeneratorException($"TemplateBinding {name} has no dependency property");
        }

        return new Val($"new {_m.CsName(_m.FindType("System.Windows", "TemplateBindingExtension")!)}({prop.Dp(_m)})", VKind.TemplateBinding);
    }

    private static Type Unwrap(Type type) =>
        type.IsGenericType && string.Equals(type.GetGenericTypeDefinition().FullName, "System.Nullable`1", StringComparison.Ordinal) ? type.GetGenericArguments()[0] : type;

    private string Literal(string text, Type targetType, XElement ctx)
    {
        var target = Unwrap(targetType);
        var t = text.Trim();
        switch (target.FullName)
        {
            case "System.String":
                return _i.Str(text);
            case "System.Boolean":
                return bool.Parse(t) ? "true" : "false";
            case "System.Double":
                return DoubleLiteral(t, "double");
            case "System.Single":
                return DoubleLiteral(t, "float");
            case "System.Int32":
                return _i.Num(int.Parse(t, CultureInfo.InvariantCulture), "int");
            case "System.Int64":
                return _i.Num(long.Parse(t, CultureInfo.InvariantCulture), "long");
            case "System.Object":
                return ObjectLiteral(t);
            case "System.Type":
                return $"typeof({_m.CsName(_m.ResolveTypeName(t, ctx) ?? throw new GeneratorException("unknown type " + t))})";
            case "System.Uri":
                return $"new System.Uri({_i.Str(text)}, System.UriKind.RelativeOrAbsolute)";
            case "System.TimeSpan":
                return $"{Support}.TimeSpanOf({_i.Str(t)})";
            case "System.Char":
                return $"'\\u{((int)text[0]).ToString("x4", CultureInfo.InvariantCulture)}'";
            case "System.Windows.PropertyPath":
                return PathExpr(t, null, ctx, out _);
            case "System.Windows.Input.ICommand":
                return StaticExpr(t, ctx, out _);
            default:
                break;
        }

        if (target.IsEnum)
        {
            return EnumLiteral(target, t);
        }

        var support = SupportParser(target);
        if (support is not null)
        {
            return $"{Support}.{support}Of({_i.Str(t)})";
        }

        var named = NamedStatic(target, t);
        if (named is not null)
        {
            return named;
        }

        throw new GeneratorException($"no conversion of '{text}' to {target.FullName}");
    }

    private string? SupportParser(Type target) => target.FullName switch
    {
        "System.Windows.Thickness" => "Thickness",
        "System.Windows.CornerRadius" => "CornerRadius",
        "System.Windows.Point" => "Point",
        "System.Windows.Size" => "Size",
        "System.Windows.Vector" => "Vector",
        "System.Windows.Rect" => "Rect",
        "System.Windows.Media.Color" => "Color",
        "System.Windows.Media.Brush" or "System.Windows.Media.SolidColorBrush" => "Brush",
        "System.Windows.GridLength" => "GridLength",
        "System.Windows.Duration" => "Duration",
        "System.Windows.Media.Animation.KeyTime" => "KeyTime",
        "System.Windows.Media.Animation.KeySpline" => "KeySpline",
        "System.Windows.Media.Animation.RepeatBehavior" => "RepeatBehavior",
        "System.Windows.Media.Geometry" or "System.Windows.Media.StreamGeometry" or "System.Windows.Media.PathGeometry" => "Geometry",
        "System.Windows.Media.DoubleCollection" => "DoubleCollection",
        "System.Windows.Media.PointCollection" => "PointCollection",
        "System.Windows.Media.FontFamily" => "FontFamily",
        "System.Windows.Media.Matrix" => "Matrix",
        "System.Windows.Media.Transform" => "Transform",
        _ => null,
    };

    private string? NamedStatic(Type target, string name)
    {
        if (string.Equals(target.FullName, "System.Windows.TextDecorationCollection", StringComparison.Ordinal) && string.Equals(name, "None", StringComparison.Ordinal))
        {
            return "new TextDecorationCollection()";
        }

        var holder = target.FullName switch
        {
            "System.Windows.FontWeight" => "System.Windows.FontWeights",
            "System.Windows.FontStyle" => "System.Windows.FontStyles",
            "System.Windows.FontStretch" => "System.Windows.FontStretches",
            "System.Windows.Input.Cursor" => "System.Windows.Input.Cursors",
            "System.Windows.TextDecorationCollection" => "System.Windows.TextDecorations",
            _ => null,
        };
        if (holder is null)
        {
            return null;
        }

        var lastDot = holder.LastIndexOf('.');
        var type = _m.FindType(holder[..lastDot], holder[(lastDot + 1)..]);
        var property = type is null ? null : _m.FindStaticProperty(type, name);
        return property is null ? null : $"{_m.CsName(type!)}.{name}";
    }

    private string DoubleLiteral(string t, string kind)
    {
        if (string.Equals(t, "Auto", StringComparison.OrdinalIgnoreCase) || string.Equals(t, "NaN", StringComparison.OrdinalIgnoreCase))
        {
            return kind + ".NaN";
        }

        if (string.Equals(t, "Infinity", StringComparison.OrdinalIgnoreCase))
        {
            return kind + ".PositiveInfinity";
        }

        return _i.Num(double.Parse(t, CultureInfo.InvariantCulture), kind);
    }

    private string ObjectLiteral(string t)
    {
        if (string.Equals(t, "true", StringComparison.OrdinalIgnoreCase))
        {
            return "true";
        }

        if (string.Equals(t, "false", StringComparison.OrdinalIgnoreCase))
        {
            return "false";
        }

        return _i.Str(t);
    }

    private string EnumLiteral(Type target, string t)
    {
        var parts = t.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var names = new List<string>();
        foreach (var part in parts)
        {
            var field = target.GetFields().FirstOrDefault(f => f.IsStatic && string.Equals(f.Name, part, StringComparison.OrdinalIgnoreCase))
                ?? throw new GeneratorException($"{part} is not a member of {target.FullName}");
            names.Add($"{_m.CsName(target)}.{field.Name}");
        }

        return string.Join(" | ", names);
    }
}
