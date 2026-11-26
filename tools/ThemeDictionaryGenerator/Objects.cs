using System.Globalization;
using System.Reflection;
using System.Xml;
using System.Xml.Linq;

namespace ThemeDictionaryGenerator;

internal readonly record struct ObjResult(string Var, Type Type);

internal sealed partial class Generator
{
    /// <summary>Emits the statements that create the object of an element and returns its variable.</summary>
    private ObjResult Obj(XElement e, Scope sc, MethodW w, bool topLevel = false, bool freeze = true)
    {
        var type = _m.ResolveElement(e.Name) ?? throw Fail(e, "unknown element " + e.Name);
        if (!topLevel && w.Statements >= MethodLimit && Size(e) >= SpillSize)
        {
            var sub = NewMethod(_m.CsName(type), "Creates a part of a larger object", e);
            var inner = ObjCore(e, sc, sub, type, freeze);
            sub.Add($"return {inner.Var};");
            sub.ReturnType = _m.CsName(inner.Type);
            w.Call(sub);
            var spilled = w.NewVar(VarPrefix(inner.Type));
            w.Add($"var {spilled} = {sub.Name}();");
            return new ObjResult(spilled, inner.Type);
        }

        return ObjCore(e, sc, w, type, freeze);
    }

    private ObjResult ObjCore(XElement e, Scope sc, MethodW w, Type type, bool freeze)
    {
        try
        {
            return type.FullName switch
            {
                "System.Windows.Style" => StyleObj(e, sc, w),
                "System.Windows.Setter" => SimpleVar(w, type, SetterExpr(e, sc, w)),
                "System.Windows.Trigger" or "System.Windows.MultiTrigger" or "System.Windows.DataTrigger" or "System.Windows.MultiDataTrigger" => TriggerObj(e, sc, w, type),
                "System.Windows.Controls.ControlTemplate" or "System.Windows.DataTemplate" or "System.Windows.Controls.ItemsPanelTemplate" => TemplateObj(e, sc, w, type),
                "System.Windows.Data.Binding" => SimpleVar(w, type, BindingFromElement(e, sc, w, out _)),
                _ => IsTextElement(e, type) ? SimpleVar(w, type, Literal(e.Value.Trim(), type, e)) : GenericObj(e, sc, w, type, freeze),
            };
        }
        catch (GeneratorException ex) when (!ex.Message.StartsWith("line ", StringComparison.Ordinal))
        {
            throw Fail(e, ex.Message);
        }
    }

    /// <summary>Gets whether a resource is a literal such as a number or a text, which is written where it is used.</summary>
    private bool IsLiteralResource(XElement e, Type type) => IsTextElement(e, type) && !MarkupExtensionText.IsMarkup(e.Value.Trim());

    private bool IsTextElement(XElement e, Type type) =>
        !e.Elements().Any() && e.Value.Trim().Length > 0 && e.Attributes().All(static a => a.IsNamespaceDeclaration || a.Name.NamespaceName == XamlNs)
        && (type.IsEnum || type.IsValueType || SupportParser(type) is not null || string.Equals(type.FullName, "System.String", StringComparison.Ordinal));

    private static ObjResult SimpleVar(MethodW w, Type type, string expr)
    {
        var v = w.NewVar(VarPrefix(type));
        w.Add($"var {v} = {expr};");
        return new ObjResult(v, type);
    }

    private static string VarPrefix(Type type)
    {
        var name = type.Name;
        var tick = name.IndexOf('`');
        if (tick >= 0)
        {
            name = name[..tick];
        }

        return char.ToLowerInvariant(name[0]) + name[1..];
    }

    // ------------------------------------------------------------------ styles and setters

    private ObjResult StyleObj(XElement e, Scope sc, MethodW w)
    {
        var targetText = Attr(e, "TargetType");
        var target = targetText is null ? null : ParseTypeRef(targetText, e);
        var basedOnText = Attr(e, "BasedOn");
        var styleType = _m.FindType("System.Windows", "Style")!;
        var v = w.NewVar("style");
        var ctor = target is null ? $"new Style()" : $"new Style(typeof({_m.CsName(target)}))";
        if (basedOnText is not null)
        {
            var based = Value(basedOnText, styleType, sc, w, e);
            if (!string.Equals(based.Expr, "null", StringComparison.Ordinal))
            {
                ctor = target is null ? $"new Style {{ BasedOn = {based.Expr} }}" : $"new Style(typeof({_m.CsName(target)}), {based.Expr})";
            }
        }

        w.Add($"var {v} = {ctor};");
        _ = _m.CsName(styleType);
        var scope = sc.Child();
        scope.SelfType = target;
        foreach (var resources in e.Elements().Where(static c => string.Equals(c.Name.LocalName, "Style.Resources", StringComparison.Ordinal)))
        {
            RegisterLocals(resources, scope);
        }

        foreach (var child in e.Elements())
        {
            var name = child.Name.LocalName;
            if (string.Equals(name, "Style.Triggers", StringComparison.Ordinal))
            {
                foreach (var trigger in child.Elements())
                {
                    w = MaybeContinue(w, v, styleType, trigger);
                    AddTrigger(v, trigger, scope, w, hoistToStyle: true);
                }
            }
            else if (string.Equals(name, "Style.Resources", StringComparison.Ordinal))
            {
                AddResources(v + ".Resources", child, scope, w);
            }
            else if (string.Equals(name, "Style.Setters", StringComparison.Ordinal))
            {
                foreach (var setter in child.Elements())
                {
                    w = MaybeContinue(w, v, styleType, setter);
                    w.Add($"{v}.Setters.Add({SetterExpr(setter, scope, w)});");
                }
            }
            else if (string.Equals(name, "Setter", StringComparison.Ordinal))
            {
                w = MaybeContinue(w, v, styleType, child);
                w.Add($"{v}.Setters.Add({SetterExpr(child, scope, w)});");
            }
            else
            {
                throw Fail(child, "unsupported child of a style");
            }
        }

        return new ObjResult(v, styleType);
    }

    private void AddResources(string dictionaryExpr, XElement container, Scope sc, MethodW w)
    {
        foreach (var (key, call) in ResourceEntries(container, sc, w))
        {
            w.Add($"{dictionaryExpr}.Add({key}, {call});");
        }
    }

    private void RegisterLocals(XElement container, Scope sc)
    {
        foreach (var entry in container.Elements())
        {
            var type = _m.ResolveElement(entry.Name) ?? throw Fail(entry, "unknown resource type");
            _ = sc.Locals.TryAdd(KeyOf(entry) ?? RawImplicitKey(entry), new LocalResource(entry, sc, type, KeyOf(entry) ?? RawImplicitKey(entry)));
        }
    }

    private MethodW EnsureLocal(LocalResource local)
    {
        if (local.Method is not null)
        {
            return local.Method;
        }

        var method = NewMethod(_m.CsName(local.Type), "Creates a resource of a local dictionary", local.Element);
        local.Method = method;
        var inner = local.Scope.Child();
        inner.Locals[local.Key] = new LocalResource(local.Element, local.Scope, local.Type, local.Key) { Hidden = true };
        var result = Obj(local.Element, inner, method, true);
        method.Add($"return {result.Var};");
        method.ReturnType = _m.CsName(result.Type);
        return method;
    }

    private List<(string Key, string Call)> ResourceEntries(XElement container, Scope sc, MethodW w)
    {
        RegisterLocals(container, sc);
        var entries = new List<(string Key, string Call)>();
        foreach (var entry in container.Elements())
        {
            var local = sc.Locals[KeyOf(entry) ?? RawImplicitKey(entry)];
            if (IsLiteralResource(local.Element, local.Type))
            {
                entries.Add((ResourceKey(entry, sc, w), Literal(local.Element.Value.Trim(), local.Type, local.Element)));
                continue;
            }

            var method = EnsureLocal(local);
            w.Call(method);
            entries.Add((ResourceKey(entry, sc, w), $"{method.Name}()"));
        }

        return entries;
    }

    private string RawImplicitKey(XElement entry)
    {
        var target = Attr(entry, "TargetType");
        return target is null ? "{implicit}" : "{x:Type " + target + "}";
    }

    private string SetterExpr(XElement e, Scope sc, MethodW w)
    {
        var propertyName = Attr(e, "Property") ?? throw Fail(e, "a setter without a property");
        var targetName = Attr(e, "TargetName");
        Type? scopeType = sc.SelfType;
        if (targetName is not null)
        {
            scopeType = sc.Names.TryGetValue(targetName, out var named) ? named : throw Fail(e, "unknown target name " + targetName);
        }

        var prop = _m.FindProperty(scopeType, propertyName, e) ?? throw Fail(e, $"unknown property {propertyName} of {scopeType?.Name}");
        if (!prop.HasDp)
        {
            throw Fail(e, $"property {propertyName} has no dependency property");
        }

        var valueAttr = Attr(e, "Value");
        Val value;
        if (valueAttr is not null)
        {
            value = Value(valueAttr, prop.ValueType, sc, w, e);
        }
        else
        {
            value = PropertyElementValue(e, "Setter.Value", prop.ValueType, sc, w) ?? throw Fail(e, "a setter without a value");
        }

        var expr = SetterValue(value);
        var setterType = _m.CsName(_m.FindType("System.Windows", "Setter")!);
        return targetName is null
            ? $"new {setterType}({prop.Dp(_m)}, {expr})"
            : $"new {setterType}({prop.Dp(_m)}, {expr}, {_i.Str(targetName)})";
    }

    private string SetterValue(Val value) => value.Kind switch
    {
        VKind.Dynamic => $"new {_m.CsName(_m.FindType("System.Windows", "DynamicResourceExtension")!)}({value.Expr})",
        _ => value.Expr,
    };

    /// <summary>Gets the value of a property element such as Setter.Value with an element as its content.</summary>
    private Val? PropertyElementValue(XElement owner, string elementName, Type target, Scope sc, MethodW w)
    {
        var holder = owner.Elements().FirstOrDefault(c => string.Equals(c.Name.LocalName, elementName, StringComparison.Ordinal));
        if (holder is null)
        {
            return null;
        }

        var content = holder.Elements().FirstOrDefault();
        if (content is null)
        {
            var text = holder.Value.Trim();
            return text.Length == 0 ? null : Value(text, target, sc, w, holder);
        }

        var contentType = _m.ResolveElement(content.Name);
        if (contentType is not null && DynamicBrushReference(content, contentType) is { } reference)
        {
            return reference;
        }

        return ElementValue(content, target, sc, w);
    }

    /// <summary>
    /// Gets the value of a setter that is a solid color brush whose color is a dynamic resource: a setter cannot hold a brush that refers to a resource, so the setter refers to the brush
    /// of the same name (the color X has the brush XBrush in the color dictionaries); a brush with an opacity of 0 is a transparent brush.
    /// </summary>
    private Val? DynamicBrushReference(XElement content, Type type)
    {
        if (!string.Equals(type.FullName, "System.Windows.Media.SolidColorBrush", StringComparison.Ordinal) || content.HasElements)
        {
            return null;
        }

        var color = Attr(content, "Color");
        if (color is null || !color.StartsWith("{DynamicResource ", StringComparison.Ordinal) || color.Contains("x:Static", StringComparison.Ordinal))
        {
            return null;
        }

        var opacity = Attr(content, "Opacity");
        if (opacity is not null && double.Parse(opacity, CultureInfo.InvariantCulture) == 0)
        {
            return new Val(_m.CsName(_m.FindType("System.Windows.Media", "Brushes")!) + ".Transparent", VKind.Plain, type);
        }

        return opacity is null ? new Val(KeyExpr(color["{DynamicResource ".Length..^1].Trim() + "Brush", content), VKind.Dynamic, type) : null;
    }

    // ------------------------------------------------------------------ triggers

    private ObjResult TriggerObj(XElement e, Scope sc, MethodW w, Type type)
    {
        var expr = TriggerVar(e, sc, w, out var triggerType, out _);
        return new ObjResult(expr ?? throw Fail(e, "a constant trigger"), triggerType ?? type);
    }

    private void AddTrigger(string owner, XElement trigger, Scope sc, MethodW w, bool hoistToStyle)
    {
        var variable = TriggerVar(trigger, sc, w, out _, out var hoisted);
        if (hoisted is not null)
        {
            if (!hoistToStyle)
            {
                throw Fail(trigger, "a constant trigger in a template");
            }

            foreach (var setter in hoisted)
            {
                w.Add($"{owner}.Setters.Add({setter});");
            }

            return;
        }

        if (variable is not null)
        {
            w.Add($"{owner}.Triggers.Add({variable});");
        }
    }

    private string? TriggerVar(XElement e, Scope sc, MethodW w, out Type? type, out List<string>? hoisted)
    {
        type = _m.ResolveElement(e.Name);
        hoisted = null;
        switch (type!.Name)
        {
            case "Trigger":
                return PropertyTrigger(e, sc, w, type);
            case "MultiTrigger":
                return MultiTriggerVar(e, sc, w, type, data: false, out hoisted);
            case "DataTrigger":
                return DataTriggerVar(e, sc, w, type, out hoisted);
            case "MultiDataTrigger":
                return MultiTriggerVar(e, sc, w, type, data: true, out hoisted);
            default:
                throw Fail(e, "unsupported trigger " + e.Name);
        }
    }

    private string? PropertyTrigger(XElement e, Scope sc, MethodW w, Type type)
    {
        var sourceName = Attr(e, "SourceName");
        var scopeType = sourceName is not null && sc.Names.TryGetValue(sourceName, out var named) ? named : sc.SelfType;
        var propertyName = Attr(e, "Property") ?? throw Fail(e, "a trigger without a property");
        var prop = _m.FindProperty(scopeType, propertyName, e) ?? throw Fail(e, $"unknown trigger property {propertyName} of {scopeType?.Name}");
        if (!prop.HasDp)
        {
            Warnings.Add($"line {(e as IXmlLineInfo)?.LineNumber}: the trigger on {propertyName} is left out, because {prop.Owner.Name}.{propertyName} is no dependency property of RPF");
            return null;
        }

        var valueText = Attr(e, "Value") ?? throw Fail(e, "a trigger without a value");
        var value = Value(valueText, prop.ValueType, sc, w, e);
        var v = w.NewVar("trigger");
        var init = $"Property = {prop.Dp(_m)}, Value = {SetterValue(value)}";
        if (sourceName is not null)
        {
            init += $", SourceName = {_i.Str(sourceName)}";
        }

        w.Add($"var {v} = new {_m.CsName(type)} {{ {init} }};");
        AddTriggerSetters(v, e, sc, w);
        return v;
    }

    private void AddTriggerSetters(string v, XElement e, Scope sc, MethodW w)
    {
        var triggerType = _m.ResolveElement(e.Name)!;
        foreach (var child in e.Elements())
        {
            var name = child.Name.LocalName;
            if (string.Equals(name, "Setter", StringComparison.Ordinal))
            {
                w = MaybeContinue(w, v, triggerType, child);
                w.Add($"{v}.Setters.Add({SetterExpr(child, sc, w)});");
            }
            else if (name.EndsWith(".Conditions", StringComparison.Ordinal) || name.EndsWith(".Binding", StringComparison.Ordinal))
            {
                continue;
            }
            else if (name.EndsWith(".EnterActions", StringComparison.Ordinal) || name.EndsWith(".ExitActions", StringComparison.Ordinal))
            {
                var collection = name.EndsWith(".EnterActions", StringComparison.Ordinal) ? "EnterActions" : "ExitActions";
                foreach (var action in child.Elements())
                {
                    w = MaybeContinue(w, v, triggerType, action);
                    var created = Obj(action, sc, w);
                    w.Add($"{v}.{collection}.Add({created.Var});");
                }
            }
            else
            {
                throw Fail(child, "unsupported child of a trigger");
            }
        }
    }

    private string? DataTriggerVar(XElement e, Scope sc, MethodW w, Type type, out List<string>? hoisted)
    {
        hoisted = null;
        var bindingText = Attr(e, "Binding");
        string bindingExpr;
        Type? inferred = null;
        if (bindingText is not null)
        {
            if (TryConstantCondition(bindingText, Attr(e, "Value"), out var holds))
            {
                if (!holds)
                {
                    return null;
                }

                hoisted = [];
                foreach (var setter in e.Elements().Where(c => string.Equals(c.Name.LocalName, "Setter", StringComparison.Ordinal)))
                {
                    hoisted.Add(SetterExpr(setter, sc, w));
                }

                return null;
            }

            var val = Value(bindingText, _m.CoreType("System.Object")!, sc, w, e);
            bindingExpr = val.Expr;
            inferred = val.Type;
        }
        else
        {
            var holder = e.Elements().FirstOrDefault(c => string.Equals(c.Name.LocalName, "DataTrigger.Binding", StringComparison.Ordinal)) ?? throw Fail(e, "a data trigger without a binding");
            var element = holder.Elements().First();
            bindingExpr = BindingFromElement(element, sc, w, out inferred);
        }

        var valueText = Attr(e, "Value") ?? throw Fail(e, "a data trigger without a value");
        var valueExpr = ConditionValue(valueText, inferred, e, sc, w);
        var v = w.NewVar("dataTrigger");
        w.Add($"var {v} = new {_m.CsName(type)} {{ Binding = {bindingExpr}, Value = {valueExpr} }};");
        AddTriggerSetters(v, e, sc, w);
        return v;
    }

    private string ConditionValue(string valueText, Type? inferred, XElement e, Scope sc, MethodW w)
    {
        if (inferred is not null)
        {
            return SetterValue(Value(valueText, inferred, sc, w, e));
        }

        return SetterValue(Value(valueText, _m.CoreType("System.Object")!, sc, w, e));
    }

    private bool TryConstantCondition(string bindingText, string? valueText, out bool holds)
    {
        holds = false;
        if (!MarkupExtensionText.IsMarkup(bindingText))
        {
            return false;
        }

        var ext = MarkupExtensionText.Parse(bindingText);
        var path = ext.Get("Path", 0);
        if (path is null || !path.StartsWith('(') || !path.EndsWith(')'))
        {
            return false;
        }

        var inner = path[1..^1];
        var colon = inner.IndexOf(':');
        var name = colon >= 0 ? inner[(colon + 1)..] : inner;
        if (!ConstantSwitches.TryGetValue(name, out var switchValue))
        {
            return false;
        }

        holds = bool.Parse(valueText ?? "true") == switchValue;
        return true;
    }

    private string? MultiTriggerVar(XElement e, Scope sc, MethodW w, Type type, bool data, out List<string>? hoisted)
    {
        hoisted = null;
        var holder = e.Elements().First(c => c.Name.LocalName.EndsWith(".Conditions", StringComparison.Ordinal));
        var conditions = new List<string>();
        foreach (var condition in holder.Elements())
        {
            if (data && TryConstantCondition(Attr(condition, "Binding") ?? string.Empty, Attr(condition, "Value"), out var holds))
            {
                if (!holds)
                {
                    return null;
                }

                continue;
            }

            var expression = ConditionExpr(condition, sc, w, data);
            if (expression is null)
            {
                return null;
            }

            conditions.Add(expression);
        }

        if (conditions.Count == 0)
        {
            hoisted = [];
            foreach (var setter in e.Elements().Where(c => string.Equals(c.Name.LocalName, "Setter", StringComparison.Ordinal)))
            {
                hoisted.Add(SetterExpr(setter, sc, w));
            }

            return null;
        }

        var v = w.NewVar(data ? "multiDataTrigger" : "multiTrigger");
        w.Add($"var {v} = new {_m.CsName(type)}();");
        foreach (var condition in conditions)
        {
            w.Add($"{v}.Conditions.Add({condition});");
        }

        AddTriggerSetters(v, e, sc, w);
        return v;
    }

    private string? ConditionExpr(XElement c, Scope sc, MethodW w, bool data)
    {
        var conditionType = _m.CsName(_m.FindType("System.Windows", "Condition")!);
        var valueText = Attr(c, "Value") ?? throw Fail(c, "a condition without a value");
        if (data)
        {
            var bindingText = Attr(c, "Binding") ?? throw Fail(c, "a data condition without a binding");
            var val = Value(bindingText, _m.CoreType("System.Object")!, sc, w, c);
            return $"new {conditionType} {{ Binding = {val.Expr}, Value = {ConditionValue(valueText, val.Type, c, sc, w)} }}";
        }

        var sourceName = Attr(c, "SourceName");
        var scopeType = sourceName is not null && sc.Names.TryGetValue(sourceName, out var named) ? named : sc.SelfType;
        var propertyName = Attr(c, "Property") ?? throw Fail(c, "a condition without a property");
        var prop = _m.FindProperty(scopeType, propertyName, c) ?? throw Fail(c, $"unknown condition property {propertyName} of {scopeType?.Name}");
        if (!prop.HasDp)
        {
            Warnings.Add($"line {(c as IXmlLineInfo)?.LineNumber}: the trigger with a condition on {propertyName} is left out, because {prop.Owner.Name}.{propertyName} is no dependency property of RPF");
            return null;
        }

        var value = Value(valueText, prop.ValueType, sc, w, c);
        var init = $"Property = {prop.Dp(_m)}, Value = {SetterValue(value)}";
        if (sourceName is not null)
        {
            init += $", SourceName = {_i.Str(sourceName)}";
        }

        return $"new {conditionType} {{ {init} }}";
    }

    // ------------------------------------------------------------------ bindings

    private string BindingFromElement(XElement e, Scope sc, MethodW w, out Type? inferred)
    {
        var ext = new MarkupExtensionText { Name = e.Name.LocalName };
        foreach (var attribute in e.Attributes().Where(a => !a.IsNamespaceDeclaration))
        {
            ext.Named[attribute.Name.LocalName] = attribute.Value;
        }

        foreach (var child in e.Elements())
        {
            var name = child.Name.LocalName;
            var dot = name.IndexOf('.', StringComparison.Ordinal);
            if (dot < 0)
            {
                throw Fail(child, "unsupported child of a binding");
            }

            var property = name[(dot + 1)..];
            ext.Named[property] = ElementAsMarkup(child.Elements().First());
        }

        if (string.Equals(e.Name.LocalName, "MultiBinding", StringComparison.Ordinal))
        {
            throw Fail(e, "MultiBinding is built by the generic path");
        }

        return BindingExpr(ext, sc, e, w, out inferred);
    }

    private static string ElementAsMarkup(XElement e)
    {
        var parts = e.Attributes().Where(a => !a.IsNamespaceDeclaration).Select(a => $"{a.Name.LocalName}={a.Value}");
        return "{" + e.Name.LocalName + " " + string.Join(", ", parts) + "}";
    }

    private string BindingExpr(MarkupExtensionText ext, Scope sc, XElement ctx, MethodW w, out Type? inferred)
    {
        inferred = null;
        var path = ext.Get("Path", 0);
        if (path is not null && string.Equals(path, "(SystemParameters.HighContrast)", StringComparison.Ordinal))
        {
            inferred = _m.CoreType("System.Boolean");
            return $"{Support}.HighContrastBinding()";
        }

        // The XAML binds to the value that SystemParameters.HighContrast has when the dictionary is loaded. The proxy of the framework follows
        // the setting, as the hand-written Aero2 dictionary does.
        if (path is null && string.Equals(ext.Get("Source")?.Replace(" ", string.Empty, StringComparison.Ordinal), "{x:StaticSystemParameters.HighContrast}", StringComparison.Ordinal))
        {
            inferred = _m.CoreType("System.Boolean");
            return $"{Support}.HighContrastBinding()";
        }

        if (path is not null && StaticSourceOf(path) is { } staticSource)
        {
            inferred = _m.CoreType("System.Boolean");
            return $"new {_m.CsName(_m.FindType("System.Windows.Data", "Binding")!)} {{ Source = {Support}.{staticSource}() }}";
        }

        var parts = new List<string>();
        Type? sourceType = null;
        var relative = ext.Get("RelativeSource");
        if (relative is not null)
        {
            parts.Add($"RelativeSource = {TargetTyped(RelativeSourceExpr(relative, sc, ctx, out sourceType))}");
        }

        var elementName = ext.Get("ElementName");
        if (elementName is not null)
        {
            parts.Add($"ElementName = {_i.Str(elementName)}");
            sc.Names.TryGetValue(elementName, out sourceType);
        }

        var source = ext.Get("Source");
        if (source is not null)
        {
            parts.Add($"Source = {Value(source, _m.CoreType("System.Object")!, sc, w, ctx).Expr}");
        }

        if (path is not null)
        {
            parts.Insert(0, $"Path = {TargetTyped(PathExpr(path, sourceType, ctx, out inferred))}");
        }

        AddBindingOption(ext, "Mode", parts, static (g, text, c) => g.EnumLiteral(g._m.FindType("System.Windows.Data", "BindingMode")!, text), ctx);
        AddBindingOption(ext, "UpdateSourceTrigger", parts, static (g, text, c) => g.EnumLiteral(g._m.FindType("System.Windows.Data", "UpdateSourceTrigger")!, text), ctx);
        AddBindingOption(ext, "StringFormat", parts, static (g, text, c) => g._i.Str(text), ctx);
        _bindingMethod = w;
        AddBindingOption(ext, "ConverterParameter", parts, static (g, text, c) => g.ConverterParameter(text, c), ctx);
        AddBindingOption(ext, "FallbackValue", parts, static (g, text, c) => g.ConverterParameter(text, c), ctx);
        AddBindingOption(ext, "TargetNullValue", parts, static (g, text, c) => g.ConverterParameter(text, c), ctx);
        _bindingMethod = null;
        var converter = ext.Get("Converter");
        if (converter is not null)
        {
            var val = Value(converter, _m.FindType("System.Windows.Data", "IValueConverter")!, sc, w, ctx);
            parts.Add($"Converter = {val.Expr}");
            inferred = null;
        }

        var bindingType = _m.CsName(_m.FindType("System.Windows.Data", "Binding")!);
        return parts.Count == 0 ? $"new {bindingType}()" : $"new {bindingType} {{ {string.Join(", ", parts)} }}";
    }

    /// <summary>Gets the name of the support method that reads a static value that the XAML binds to, such as (standard:Utility.IsOSWindows11OrNewer).</summary>
    private static string? StaticSourceOf(string path)
    {
        if (!path.StartsWith('(') || !path.EndsWith(')'))
        {
            return null;
        }

        var inner = path[1..^1];
        var colon = inner.IndexOf(':');
        return StaticSources.TryGetValue(colon >= 0 ? inner[(colon + 1)..] : inner, out var method) ? method : null;
    }

    /// <summary>Writes an object creation whose type the target of the assignment gives as a target-typed creation.</summary>
    private static string TargetTyped(string expression)
    {
        if (!expression.StartsWith("new ", StringComparison.Ordinal))
        {
            return expression;
        }

        var paren = expression.IndexOf('(', StringComparison.Ordinal);
        return paren < 0 ? expression : "new" + expression[paren..];
    }

    private void AddBindingOption(MarkupExtensionText ext, string name, List<string> parts, Func<Generator, string, XElement, string> convert, XElement ctx)
    {
        var text = ext.Get(name);
        if (text is not null)
        {
            parts.Add($"{name} = {convert(this, text, ctx)}");
        }
    }

    private MethodW? _bindingMethod;

    private string ConverterParameter(string text, XElement ctx)
    {
        if (MarkupExtensionText.IsMarkup(text))
        {
            var v = MarkupValue(text, _m.CoreType("System.Object")!, new Scope(), _bindingMethod ?? new MethodW("x", "void", "x"), ctx);
            return v.Expr;
        }

        return ObjectLiteral(text);
    }

    private string RelativeSourceExpr(string text, Scope sc, XElement ctx, out Type? sourceType)
    {
        sourceType = null;
        var relType = _m.CsName(_m.FindType("System.Windows.Data", "RelativeSource")!);
        if (MarkupExtensionText.IsMarkup(text) && MarkupExtensionText.Parse(text).Name == "x:Static")
        {
            var staticExpr = StaticExpr(MarkupExtensionText.Parse(text).Positional[0], ctx, out _);
            sourceType = staticExpr.EndsWith(".Self", StringComparison.Ordinal) ? sc.SelfType : sc.TemplateTarget;
            return staticExpr;
        }

        var ext = MarkupExtensionText.Parse(text);
        var mode = ext.Get("Mode", 0) ?? "FindAncestor";
        switch (mode)
        {
            case "Self":
                sourceType = sc.SelfType;
                return $"{relType}.Self";
            case "TemplatedParent":
                sourceType = sc.TemplateTarget;
                return $"{relType}.TemplatedParent";
            case "FindAncestor":
                {
                    var ancestor = ParseTypeRef(ext.Get("AncestorType") ?? throw new GeneratorException("FindAncestor without an ancestor type"), ctx);
                    sourceType = ancestor;
                    var level = ext.Get("AncestorLevel");
                    var mode2 = _m.CsName(_m.FindType("System.Windows.Data", "RelativeSourceMode")!);
                    return level is null
                        ? $"new {relType}({mode2}.FindAncestor) {{ AncestorType = typeof({_m.CsName(ancestor)}) }}"
                        : $"new {relType}({mode2}.FindAncestor) {{ AncestorType = typeof({_m.CsName(ancestor)}), AncestorLevel = {_i.Num(int.Parse(level, CultureInfo.InvariantCulture), "int")} }}";
                }

            default:
                throw new GeneratorException("unsupported relative source " + text);
        }
    }

    private string PathExpr(string path, Type? sourceType, XElement ctx, out Type? inferred)
    {
        inferred = null;
        var propertyPath = _m.CsName(_m.FindType("System.Windows", "PropertyPath")!);
        if (path.Contains('(', StringComparison.Ordinal))
        {
            return ParenthesizedPath(path, ctx, propertyPath, out inferred);
        }

        if (path.All(static c => char.IsLetterOrDigit(c) || c == '_') && sourceType is not null)
        {
            var prop = _m.FindProperty(sourceType, path, ctx);
            if (prop is not null && prop.HasDp)
            {
                inferred = prop.ValueType;
                return $"new {propertyPath}({prop.Dp(_m)})";
            }

            if (prop is not null)
            {
                inferred = prop.ValueType;
            }
        }

        return $"new {propertyPath}({_i.Str(path)})";
    }

    private string ParenthesizedPath(string path, XElement ctx, string propertyPath, out Type? inferred)
    {
        inferred = null;
        var template = new System.Text.StringBuilder();
        var dps = new List<string>();
        var i = 0;
        while (i < path.Length)
        {
            if (path[i] == '(')
            {
                var close = path.IndexOf(')', i);
                var inner = path[(i + 1)..close];
                var prop = _m.FindProperty(null, inner, ctx) ?? throw new GeneratorException("unknown property in path " + path);
                if (!prop.HasDp)
                {
                    throw new GeneratorException("path property without a dependency property " + path);
                }

                _ = template.Append('(').Append(dps.Count.ToString(CultureInfo.InvariantCulture)).Append(')');
                dps.Add(prop.Dp(_m));
                inferred = prop.ValueType;
                i = close + 1;
            }
            else
            {
                _ = template.Append(path[i]);
                i++;
            }
        }

        return $"new {propertyPath}({_i.Str(template.ToString())}, {string.Join(", ", dps)})";
    }

    // ------------------------------------------------------------------ generic objects

    private ObjResult GenericObj(XElement e, Scope sc, MethodW w, Type type, bool freeze)
    {
        var v = w.NewVar(VarPrefix(type));
        var initializers = new List<string>();
        var statements = new List<string>();
        var canFreeze = IsFreezable(type);
        var contentProperty = _m.ContentProperty(type);
        foreach (var attribute in e.Attributes())
        {
            if (attribute.IsNamespaceDeclaration || string.Equals(attribute.Name.LocalName, "Key", StringComparison.Ordinal) && attribute.Name.NamespaceName == XamlNs)
            {
                continue;
            }

            var attributeName = attribute.Name.LocalName;
            if (attribute.Name.NamespaceName == XamlNs && string.Equals(attributeName, "Name", StringComparison.Ordinal))
            {
                attributeName = "Name";
            }

            var prop = _m.FindProperty(type, attributeName == attribute.Name.LocalName ? attribute.Name : XName.Get(attributeName), e);
            if (prop is null)
            {
                if (attribute.Name.NamespaceName == XamlNs)
                {
                    continue;
                }

                throw Fail(e, $"unknown property {attributeName} of {type.Name}");
            }

            var val = string.Equals(prop.Name, "TargetProperty", StringComparison.Ordinal) && string.Equals(prop.ValueType.FullName, "System.Windows.PropertyPath", StringComparison.Ordinal)
                ? new Val(TargetPropertyExpr(e, attribute.Value, sc), VKind.Plain)
                : Value(attribute.Value, prop.ValueType, sc, w, e);
            if (val.Kind != VKind.Plain)
            {
                canFreeze = false;
            }

            AssignProperty(v, type, prop, val, initializers, statements);
        }

        var children = new List<string>();
        foreach (var child in e.Elements())
        {
            if (IsPropertyElement(child))
            {
                PropertyElementOfObject(v, type, child, sc, w, initializers, statements, ref canFreeze);
            }
            else if (IsTextLiteralElement(child))
            {
                throw Fail(child, "unexpected literal element");
            }
            else
            {
                ContentChild(v, type, contentProperty, child, sc, w, statements, initializers);
            }
        }

        var ctor = initializers.Count == 0 ? $"new {_m.CsName(type)}()" : $"new {_m.CsName(type)} {{ {string.Join(", ", initializers)} }}";
        w.Add($"var {v} = {ctor};");
        foreach (var s in statements)
        {
            w.Add(s);
        }

        if (freeze && canFreeze)
        {
            w.Add($"{Support}.Freeze({v});");
        }

        _ = children;
        return new ObjResult(v, type);
    }

    private string TargetPropertyExpr(XElement e, string text, Scope sc)
    {
        var targetName = Attr(e, "Storyboard.TargetName");
        Type? elementType = null;
        if (targetName is not null)
        {
            _ = sc.Names.TryGetValue(targetName, out elementType);
        }

        elementType ??= _m.FindPresentationType("FrameworkElement");
        return PathExpr(text.Trim(), elementType, e, out _);
    }

    private bool IsFreezable(Type type) =>
        _m.IsSubclassOf(type, "System.Windows.Freezable") && !_m.IsSubclassOf(type, "System.Windows.Media.Animation.Timeline") && !_m.IsSubclassOf(type, "System.Windows.Media.Animation.Storyboard");

    private static bool IsTextLiteralElement(XElement e) => false && e.Value.Length > 0;

    private void AssignProperty(string v, Type type, PropertyRef prop, Val val, List<string> initializers, List<string> statements)
    {
        if (val.Kind == VKind.Dynamic && !_m.IsSubclassOf(type, "System.Windows.FrameworkElement") && !_m.IsSubclassOf(type, "System.Windows.FrameworkContentElement"))
        {
            // A freezable takes the color the system has when the dictionary is built, when the key is a system color. Any other key stays a resource reference.
            if (!val.Expr.EndsWith("ColorKey", StringComparison.Ordinal))
            {
                statements.Add($"{Support}.SetResourceReference({v}, {prop.Dp(_m)}, {val.Expr});");
                return;
            }

            var snapshot = val.Expr[..^3];
            Warnings.Add($"{type.Name}.{prop.Name} takes the value of {snapshot} when the dictionary is built");
            AssignProperty(v, type, prop, new Val(snapshot, VKind.Plain, prop.ValueType), initializers, statements);
            return;
        }

        if (val.Kind == VKind.Dynamic)
        {
            statements.Add($"{v}.SetResourceReference({prop.Dp(_m)}, {val.Expr});");
            return;
        }

        if (val.Kind == VKind.Binding)
        {
            statements.Add($"{_m.CsName(_m.FindType("System.Windows.Data", "BindingOperations")!)}.SetBinding({v}, {prop.Dp(_m)}, {val.Expr});");
            return;
        }

        if (val.Kind == VKind.TemplateBinding)
        {
            throw new GeneratorException("a template binding on an object");
        }

        var clr = prop.Attached ? null : prop.Clr;
        if (clr is not null && clr.SetMethod is { IsPublic: true })
        {
            initializers.Add($"{prop.Name} = {val.Expr}");
        }
        else if (prop.HasDp)
        {
            statements.Add($"{v}.SetValue({prop.Dp(_m)}, {val.Expr});");
        }
        else
        {
            throw new GeneratorException($"cannot set property {prop.Name} of {type.Name}");
        }
    }

    private void ContentChild(string v, Type type, string? contentProperty, XElement child, Scope sc, MethodW w, List<string> statements, List<string> initializers)
    {
        if (contentProperty is null)
        {
            throw Fail(child, $"{type.Name} has no content property");
        }

        var prop = _m.FindOn(type, contentProperty, false) ?? throw Fail(child, "unknown content property " + contentProperty);
        AddToProperty(v, type, prop, [child], sc, w, statements, initializers);
    }

    private void AddToProperty(string v, Type type, PropertyRef prop, IEnumerable<XElement> items, Scope sc, MethodW w, List<string> statements, List<string> initializers)
    {
        if (_m.IsCollection(prop.ValueType))
        {
            var add = _m.FindAdd(prop.ValueType);
            var discard = add is not null && !string.Equals(add.ReturnType.FullName, "System.Void", StringComparison.Ordinal) ? "_ = " : string.Empty;
            foreach (var item in items)
            {
                foreach (var element in FlattenCollection(item))
                {
                    var val = ElementValue(element, ItemType(prop.ValueType), sc, w);
                    statements.Add($"{discard}{v}.{prop.Name}.Add({val.Expr});");
                }
            }

            return;
        }

        var first = items.First();
        var value = ElementValue(first, prop.ValueType, sc, w);
        if (prop.Clr is { SetMethod.IsPublic: true })
        {
            initializers.Add($"{prop.Name} = {value.Expr}");
        }
        else
        {
            statements.Add($"{v}.SetValue({prop.Dp(_m)}, {value.Expr});");
        }
    }

    private IEnumerable<XElement> FlattenCollection(XElement item)
    {
        var type = _m.ResolveElement(item.Name);
        if (type is not null && !IsPropertyElement(item) && _m.IsCollection(type) && !item.HasAttributes && ContentIsItems(type))
        {
            return item.Elements();
        }

        return [item];
    }

    private bool ContentIsItems(Type type) => _m.FindAdd(type) is not null;

    private Type ItemType(Type collection)
    {
        var add = _m.FindAdd(collection);
        return add is null ? _m.CoreType("System.Object")! : add.GetParameters()[0].ParameterType;
    }

    private void PropertyElementOfObject(string v, Type type, XElement child, Scope sc, MethodW w, List<string> initializers, List<string> statements, ref bool canFreeze)
    {
        var name = child.Name.LocalName;
        var dot = name.IndexOf('.', StringComparison.Ordinal);
        var ownerName = name[..dot];
        var propertyName = name[(dot + 1)..];
        var owner = _m.FindPresentationType(ownerName) ?? _m.ResolveElement(XName.Get(ownerName, child.Name.NamespaceName)) ?? throw Fail(child, "unknown owner " + ownerName);
        var attached = !_m.IsSubclassOf(type, owner.FullName!);
        var prop = _m.FindOn(owner, propertyName, attached) ?? throw Fail(child, $"unknown property {name}");
        if (attached)
        {
            var val = ElementValue(child.Elements().First(), prop.ValueType, sc, w);
            statements.Add($"{v}.SetValue({prop.Dp(_m)}, {val.Expr});");
            return;
        }

        if (_m.IsCollection(prop.ValueType) && prop.Clr is not null)
        {
            AddToProperty(v, type, prop, child.Elements(), sc, w, statements, initializers);
            return;
        }

        var item = child.Elements().FirstOrDefault();
        Val value;
        if (item is null)
        {
            value = Value(child.Value.Trim(), prop.ValueType, sc, w, child);
        }
        else
        {
            value = ElementValue(item, prop.ValueType, sc, w);
        }

        AssignProperty(v, type, prop, value, initializers, statements);
        _ = canFreeze;
    }
}
