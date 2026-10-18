// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Emits dictionary entries, styles, and template factories.</summary>
internal sealed class ResourceEmitter
{
    /// <summary>The setter dependency property attribute.</summary>
    private const string PropertyAttribute = "Property";

    /// <summary>The setter value attribute.</summary>
    private const string ValueAttribute = "Value";

    /// <summary>The dictionary declaration name.</summary>
    private const string DictionaryElement = "ResourceDictionary";

    /// <summary>The static resource extension prefix.</summary>
    private const string StaticPrefix = "{StaticResource ";

    /// <summary>The browser navigation source property name.</summary>
    private const string SourcePropertyName = "Source";

    /// <summary>The diagnostics.</summary>
    private readonly XamlSyntax _syntax;

    /// <summary>The shared emitter.</summary>
    private readonly XamlEmitter _emitter;

    /// <summary>The scalar parser.</summary>
    private readonly AttributeValues _values;

    /// <summary>Initializes a new instance of the <see cref="ResourceEmitter"/> class.</summary>
    /// <param name="syntax">The diagnostic context.</param>
    /// <param name="emitter">The shared visual emitter.</param>
    internal ResourceEmitter(XamlSyntax syntax, XamlEmitter emitter)
    {
        _syntax = syntax;
        _emitter = emitter;
        _values = new(syntax);
    }

    /// <summary>Finds actual population operations while leaving all validation to the ordinary emission path.</summary>
    /// <param name="element">The dictionary or resource property block.</param>
    /// <returns>Whether successful emission writes Source, an entry, or a merged dictionary addition.</returns>
    internal static bool HasDictionaryPopulation(XElement element)
    {
        if (element.Attribute(SourcePropertyName) is not null)
        {
            return true;
        }

        foreach (var child in element.Elements())
        {
            if (child.Name.LocalName == DictionaryElement)
            {
                if (HasDictionaryPopulation(child))
                {
                    return true;
                }
            }
            else if (child.Name.LocalName != "ResourceDictionary.MergedDictionaries" || child.HasElements)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Populates a resource dictionary.</summary>
    /// <param name="element">The dictionary or resource property.</param>
    /// <param name="variable">The stable dictionary population target.</param>
    /// <param name="lookup">The original live resource lookup expression, if different from the target.</param>
    internal void EmitDictionary(XElement element, string variable, string? lookup = null)
    {
        lookup ??= variable;
        ValidateAttributes(element, [SourcePropertyName], allowClass: true);
        if (element.Attribute(SourcePropertyName) is { } source)
        {
            Append($"{variable}.Source = new global::System.Uri({XamlSyntax.Quote(source.Value)}, global::System.UriKind.RelativeOrAbsolute);");
        }

        foreach (var child in element.Elements())
        {
            if (child.Name.LocalName == DictionaryElement)
            {
                EmitDictionary(child, variable, lookup);
                continue;
            }

            if (child.Name.LocalName == "ResourceDictionary.MergedDictionaries")
            {
                ValidateAttributes(child, []);
                EmitMergedDictionaries(child, variable);

                continue;
            }

            var key = child.Attribute(XamlSyntax.Language + "Key");
            var value = EmitValue(child, lookup);
            var keyExpression = key is not null ? Key(child, key.Value) : child.Name.LocalName switch
            {
                "Style" => $"typeof({XamlTypes.ResolveType(child, Required(child, XamlEmitter.TargetTypeAttribute))})",
                "DataTemplate" => $"typeof({XamlTypes.ResolveType(child, Required(child, "DataType"))})",
                _ => throw _syntax.Error(child, "Resource requires x:Key."),
            };
            Append($"{variable}[{keyExpression}] = {value};");
        }
    }

    /// <summary>Emits a resource value.</summary>
    /// <param name="element">The value declaration.</param>
    /// <param name="dictionary">The resource lookup expression.</param>
    /// <returns>The value expression.</returns>
    internal string EmitValue(XElement element, string dictionary)
    {
        ValidateNamespace(element);
        var pageNameScope = _emitter.PageNameScope;
        _emitter.PageNameScope = null;
        try
        {
            return SceneTypes.IsScene(element)
                ? new SceneEmitter(_syntax, _emitter).EmitResource(element, dictionary)
                : element.Name.LocalName switch
            {
                "Style" => EmitStyle(element, dictionary),
                "ControlTemplate" or "DataTemplate" => EmitTemplate(element, dictionary),
                "Binding" => _emitter.EmitBindingResource(element, dictionary),
                "SolidColorBrush" => EmitBrush(element),
                "String" => EmitString(element),
                _ => EmitObject(element),
            };
        }
        finally
        {
            _emitter.PageNameScope = pageNameScope;
        }
    }

    /// <summary>Emits a dependency property setter.</summary>
    /// <param name="setter">The setter input.</param>
    /// <param name="dictionary">The dictionary input.</param>
    /// <param name="variable">The variable input.</param>
    /// <param name="target">The target input.</param>
    /// <param name="names">The optional template element name map.</param>
    internal void EmitSetter(XElement setter, string dictionary, string variable, string target, Dictionary<string, string>? names = null)
    {
        ValidateNamespace(setter);
        if (setter.Name.LocalName != "Setter")
        {
            throw _syntax.Error(setter, $"Unsupported style element '{setter.Name.LocalName}'.");
        }

        ValidateAttributes(setter, names is null ? [PropertyAttribute, ValueAttribute] : [PropertyAttribute, ValueAttribute, "TargetName"]);
        var (owner, name, targetName) = ResolveSetterProperty(setter, target, names);
        ValidateHeaderedItemsSetter(setter, owner, name);

        var value = SetterValue(setter, dictionary, name);
        var initializer = targetName is null ? string.Empty : $" {{ TargetName = {XamlSyntax.Quote(targetName.Value)} }}";
        Append($"{variable}.Setters.Add(new global::System.Windows.Setter({owner}.{name}Property, {value}){initializer});");
    }

    /// <summary>Rejects unknown or incorrectly namespaced resource attributes.</summary>
    /// <param name="element">The declaration.</param>
    /// <param name="allowed">Supported scalar attribute names.</param>
    /// <param name="allowClass">Whether dictionary class names are accepted.</param>
    internal void ValidateAttributes(XElement element, string[] allowed, bool allowClass = false)
    {
        ValidateNamespace(element);
        foreach (var attribute in element.Attributes())
        {
            if (attribute.IsNamespaceDeclaration)
            {
                continue;
            }

            if (attribute.Name.Namespace == XamlSyntax.Language &&
                (attribute.Name.LocalName == "Key" || (allowClass && attribute.Name.LocalName == "Class")))
            {
                continue;
            }

            if (attribute.Name.Namespace != XNamespace.None || !allowed.Contains(attribute.Name.LocalName, StringComparer.Ordinal))
            {
                throw _syntax.Error(attribute, $"Unsupported resource attribute '{attribute.Name}'.");
            }
        }
    }

    /// <summary>Checks resource names whose construction has built-in semantics.</summary>
    /// <param name="name">The declaration name.</param>
    /// <returns>Whether the name has dedicated construction semantics.</returns>
    private static bool IsBuiltInResource(string name) => name is "String" or "SolidColorBrush" or "Style" or "ControlTemplate" or "DataTemplate" or DictionaryElement;

    /// <summary>Compiles a dictionary key.</summary>
    /// <param name="element">The element input.</param>
    /// <param name="value">The value input.</param>
    /// <returns>The computed result.</returns>
    private static string Key(XElement element, string value) => value.StartsWith("{x:Type ", StringComparison.Ordinal) ? $"typeof({XamlTypes.ResolveType(element, value)})" : XamlSyntax.Quote(value);

    /// <summary>Rejects style writes while permitting trigger reads of computed header state.</summary>
    /// <param name="setter">The source declaration.</param>
    /// <param name="owner">The resolved dependency-property owner.</param>
    /// <param name="name">The property name.</param>
    private void ValidateHeaderedItemsSetter(XElement setter, string owner, string name)
    {
        if (owner != "global::System.Windows.Controls.HeaderedItemsControl" || name != "HasHeader")
        {
            return;
        }

        throw _syntax.Error(setter, "HasHeader is read-only.");
    }

    /// <summary>Resolves a style setter target and dependency property.</summary>
    /// <param name="setter">The setter declaration.</param>
    /// <param name="target">The default property owner.</param>
    /// <param name="names">The optional template element name map.</param>
    /// <returns>The owner, property name, and optional target name.</returns>
    private (string Owner, string Name, XAttribute? TargetName) ResolveSetterProperty(
        XElement setter,
        string target,
        Dictionary<string, string>? names)
    {
        var targetName = setter.Attribute("TargetName");
        if (targetName is not null)
        {
            if (names is null || !names.TryGetValue(targetName.Value, out var namedType))
            {
                throw _syntax.Error(targetName, "Setter TargetName requires a named template element.");
            }

            target = namedType;
        }

        var property = Required(setter, PropertyAttribute);
        var separator = property.LastIndexOf('.');
        var owner = separator < 0 ? target : XamlTypes.ResolveType(setter, property[..separator]);
        var name = separator < 0 ? property : property[(separator + 1)..];
        if (name == SourcePropertyName && owner.EndsWith(".Controls.WebBrowser", StringComparison.Ordinal))
        {
            throw _syntax.Error(setter.Attribute(PropertyAttribute)!, "WebBrowser.Source is a CLR property and cannot be used in a style Setter.");
        }

        return (owner, name, targetName);
    }

    /// <summary>Emits validated merged resource dictionaries.</summary>
    /// <param name="element">The merged dictionary property.</param>
    /// <param name="variable">The containing dictionary.</param>
    private void EmitMergedDictionaries(XElement element, string variable)
    {
        foreach (var dictionary in element.Elements())
        {
            if (dictionary.Name.LocalName != DictionaryElement)
            {
                throw _syntax.Error(dictionary, "MergedDictionaries requires ResourceDictionary elements.");
            }

            var nested = _emitter.Emit(dictionary, null, false);
            Append($"{variable}.MergedDictionaries.Add({nested});");
        }
    }

    /// <summary>Emits a style and its setters.</summary>
    /// <param name="element">The element input.</param>
    /// <param name="dictionary">The dictionary input.</param>
    /// <returns>The computed result.</returns>
    private string EmitStyle(XElement element, string dictionary)
    {
        ValidateAttributes(element, [XamlEmitter.TargetTypeAttribute, "BasedOn"]);
        var variable = _emitter.NextVariable();
        var target = XamlTypes.ResolveType(element, Required(element, XamlEmitter.TargetTypeAttribute));
        Append($"var {variable} = new global::System.Windows.Style {{ TargetType = typeof({target}) }};");
        if (element.Attribute("BasedOn") is { } basedOn)
        {
            Append($"{variable}.BasedOn = (global::System.Windows.Style){Reference(element, basedOn.Value, dictionary)};");
        }

        foreach (var child in element.Elements())
        {
            if (child.Name.LocalName == "Style.Triggers")
            {
                new TriggerEmitter(_syntax, _emitter, this).Emit(child, dictionary, variable, target, null);
                continue;
            }

            if (child.Name.LocalName == "Style.Setters")
            {
                ValidateAttributes(child, []);
            }

            foreach (var setter in child.Name.LocalName == "Style.Setters" ? child.Elements() : [child])
            {
                EmitSetter(setter, dictionary, variable, target);
            }
        }

        return variable;
    }

    /// <summary>Compiles a setter value.</summary>
    /// <param name="setter">The setter input.</param>
    /// <param name="dictionary">The dictionary input.</param>
    /// <param name="name">The name input.</param>
    /// <returns>The computed result.</returns>
    private string SetterValue(XElement setter, string dictionary, string name)
    {
        if (setter.Attribute(ValueAttribute) is not { } literal)
        {
            var valueProperty = _syntax.SingleChild(setter, "Setter requires Value.");
            ValidateAttributes(valueProperty, []);
            if (valueProperty.Name.LocalName != "Setter.Value")
            {
                throw _syntax.Error(valueProperty, "Unsupported setter property element.");
            }

            return EmitValue(_syntax.SingleChild(valueProperty, "Setter.Value requires one value."), dictionary);
        }

        return literal.Value.StartsWith(StaticPrefix, StringComparison.Ordinal)
            ? Reference(setter, literal.Value, dictionary)
            : _values.Parse(new(name, literal.Value));
    }

    /// <summary>Emits a template factory.</summary>
    /// <param name="element">The element input.</param>
    /// <param name="dictionary">The captured resource dictionary.</param>
    /// <returns>The computed result.</returns>
    private string EmitTemplate(XElement element, string dictionary)
    {
        var variable = _emitter.NextVariable();
        Append($"var {variable} = new {XamlTypes.Resolve(element)} {{");
        var typeAttribute = element.Name.LocalName == "DataTemplate" ? "DataType" : XamlEmitter.TargetTypeAttribute;
        ValidateAttributes(element, [typeAttribute]);
        if (element.Attribute(typeAttribute) is { } type)
        {
            Append($"{typeAttribute} = typeof({XamlTypes.ResolveType(element, type.Value)}),");
        }

        Append("Factory = owner => {");
        var previous = _emitter.ResourceLookup;
        _emitter.ResourceLookup = dictionary;
        string body;
        try
        {
            body = _emitter.EmitFactoryInitialization(TemplateRoot(element));
        }
        finally
        {
            _emitter.ResourceLookup = previous;
        }

        Append(body);
        Append("} };");
        var names = TemplateNames(TemplateRoot(element));
        foreach (var triggers in element.Elements())
        {
            if (triggers.Name.LocalName != "ControlTemplate.Triggers")
            {
                continue;
            }

            var target = element.Attribute(typeAttribute) is { } targetType ? XamlTypes.ResolveType(element, targetType.Value) : "global::System.Windows.Controls.Control";
            new TriggerEmitter(_syntax, _emitter, this).Emit(triggers, dictionary, variable, target, names);
        }

        return variable;
    }

    /// <summary>Finds the visual root while validating template property blocks.</summary>
    /// <param name="element">The template declaration.</param>
    /// <returns>The template visual root.</returns>
    private XElement TemplateRoot(XElement element)
    {
        XElement? root = null;
        foreach (var child in element.Elements())
        {
            if (child.Name.LocalName == "ControlTemplate.Triggers" && element.Name.LocalName == "ControlTemplate")
            {
                continue;
            }

            if (child.Name.LocalName.Contains('.', StringComparison.Ordinal) || root is not null)
            {
                throw _syntax.Error(child, "Template requires one visual root and supported property elements.");
            }

            root = child;
        }

        return root ?? throw _syntax.Error(element, "Template requires one visual root.");
    }

    /// <summary>Resolves the dependency property owners of named template visuals.</summary>
    /// <param name="root">The template visual root.</param>
    /// <returns>The template name-to-type map.</returns>
    private Dictionary<string, string> TemplateNames(XElement root)
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var element in root.DescendantsAndSelf())
        {
            var name = element.Attribute(XamlSyntax.Language + "Name") ?? element.Attribute("Name");
            if (name is not null && !names.TryAdd(name.Value, XamlTypes.Resolve(element)))
            {
                throw _syntax.Error(name, "Duplicate template element name.");
            }
        }

        return names;
    }

    /// <summary>Emits an ordinary keyed resource object.</summary>
    /// <param name="element">The element input.</param>
    /// <returns>The computed result.</returns>
    private string EmitObject(XElement element)
    {
        var clone = new XElement(element);
        clone.Attribute(XamlSyntax.Language + "Key")?.Remove();
        return _emitter.Emit(clone, null, false);
    }

    /// <summary>Compiles a dictionary lookup.</summary>
    /// <param name="element">The element input.</param>
    /// <param name="value">The value input.</param>
    /// <param name="dictionary">The dictionary input.</param>
    /// <returns>The computed result.</returns>
    private string Reference(XElement element, string value, string dictionary)
    {
        const string Prefix = StaticPrefix;
        if (!value.StartsWith(Prefix, StringComparison.Ordinal) || !value.EndsWith('}'))
        {
            throw _syntax.Error(element, "Expected a StaticResource reference.");
        }

        return $"{dictionary}[{Key(element, value[Prefix.Length..^1].Trim())}]";
    }

    /// <summary>Requires an attribute.</summary>
    /// <param name="element">The element input.</param>
    /// <param name="name">The name input.</param>
    /// <returns>The computed result.</returns>
    private string Required(XElement element, string name) => element.Attribute(name)?.Value ?? throw _syntax.Error(element, $"{element.Name.LocalName} requires {name}.");

    /// <summary>Compiles a brush including its opacity.</summary>
    /// <param name="element">The brush declaration.</param>
    /// <returns>The constructed brush expression.</returns>
    private string EmitBrush(XElement element)
    {
        ValidateAttributes(element, ["Color", "Opacity"]);
        if (element.HasElements)
        {
            throw _syntax.Error(element, "SolidColorBrush does not support property elements.");
        }

        var expression = $"new global::System.Windows.Media.SolidColorBrush(global::System.Windows.Media.Color.Parse({XamlSyntax.Quote(Required(element, "Color"))}))";
        return element.Attribute("Opacity") is { } opacity ? expression + $" {{ Opacity = {_values.Parse(opacity)} }}" : expression;
    }

    /// <summary>Compiles a language namespace string resource.</summary>
    /// <param name="element">The string declaration.</param>
    /// <returns>The string expression.</returns>
    private string EmitString(XElement element)
    {
        ValidateAttributes(element, []);
        if (element.HasElements)
        {
            throw _syntax.Error(element, "String resources cannot contain elements.");
        }

        return XamlSyntax.Quote(element.Value);
    }

    /// <summary>Requires resource declarations to use their supported XML namespaces.</summary>
    /// <param name="element">The declaration.</param>
    private void ValidateNamespace(XElement element)
    {
        var expected = element.Name.LocalName == "String" ? XamlSyntax.Language.NamespaceName : "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        if (element.Name.NamespaceName == expected || (element.Name.NamespaceName.StartsWith("clr-namespace:", StringComparison.Ordinal) && !IsBuiltInResource(element.Name.LocalName)))
        {
            return;
        }

        throw _syntax.Error(element, $"Unsupported resource namespace '{element.Name.NamespaceName}'.");
    }

    /// <summary>Appends an initialization statement.</summary>
    /// <param name="statement">The statement input.</param>
    private void Append(string statement) => _ = _emitter.Statements.AppendLine(statement);
}
