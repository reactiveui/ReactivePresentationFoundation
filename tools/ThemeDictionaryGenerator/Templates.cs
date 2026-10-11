using System.Globalization;
using System.Xml.Linq;

namespace ThemeDictionaryGenerator;

internal sealed partial class Generator
{
    private static readonly string[] TrackOrder = ["DecreaseRepeatButton", "IncreaseRepeatButton", "Thumb"];

    private bool IsTemplateType(Type? type) =>
        type is not null && (type.FullName is "System.Windows.Controls.ControlTemplate" or "System.Windows.DataTemplate" or "System.Windows.Controls.ItemsPanelTemplate");

    private bool IsVisualType(Type type) =>
        _m.IsSubclassOf(type, "System.Windows.FrameworkElement") || _m.IsSubclassOf(type, "System.Windows.FrameworkContentElement")
        || string.Equals(type.FullName, "System.Windows.Controls.ColumnDefinition", StringComparison.Ordinal)
        || string.Equals(type.FullName, "System.Windows.Controls.RowDefinition", StringComparison.Ordinal);

    private ObjResult TemplateObj(XElement e, Scope sc, MethodW w, Type type)
    {
        var scope = sc.Child();
        scope.Names = new Dictionary<string, Type>(StringComparer.Ordinal);
        scope.Animated = new HashSet<string>(StringComparer.Ordinal);
        var isControl = string.Equals(type.Name, "ControlTemplate", StringComparison.Ordinal);
        var targetText = Attr(e, isControl ? "TargetType" : "DataType");
        var target = targetText is null ? null : ParseTypeRef(targetText, e);
        scope.TemplateTarget = isControl ? target ?? _m.FindPresentationType("Control") : _m.FindPresentationType("ContentPresenter");
        scope.SelfType = isControl ? scope.TemplateTarget : null;
        var root = e.Elements().FirstOrDefault(static c => !IsPropertyElement(c)) ?? throw Fail(e, "a template without content");
        ScanTemplate(root, scope, true);
        foreach (var triggers in e.Elements().Where(static c => IsPropertyElement(c) && c.Name.LocalName.EndsWith(".Triggers", StringComparison.Ordinal)))
        {
            foreach (var trigger in triggers.Elements())
            {
                ScanTemplate(trigger, scope, false);
            }
        }

        foreach (var resources in e.Elements().Where(c => IsPropertyElement(c) && c.Name.LocalName.EndsWith(".Resources", StringComparison.Ordinal)))
        {
            RegisterLocals(resources, scope);
        }

        var v = w.NewVar(VarPrefix(type));
        var rootVar = Factory(root, scope, w);
        var typeName = _m.CsName(type);
        string ctor;
        if (isControl)
        {
            // The ControlTemplate of RPF takes the types derived from Control as its target type only, where WPF also allows Page.
            ctor = target is null || !_m.IsSubclassOf(target, "System.Windows.Controls.Control")
                ? $"new {typeName} {{ VisualTree = {rootVar} }}"
                : $"new {typeName}(typeof({_m.CsName(target)})) {{ VisualTree = {rootVar} }}";
        }
        else if (string.Equals(type.Name, "DataTemplate", StringComparison.Ordinal))
        {
            ctor = target is null ? $"new {typeName} {{ VisualTree = {rootVar} }}" : $"new {typeName} {{ DataType = typeof({_m.CsName(target)}), VisualTree = {rootVar} }}";
        }
        else
        {
            ctor = $"new {typeName} {{ VisualTree = {rootVar} }}";
        }

        w.Add($"var {v} = {ctor};");
        foreach (var child in e.Elements())
        {
            if (!IsPropertyElement(child))
            {
                continue;
            }

            var name = child.Name.LocalName;
            if (name.EndsWith(".Triggers", StringComparison.Ordinal))
            {
                foreach (var trigger in child.Elements())
                {
                    w = MaybeContinue(w, v, type, trigger);
                    AddTrigger(v, trigger, scope, w, hoistToStyle: false);
                }
            }
            else if (name.EndsWith(".Resources", StringComparison.Ordinal))
            {
                AddResources(v + ".Resources", child, scope, w);
            }
            else
            {
                throw Fail(child, "unsupported template property " + name);
            }
        }

        return new ObjResult(v, type);
    }

    private void ScanTemplate(XElement e, Scope scope, bool isRoot)
    {
        var type = _m.ResolveElement(e.Name);
        if (!isRoot && (IsTemplateType(type) || string.Equals(type?.FullName, "System.Windows.Style", StringComparison.Ordinal)))
        {
            return;
        }

        var name = NameOf(e);
        if (name is not null && type is not null)
        {
            scope.Names[name] = type;
        }

        var target = Attr(e, "Storyboard.TargetName") ?? e.Attribute(XName.Get("TargetName", e.Name.NamespaceName))?.Value;
        foreach (var attribute in e.Attributes())
        {
            if (string.Equals(attribute.Name.LocalName, "Storyboard.TargetProperty", StringComparison.Ordinal) && target is not null)
            {
                scope.Animated.Add(target + "|" + FirstSegment(attribute.Value));
            }
        }

        foreach (var child in e.Elements())
        {
            if (IsPropertyElement(child) && child.Name.LocalName.EndsWith(".Resources", StringComparison.Ordinal))
            {
                RegisterLocals(child, scope);
                continue;
            }

            ScanTemplate(child, scope, false);
        }
    }

    private static string FirstSegment(string path)
    {
        var t = path.Trim();
        if (t.StartsWith('('))
        {
            var close = t.IndexOf(')', StringComparison.Ordinal);
            t = t[1..close];
        }
        else
        {
            var stop = t.IndexOfAny(['.', '[']);
            return stop < 0 ? t : t[..stop];
        }

        var dot = t.LastIndexOf('.');
        return dot < 0 ? t : t[(dot + 1)..];
    }

    // ------------------------------------------------------------------ the visual tree

    private string Factory(XElement e, Scope sc, MethodW w)
    {
        var type = _m.ResolveElement(e.Name) ?? throw Fail(e, "unknown element " + e.Name);
        if (w.Statements >= MethodLimit && Size(e) >= 4)
        {
            var sub = NewMethod(_m.CsName(_m.FindType("System.Windows", "FrameworkElementFactory")!), "Creates a part of the visual tree of a template", e);
            var inner = FactoryCore(e, sc, sub, type);
            sub.Add($"return {inner};");
            w.Call(sub);
            var spilled = w.NewVar("part");
            w.Add($"var {spilled} = {sub.Name}();");
            return spilled;
        }

        return FactoryCore(e, sc, w, type);
    }

    private string FactoryCore(XElement e, Scope sc, MethodW w, Type type)
    {
        try
        {
            return FactoryBody(e, sc, w, type);
        }
        catch (GeneratorException ex) when (!ex.Message.StartsWith("line ", StringComparison.Ordinal))
        {
            throw Fail(e, ex.Message);
        }
    }

    private string FactoryBody(XElement e, Scope sc, MethodW w, Type type)
    {
        var name = NameOf(e);
        var v = w.NewVar(VarPrefix(type));
        var factoryType = _m.CsName(_m.FindType("System.Windows", "FrameworkElementFactory")!);
        _ = _factoryTypes.Add(type);
        w.Add(name is null
            ? $"var {v} = new {factoryType}(typeof({_m.CsName(type)}));"
            : $"var {v} = new {factoryType}(typeof({_m.CsName(type)}), {_i.Str(name)});");
        foreach (var attribute in e.Attributes())
        {
            if (attribute.IsNamespaceDeclaration || attribute.Name.NamespaceName == XamlNs)
            {
                continue;
            }

            if (string.Equals(attribute.Name.LocalName, "Name", StringComparison.Ordinal))
            {
                continue;
            }

            // The combo box of RPF opens and closes the popup of its template itself, after it put the items in the popup, so that the first layout
            // of the popup already shows them. The binding of IsOpen to IsDropDownOpen of the XAML is left out, as in the hand-written Aero2 dictionary.
            if (string.Equals(type.Name, "Popup", StringComparison.Ordinal) && string.Equals(name, "PART_Popup", StringComparison.Ordinal)
                && string.Equals(attribute.Name.LocalName, "IsOpen", StringComparison.Ordinal) && OpensItself(sc.TemplateTarget, attribute.Value))
            {
                continue;
            }

            var prop = _m.FindProperty(type, attribute.Name, e) ?? throw Fail(e, $"unknown property {attribute.Name.LocalName} of {type.Name}");
            w = MaybeContinue(w, v, _m.FindType("System.Windows", "FrameworkElementFactory")!, e);
            SetFactoryProperty(v, name, prop, attribute.Value, e, sc, w);
        }

        var track = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var child in e.Elements())
        {
            if (!string.Equals(type.Name, "Track", StringComparison.Ordinal))
            {
                w = MaybeContinue(w, v, _m.FindType("System.Windows", "FrameworkElementFactory")!, child);
            }

            if (IsPropertyElement(child))
            {
                FactoryPropertyElement(v, name, type, child, sc, w, track);
            }
            else
            {
                w.Add($"{v}.AppendChild({Factory(child, sc, w)});");
            }
        }

        foreach (var part in TrackOrder)
        {
            if (track.TryGetValue(part, out var factory))
            {
                w.Add($"{v}.AppendChild({factory});");
            }
        }

        return v;
    }

    /// <summary>Gets whether the combo box of a template opens and closes the popup of the template itself, so that the XAML binding of IsOpen is left out.</summary>
    private static bool OpensItself(Type? templateTarget, string binding) =>
        string.Equals(templateTarget?.Name, "ComboBox", StringComparison.Ordinal) && binding.Contains("IsDropDownOpen", StringComparison.Ordinal);

    private bool IsFresh(string? name, PropertyRef prop, Scope sc) =>
        name is not null && sc.Animated.Contains(name + "|" + prop.Name) && _m.IsSubclassOf(prop.ValueType, "System.Windows.Freezable");

    /// <summary>Gets whether a value is a reference that the template applies to each instance itself (a template binding, a resource reference or a binding).</summary>
    private static bool IsReferenceMarkup(string text) =>
        text.StartsWith("{TemplateBinding", StringComparison.Ordinal) || text.StartsWith("{DynamicResource", StringComparison.Ordinal) || text.StartsWith("{Binding", StringComparison.Ordinal);

    private void SetFactoryProperty(string v, string? name, PropertyRef prop, string text, XElement e, Scope sc, MethodW w)
    {
        if (!prop.HasDp)
        {
            throw Fail(e, $"property {prop.Name} has no dependency property");
        }

        if (IsFresh(name, prop, sc) && !IsReferenceMarkup(text))
        {
            var fresh = NewMethod("object", "Creates a value of a template that an animation changes", e);
            var val = Value(text, prop.ValueType, sc, fresh, e);
            fresh.Add($"return {Support}.Unfrozen({SetterValue(val)});");
            w.Call(fresh);
            w.Add($"{v}.SetValue({prop.Dp(_m)}, {Support}.Fresh({fresh.Name}));");
            return;
        }

        EmitFactoryValue(v, prop, Value(text, prop.ValueType, sc, w, e), w);
    }

    private void EmitFactoryValue(string v, PropertyRef prop, Val val, MethodW w)
    {
        switch (val.Kind)
        {
            case VKind.Dynamic:
                w.Add($"{v}.SetResourceReference({prop.Dp(_m)}, {val.Expr});");
                break;
            case VKind.Binding:
                w.Add($"{v}.SetBinding({prop.Dp(_m)}, {val.Expr});");
                break;
            default:
                w.Add($"{v}.SetValue({prop.Dp(_m)}, {val.Expr});");
                break;
        }
    }

    private void FactoryPropertyElement(string v, string? name, Type type, XElement child, Scope sc, MethodW w, Dictionary<string, string> track)
    {
        var elementName = child.Name.LocalName;
        var dot = elementName.IndexOf('.', StringComparison.Ordinal);
        var ownerName = elementName[..dot];
        var propertyName = elementName[(dot + 1)..];
        if (string.Equals(elementName, "VisualStateManager.VisualStateGroups", StringComparison.Ordinal))
        {
            VisualStateGroups(v, child, sc, w);
            return;
        }

        if (string.Equals(propertyName, "Resources", StringComparison.Ordinal))
        {
            return;
        }

        if (string.Equals(propertyName, "ColumnDefinitions", StringComparison.Ordinal) || string.Equals(propertyName, "RowDefinitions", StringComparison.Ordinal))
        {
            foreach (var definition in child.Elements())
            {
                w.Add($"{v}.AppendChild({Factory(definition, sc, w)});");
            }

            return;
        }

        var content = child.Elements().FirstOrDefault();
        var owner = _m.FindPresentationType(ownerName) ?? _m.ResolveNamespaceType(child.Name.NamespaceName, ownerName) ?? throw Fail(child, "unknown owner " + ownerName);
        var contentType = content is null ? null : _m.ResolveElement(content.Name);
        if (content is not null && contentType is not null && IsVisualType(contentType))
        {
            var factory = Factory(content, sc, w);
            if (string.Equals(type.Name, "Track", StringComparison.Ordinal))
            {
                track[propertyName] = factory;
            }
            else
            {
                w.Add($"{v}.AppendChild({factory});");
            }

            return;
        }

        var prop = _m.FindOn(owner, propertyName, !_m.IsSubclassOf(type, owner.FullName!)) ?? throw Fail(child, $"unknown property {elementName}");
        if (!prop.HasDp)
        {
            throw Fail(child, $"property {elementName} has no dependency property");
        }

        if (content is not null && (IsFresh(name, prop, sc) || HoldsResourceReference(content)))
        {
            var fresh = NewMethod("object", "Creates a value of a template that an animation changes or that refers to a resource", child);
            var val = ElementValue(content, prop.ValueType, sc, fresh, freeze: false);
            fresh.Add($"return {SetterValue(val)};");
            w.Call(fresh);
            w.Add($"{v}.SetValue({prop.Dp(_m)}, {Support}.Fresh({fresh.Name}));");
            return;
        }

        var value = content is null ? Value(child.Value.Trim(), prop.ValueType, sc, w, child) : ElementValue(content, prop.ValueType, sc, w);
        EmitFactoryValue(v, prop, value, w);
    }

    /// <summary>Gets whether a freezable of a template has a property that refers to a resource, so that each instance of the template needs its own object.</summary>
    private bool HoldsResourceReference(XElement content)
    {
        var type = _m.ResolveElement(content.Name);
        if (type is null || !IsFreezable(type) || SystemBrushKey(content, type) is not null)
        {
            return false;
        }

        foreach (var element in content.DescendantsAndSelf())
        {
            foreach (var attribute in element.Attributes())
            {
                if (attribute.Value.StartsWith("{DynamicResource", StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void VisualStateGroups(string v, XElement holder, Scope sc, MethodW w)
    {
        var method = NewMethod(_m.CsName(_m.FindType("System.Windows", "VisualStateGroup")!) + "[]", "Creates the visual state groups of an instance of a template", holder);
        var vars = new List<string>();
        foreach (var group in holder.Elements())
        {
            vars.Add(Obj(group, sc, method, freeze: false).Var);
        }

        method.Add($"return [{string.Join(", ", vars)}];");
        w.Call(method);
        w.Add($"{v}.SetValue({_m.CsName(_m.FindType("System.Windows", "VisualStateManager")!)}.VisualStateGroupsProperty, {Support}.Groups({method.Name}));");
    }

    /// <summary>
    /// Gets the key of the system brush for a solid color brush whose only value is a dynamic reference to a system color, which the element then refers to
    /// instead of holding a brush of its own that a resource reference would have to change.
    /// </summary>
    private string? SystemBrushKey(XElement content, Type type)
    {
        if (!string.Equals(type.FullName, "System.Windows.Media.SolidColorBrush", StringComparison.Ordinal) || content.HasElements)
        {
            return null;
        }

        var attributes = content.Attributes().Where(static a => !a.IsNamespaceDeclaration).ToList();
        if (attributes.Count != 1 || !string.Equals(attributes[0].Name.LocalName, "Color", StringComparison.Ordinal) || !MarkupExtensionText.IsMarkup(attributes[0].Value))
        {
            return null;
        }

        var dynamic = MarkupExtensionText.Parse(attributes[0].Value);
        if (!string.Equals(dynamic.Name, "DynamicResource", StringComparison.Ordinal) || !MarkupExtensionText.IsMarkup(dynamic.Positional[0]))
        {
            return null;
        }

        var key = MarkupExtensionText.Parse(dynamic.Positional[0]);
        var member = key.Positional.Count > 0 ? key.Positional[0] : string.Empty;
        return string.Equals(key.Name, "x:Static", StringComparison.Ordinal) && member.EndsWith("ColorKey", StringComparison.Ordinal)
            ? StaticExpr(member[..^"ColorKey".Length] + "BrushKey", content, out _)
            : null;
    }

    private Val ElementValue(XElement content, Type target, Scope sc, MethodW w, bool freeze = true)
    {
        var type = _m.ResolveElement(content.Name) ?? throw Fail(content, "unknown element " + content.Name);
        var systemBrush = SystemBrushKey(content, type);
        if (systemBrush is not null)
        {
            return new Val(systemBrush, VKind.Dynamic, type);
        }

        if (!content.HasAttributes && !content.Elements().Any() && (type.IsEnum || type.IsValueType || string.Equals(type.FullName, "System.String", StringComparison.Ordinal)) && content.Value.Length > 0)
        {
            return new Val(Literal(content.Value.Trim(), type, content), VKind.Plain, type);
        }

        var result = Obj(content, sc, w, freeze: freeze);
        var kind = _m.IsSubclassOf(result.Type, "System.Windows.Data.BindingBase") ? VKind.Binding : VKind.Plain;
        return new Val(result.Var, kind, result.Type);
    }

    // ------------------------------------------------------------------ layout of the output

    private static readonly System.Text.RegularExpressions.Regex MethodName = MethodNameRegex();

    [System.Text.RegularExpressions.GeneratedRegex(@"\b(Create\d+)\b")]
    private static partial System.Text.RegularExpressions.Regex MethodNameRegex();

    private void Dedupe()
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        string Canonical(string name)
        {
            while (map.TryGetValue(name, out var next))
            {
                name = next;
            }

            return name;
        }

        string Rename(string line) => MethodName.Replace(line, m => Canonical(m.Groups[1].Value));
        bool changed;
        do
        {
            changed = false;
            var seen = new Dictionary<string, MethodW>(StringComparer.Ordinal);
            foreach (var method in _methods)
            {
                if (map.ContainsKey(method.Name) || !method.Name.StartsWith("Create", StringComparison.Ordinal))
                {
                    continue;
                }

                var key = method.ReturnType + "|" + string.Join(",", method.Params.Select(static p => p.Type + p.Name)) + "\n" + string.Join("\n", method.Lines.Select(Rename));
                if (seen.TryGetValue(key, out var first))
                {
                    map[method.Name] = first.Name;
                    changed = true;
                }
                else
                {
                    seen[key] = method;
                }
            }
        }
        while (changed);

        if (map.Count == 0)
        {
            return;
        }

        _methods.RemoveAll(m => map.ContainsKey(m.Name));
        foreach (var method in _methods)
        {
            for (var i = 0; i < method.Lines.Count; i++)
            {
                method.Lines[i] = Rename(method.Lines[i]);
            }

            var calls = method.Calls.Select(c => c.Name).Select(Canonical).Distinct(StringComparer.Ordinal).ToList();
            method.Calls.Clear();
            foreach (var name in calls)
            {
                method.Calls.Add(_methods.First(m => string.Equals(m.Name, name, StringComparison.Ordinal)));
            }
        }
    }

    private void InlineReturns()
    {
        foreach (var method in _methods)
        {
            var count = method.Lines.Count;
            if (count < 2 || !method.Lines[count - 1].StartsWith("return ", StringComparison.Ordinal))
            {
                continue;
            }

            var variable = method.Lines[count - 1]["return ".Length..^1];
            var declaration = $"var {variable} = ";
            var previous = method.Lines[count - 2];
            if (previous.StartsWith(declaration, StringComparison.Ordinal) && variable.All(char.IsLetterOrDigit))
            {
                method.Lines.RemoveRange(count - 2, 2);
                var expression = previous[declaration.Length..];
                var creation = "new " + method.ReturnType;
                if (expression.StartsWith(creation + "(", StringComparison.Ordinal))
                {
                    expression = "new(" + expression[(creation.Length + 1)..];
                }
                else if (expression.StartsWith(creation + " {", StringComparison.Ordinal))
                {
                    expression = "new() {" + expression[(creation.Length + 2)..];
                }

                method.Lines.Add("return " + expression);
            }
        }
    }

    private void Layout()
    {
        Dedupe();
        InlineReturns();
        foreach (var method in _methods)
        {
            ResolveInstance(method, []);
        }

        foreach (var chunk in _buildChunks)
        {
            chunk.IsInstance = true;
        }
    }

    private bool ResolveInstance(MethodW method, HashSet<MethodW> visiting)
    {
        if (method.IsInstance)
        {
            return true;
        }

        if (method.UsesInstance)
        {
            method.IsInstance = true;
            return true;
        }

        if (!visiting.Add(method))
        {
            return false;
        }

        foreach (var callee in method.Calls)
        {
            if (ResolveInstance(callee, visiting))
            {
                method.IsInstance = true;
                return true;
            }
        }

        _ = visiting.Remove(method);
        return false;
    }

    public IReadOnlyList<MethodW> Methods => _methods;

    public IReadOnlyList<MethodW> BuildChunks => _buildChunks;

    public IEnumerable<Type> FactoryTypes => _factoryTypes;

    public Interner Interner => _i;

    public TypeModel Model => _m;
}
