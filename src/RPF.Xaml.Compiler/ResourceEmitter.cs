// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Emits dictionary entries, styles, and template factories.</summary>
internal sealed partial class ResourceEmitter
{
    /// <summary>The setter dependency property attribute.</summary>
    private const string PropertyAttribute = "Property";

    /// <summary>The setter value attribute.</summary>
    private const string ValueAttribute = "Value";

    /// <summary>The shared color element and property name.</summary>
    private const string ColorName = "Color";

    /// <summary>The shared opacity property name.</summary>
    private const string OpacityName = "Opacity";

    /// <summary>The supported scalar animation resource name.</summary>
    private const string DoubleAnimationName = "DoubleAnimation";

    /// <summary>The dictionary declaration name.</summary>
    private const string DictionaryElement = "ResourceDictionary";

    /// <summary>The static resource extension prefix.</summary>
    private const string StaticPrefix = "{StaticResource ";

    /// <summary>The dynamic resource extension prefix.</summary>
    private const string DynamicPrefix = "{DynamicResource ";

    /// <summary>The browser navigation source property name.</summary>
    private const string SourcePropertyName = "Source";

    /// <summary>The image brush source property name.</summary>
    private const string ImageSourcePropertyName = "ImageSource";

    /// <summary>The owner-qualified image source property name.</summary>
    private const string QualifiedImageSourcePropertyName = "ImageBrush.ImageSource";

    /// <summary>The bitmap rotation property name.</summary>
    private const string RotationPropertyName = "Rotation";

    /// <summary>Resource declarations with compiler-owned construction semantics.</summary>
    private static readonly HashSet<string> BuiltInResources =
    [
        with(comparer: StringComparer.Ordinal),
        "String",
        ColorName,
        "SolidColorBrush",
        "ImageBrush",
        "BitmapImage",
        "LinearGradientBrush",
        DoubleAnimationName,
        "Style",
        "ControlTemplate",
        "DataTemplate",
        "GroupStyle",
        "CollectionViewSource",
        "PropertyGroupDescription",
        DictionaryElement,
    ];

    /// <summary>The diagnostics.</summary>
    private readonly XamlSyntax _syntax;

    /// <summary>The shared emitter.</summary>
    private readonly XamlEmitter _emitter;

    /// <summary>The scalar parser.</summary>
    private readonly AttributeValues _values;

    /// <summary>The visual owning an inline brush, when present.</summary>
    private readonly string? _inlineOwner;

    /// <summary>Whether the inline brush belongs to a template.</summary>
    private readonly bool _inlineTemplate;

    /// <summary>Initializes a new instance of the <see cref="ResourceEmitter"/> class.</summary>
    /// <param name="syntax">The diagnostic context.</param>
    /// <param name="emitter">The shared visual emitter.</param>
    /// <param name="inlineOwner">The visual owning an inline brush, if applicable.</param>
    /// <param name="inlineTemplate">Whether the inline brush belongs to a template.</param>
    internal ResourceEmitter(XamlSyntax syntax, XamlEmitter emitter, string? inlineOwner = null, bool inlineTemplate = false)
    {
        _syntax = syntax;
        _emitter = emitter;
        _values = new(syntax);
        _inlineOwner = inlineOwner;
        _inlineTemplate = inlineTemplate;
    }

    /// <summary>Finds actual population operations while leaving all validation to the ordinary emission path.</summary>
    /// <param name="element">The dictionary or resource property block.</param>
    /// <returns>Whether successful emission writes Source, an entry, or a merged dictionary addition.</returns>
    internal static bool HasDictionaryPopulation(XamlElement element)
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
    internal void EmitDictionary(XamlElement element, string variable, string? lookup = null)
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
                "DataTemplate" => $"typeof({XamlTypes.ResolveType(child, Required(child, XamlEmitter.DataTypeAttribute))})",
                _ => throw _syntax.Error(child, "Resource requires x:Key."),
            };
            Append($"{variable}[{keyExpression}] = {value};");
        }
    }

    /// <summary>Emits a resource value.</summary>
    /// <param name="element">The value declaration.</param>
    /// <param name="dictionary">The resource lookup expression.</param>
    /// <returns>The value expression.</returns>
    internal string EmitValue(XamlElement element, string dictionary)
    {
        ValidateNamespace(element);
        var pageNameScope = _emitter.PageNameScope;
        var templateInitialization = _emitter.TemplateInitialization;
        _emitter.PageNameScope = null;
        _emitter.TemplateInitialization = null;
        try
        {
            if (GroupingElementEmitter.IsObject(element))
            {
                return new GroupingElementEmitter(_syntax, _emitter).EmitObject(
                    element,
                    dictionary,
                    allowKey: true,
                    useSceneLookup: false);
            }

            return SceneTypes.IsScene(element)
                ? new SceneEmitter(_syntax, _emitter).EmitResource(element, dictionary)
                : element.Name.LocalName switch
            {
                "Style" => EmitStyle(element, dictionary),
                "ControlTemplate" or "DataTemplate" => EmitTemplate(element, dictionary),
                "Binding" => _emitter.EmitBindingResource(element, dictionary),
                "MultiBinding" => _emitter.EmitMultiBindingResource(element, dictionary),
                "PriorityBinding" => _emitter.EmitPriorityBindingResource(element, dictionary),
                "SolidColorBrush" => EmitBrush(element, dictionary),
                "ImageBrush" => EmitImageBrush(element, dictionary),
                "BitmapImage" => EmitBitmapImage(element),
                "LinearGradientBrush" => EmitLinearGradientBrush(element, dictionary),
                DoubleAnimationName => EmitDoubleAnimation(element),
                ColorName => EmitColor(element),
                "String" => EmitString(element),
                _ => EmitObject(element, dictionary),
            };
        }
        finally
        {
            _emitter.PageNameScope = pageNameScope;
            _emitter.TemplateInitialization = templateInitialization;
        }
    }

    /// <summary>Emits a dependency property setter.</summary>
    /// <param name="setter">The setter input.</param>
    /// <param name="dictionary">The dictionary input.</param>
    /// <param name="variable">The variable input.</param>
    /// <param name="target">The target input.</param>
    /// <param name="names">The optional template element name map.</param>
    internal void EmitSetter(XamlElement setter, string dictionary, string variable, string target, Dictionary<string, string>? names = null)
    {
        ValidateNamespace(setter);
        if (setter.Name.LocalName != "Setter")
        {
            throw _syntax.Error(setter, $"Unsupported style element '{setter.Name.LocalName}'.");
        }

        ValidateAttributes(setter, names is null ? [PropertyAttribute, ValueAttribute] : [PropertyAttribute, ValueAttribute, "TargetName"]);
        var (owner, name, targetName) = ResolveSetterProperty(setter, target, names);
        ValidateHeaderedItemsSetter(setter, owner, name);

        var value = SetterValue(setter, dictionary, owner, name);
        var initializer = targetName is null ? string.Empty : $" {{ TargetName = {XamlSyntax.Quote(targetName.Value)} }}";
        Append($"{variable}.Setters.Add(new global::System.Windows.Setter({owner}.{name}Property, {value}){initializer});");
    }

    /// <summary>Rejects unknown or incorrectly namespaced resource attributes.</summary>
    /// <param name="element">The declaration.</param>
    /// <param name="allowed">Supported scalar attribute names.</param>
    /// <param name="allowClass">Whether dictionary class names are accepted.</param>
    internal void ValidateAttributes(XamlElement element, string[] allowed, bool allowClass = false)
    {
        ValidateNamespace(element);
        foreach (var attribute in element.Attributes())
        {
            if (attribute.Name.Namespace == XamlSyntax.Language &&
                (attribute.Name.LocalName is "Key" or XamlEmitter.DataTypeAttribute || (allowClass && attribute.Name.LocalName == "Class")))
            {
                continue;
            }

            if (attribute.Name.Namespace != XamlNamespace.None || !allowed.Contains(attribute.Name.LocalName, StringComparer.Ordinal))
            {
                throw _syntax.Error(attribute, $"Unsupported resource attribute '{attribute.Name}'.");
            }
        }
    }

    /// <summary>Checks resource names whose construction has built-in semantics.</summary>
    /// <param name="name">The declaration name.</param>
    /// <returns>Whether the name has dedicated construction semantics.</returns>
    private static bool IsBuiltInResource(string name) => BuiltInResources.Contains(name);

    /// <summary>Checks either attribute spelling of an image brush source.</summary>
    /// <param name="element">The image brush.</param>
    /// <returns>Whether the source has an attribute value.</returns>
    private static bool HasImageBrushSourceAttribute(XamlElement element) =>
        element.Attribute(ImageSourcePropertyName) is not null || element.Attribute(QualifiedImageSourcePropertyName) is not null;

    /// <summary>Checks whether a declaration belongs to a nested template or resource scope.</summary>
    /// <param name="element">The descendant declaration.</param>
    /// <param name="root">The outer template visual root.</param>
    /// <returns>Whether the declaration is outside the root's template name scope.</returns>
    private static bool IsNestedTemplateScope(XamlElement element, XamlElement root)
    {
        for (var current = element; current != root; current = current.Parent!)
        {
            if (current.Name.LocalName is "ControlTemplate" or "DataTemplate" ||
                current.Name.LocalName.EndsWith(".Resources", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Compiles a dictionary key.</summary>
    /// <param name="element">The element input.</param>
    /// <param name="value">The value input.</param>
    /// <returns>The computed result.</returns>
    private static string Key(XamlElement element, string value) =>
        value.StartsWith("{x:Type ", StringComparison.Ordinal) ? $"typeof({XamlTypes.ResolveType(element, value)})" : XamlSyntax.Quote(value);

    /// <summary>Rejects style writes while permitting trigger reads of computed header state.</summary>
    /// <param name="setter">The source declaration.</param>
    /// <param name="owner">The resolved dependency-property owner.</param>
    /// <param name="name">The property name.</param>
    private void ValidateHeaderedItemsSetter(XamlElement setter, string owner, string name)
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
    private (string Owner, string Name, XamlAttribute? TargetName) ResolveSetterProperty(
        XamlElement setter,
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
    private void EmitMergedDictionaries(XamlElement element, string variable)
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
    private string EmitStyle(XamlElement element, string dictionary)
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
    /// <param name="owner">The dependency-property owner.</param>
    /// <param name="name">The property name.</param>
    /// <returns>The computed result.</returns>
    private string SetterValue(XamlElement setter, string dictionary, string owner, string name)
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

        if (literal.Value.StartsWith(DynamicPrefix, StringComparison.Ordinal))
        {
            return $"new global::System.Windows.DynamicResourceExtension({DynamicSetterKey(setter, literal)})";
        }

        var literalName = owner switch
        {
            "global::System.Windows.Input.KeyboardNavigation" => $"KeyboardNavigation.{name}",
            "global::System.Windows.Input.FocusManager" => $"FocusManager.{name}",
            _ => name,
        };
        return literal.Value.StartsWith(StaticPrefix, StringComparison.Ordinal)
            ? Reference(setter, literal.Value, dictionary)
            : _values.Parse(new XamlAttribute { Name = literalName, Value = literal.Value });
    }

    /// <summary>Emits a template factory.</summary>
    /// <param name="element">The element input.</param>
    /// <param name="dictionary">The captured resource dictionary.</param>
    /// <returns>The computed result.</returns>
    private string EmitTemplate(XamlElement element, string dictionary)
    {
        var variable = _emitter.NextVariable();
        Append($"var {variable} = new {XamlTypes.Resolve(element)} {{");
        var typeAttribute = element.Name.LocalName == "DataTemplate" ? XamlEmitter.DataTypeAttribute : XamlEmitter.TargetTypeAttribute;
        ValidateAttributes(element, [typeAttribute]);
        if (element.Attribute(typeAttribute) is { } type)
        {
            Append($"{typeAttribute} = typeof({XamlTypes.ResolveType(element, type.Value)}),");
        }

        Append("};");
        var initialize = $"{variable}InitializeTemplateNode";
        Append($"global::System.Windows.Markup.CompiledTemplate.SetFactory({variable}, (owner, {initialize}) => {{");
        var previous = _emitter.ResourceLookup;
        _emitter.ResourceLookup = dictionary;
        string body;
        try
        {
            body = _emitter.EmitFactoryInitialization(TemplateRoot(element), initialize);
        }
        finally
        {
            _emitter.ResourceLookup = previous;
        }

        Append(body);
        Append("});");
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
    private XamlElement TemplateRoot(XamlElement element)
    {
        XamlElement? root = null;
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
    private Dictionary<string, string> TemplateNames(XamlElement root)
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var element in root.DescendantsAndSelf())
        {
            if (IsNestedTemplateScope(element, root))
            {
                continue;
            }

            var literalName = element.Name != XamlName.Get("BindingGroup", XamlTypes.PresentationNamespace)
                ? element.Attribute("Name")
                : null;
            var name = element.Attribute(XamlSyntax.Language + "Name") ?? literalName;
            if (name is not null && !names.TryAdd(name.Value, XamlTypes.Resolve(element)))
            {
                throw _syntax.Error(name, "Duplicate template element name.");
            }
        }

        return names;
    }

    /// <summary>Emits an ordinary keyed resource object.</summary>
    /// <param name="element">The element input.</param>
    /// <param name="dictionary">The lexical dictionary for compiled options.</param>
    /// <returns>The computed result.</returns>
    private string EmitObject(XamlElement element, string dictionary)
    {
        if (CompiledBindingEmitter.ContainsMarkup(element))
        {
            var previous = _emitter.ResourceLookup;
            _emitter.ResourceLookup = dictionary;
            try
            {
                return _emitter.Emit(element, null, false);
            }
            finally
            {
                _emitter.ResourceLookup = previous;
            }
        }

        return _emitter.Emit(element.Clone(XamlSyntax.Language + "Key"), null, false);
    }

    /// <summary>Compiles a dictionary lookup.</summary>
    /// <param name="element">The element input.</param>
    /// <param name="value">The value input.</param>
    /// <param name="dictionary">The dictionary input.</param>
    /// <returns>The computed result.</returns>
    private string Reference(XamlElement element, string value, string dictionary) => $"{dictionary}[{ReferenceKey(element, value)}]";

    /// <summary>Validates and parses a static resource key.</summary>
    /// <param name="element">The source element.</param>
    /// <param name="value">The resource markup.</param>
    /// <returns>The generated key expression.</returns>
    private string ReferenceKey(XamlElement element, string value)
    {
        if (!value.StartsWith(StaticPrefix, StringComparison.Ordinal) || !value.EndsWith('}'))
        {
            throw _syntax.Error(element, "Expected a StaticResource reference.");
        }

        return Key(element, value[StaticPrefix.Length..^1].Trim());
    }

    /// <summary>Requires an attribute.</summary>
    /// <param name="element">The element input.</param>
    /// <param name="name">The name input.</param>
    /// <returns>The computed result.</returns>
    private string Required(XamlElement element, string name) => element.Attribute(name)?.Value ?? throw _syntax.Error(element, $"{element.Name.LocalName} requires {name}.");

    /// <summary>Compiles a brush including its opacity.</summary>
    /// <param name="element">The brush declaration.</param>
    /// <param name="dictionary">The resource lookup captured by compiled options.</param>
    /// <returns>The constructed brush expression.</returns>
    private string EmitBrush(XamlElement element, string dictionary)
    {
        ValidateAttributes(element, [ColorName, OpacityName]);
        if (element.HasElements)
        {
            throw _syntax.Error(element, "SolidColorBrush does not support property elements.");
        }

        if (CompiledBindingEmitter.ContainsMarkup(element))
        {
            var variable = _emitter.NextVariable();
            Append($"var {variable} = new global::System.Windows.Media.SolidColorBrush();");
            foreach (var attribute in element.Attributes())
            {
                if (attribute.Name.Namespace == XamlSyntax.Language ||
                    _emitter.EmitCompiledResourceBinding(attribute, variable, dictionary))
                {
                    continue;
                }

                var value = attribute.Name.LocalName == ColorName
                    ? $"global::System.Windows.Media.Color.Parse({XamlSyntax.Quote(attribute.Value)})"
                    : _values.Parse(attribute);
                Append($"{variable}.{attribute.Name.LocalName} = {value};");
            }

            return variable;
        }

        var expression = $"new global::System.Windows.Media.SolidColorBrush(global::System.Windows.Media.Color.Parse({XamlSyntax.Quote(Required(element, ColorName))}))";
        return element.Attribute(OpacityName) is { } opacity ? expression + $" {{ Opacity = {_values.Parse(opacity)} }}" : expression;
    }

    /// <summary>Compiles an image brush with a converted or URI image source.</summary>
    /// <param name="element">The brush declaration.</param>
    /// <param name="dictionary">The containing resource dictionary.</param>
    /// <returns>The constructed brush variable.</returns>
    private string EmitImageBrush(XamlElement element, string dictionary)
    {
        ValidateImageBrushAttributes(element);
        if (!string.IsNullOrWhiteSpace(element.Value))
        {
            throw _syntax.Error(element, "ImageBrush does not support child content.");
        }

        var variable = _emitter.NextVariable();
        Append($"var {variable} = new global::System.Windows.Media.ImageBrush();");
        foreach (var attribute in element.Attributes())
        {
            if (attribute.Name.Namespace == XamlSyntax.Language)
            {
                continue;
            }

            if (attribute.Name.LocalName is ImageSourcePropertyName or QualifiedImageSourcePropertyName)
            {
                if (attribute.Value.StartsWith(DynamicPrefix, StringComparison.Ordinal))
                {
                    EmitDynamicImageBrushSource(element, attribute, variable);
                }
                else
                {
                    EmitImageBrushSourceAttribute(element, attribute, variable, dictionary);
                }

                continue;
            }

            Append($"{variable}.{attribute.Name.LocalName} = {ImageBrushValue(attribute)};");
        }

        if (element.HasElements)
        {
            EmitImageBrushSourceElement(element, variable, dictionary);
        }

        return variable;
    }

    /// <summary>Validates supported image brush attributes and rejects duplicate source spellings.</summary>
    /// <param name="element">The brush declaration.</param>
    private void ValidateImageBrushAttributes(XamlElement element)
    {
        ValidateAttributes(element, [ImageSourcePropertyName, QualifiedImageSourcePropertyName, OpacityName, "Stretch", "TileMode", "Viewport", "ViewportUnits",
            "Viewbox", "ViewboxUnits", "AlignmentX", "AlignmentY"]);
        if (element.Attribute(ImageSourcePropertyName) is null || element.Attribute(QualifiedImageSourcePropertyName) is null)
        {
            return;
        }

        throw _syntax.Error(element, "ImageBrush.ImageSource cannot be assigned twice.");
    }

    /// <summary>Installs a dynamic resource expression on an image brush source.</summary>
    /// <param name="element">The brush declaration.</param>
    /// <param name="attribute">The resource markup.</param>
    /// <param name="variable">The brush variable.</param>
    private void EmitDynamicImageBrushSource(XamlElement element, XamlAttribute attribute, string variable)
    {
        string key = DynamicSetterKey(element, attribute);
        EmitDynamicImageBrushSource(variable, key);
    }

    /// <summary>Installs a dynamic resource expression with a compiled key.</summary>
    /// <param name="variable">The brush variable.</param>
    /// <param name="key">The generated key expression.</param>
    private void EmitDynamicImageBrushSource(string variable, string key)
    {
        Append($"{variable}.SetValue(global::System.Windows.Media.ImageBrush.ImageSourceProperty, " +
            $"new global::System.Windows.DynamicResourceExtension({key}).ProvideValue(null!));");
    }

    /// <summary>Emits a supported image brush source attribute.</summary>
    /// <param name="element">The brush declaration.</param>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="variable">The brush variable.</param>
    /// <param name="dictionary">The containing dictionary.</param>
    private void EmitImageBrushSourceAttribute(XamlElement element, XamlAttribute attribute, string variable, string dictionary)
    {
        if (attribute.Value.StartsWith(StaticPrefix, StringComparison.Ordinal) && _inlineOwner is not null)
        {
            EmitInlineImageBrushReference(element, attribute.Value, variable);
        }
        else if (attribute.Value.StartsWith("{Binding", StringComparison.Ordinal) &&
            (_inlineOwner is not null || element.Attribute(XamlSyntax.Language + "Key") is not null))
        {
            EmitImageBrushBinding(attribute, variable, dictionary);
        }
        else if (attribute.Value.StartsWith(StaticPrefix, StringComparison.Ordinal) && element.Attribute(XamlSyntax.Language + "Key") is not null)
        {
            Append($"{variable}.ImageSource = (global::System.Windows.Media.ImageSource){Reference(element, attribute.Value, dictionary)};");
        }
        else if (!_emitter.EmitColorBitmapBrush(attribute, variable, ImageBrushColorBitmapLookup(element, dictionary), _inlineOwner is not null && !_inlineTemplate))
        {
            EmitImageBrushUri(attribute, variable);
        }
    }

    /// <summary>Finds a keyed brush argument in its dictionary or enclosing lexical resource scopes.</summary>
    /// <param name="element">The brush declaration.</param>
    /// <param name="dictionary">The containing resource dictionary.</param>
    /// <returns>The resource lookup with a key placeholder.</returns>
    private string ImageBrushColorBitmapLookup(XamlElement element, string dictionary)
    {
        if (_inlineOwner is not null)
        {
            return ImageBrushBindingLookup(dictionary);
        }

        string? parentLookup = _emitter.SceneLookup(element, "{0}");
        if (parentLookup is null)
        {
            return $"{dictionary}[{{0}}]";
        }

        string value = _emitter.NextVariable();
        return $"{dictionary}.TryGetValue({{0}}, out var {value}) ? {value} : ({parentLookup})";
    }

    /// <summary>Installs an image-source binding on a brush.</summary>
    /// <param name="attribute">The binding markup.</param>
    /// <param name="variable">The brush variable.</param>
    /// <param name="resourceDictionary">The containing dictionary.</param>
    private void EmitImageBrushBinding(XamlAttribute attribute, string variable, string resourceDictionary)
    {
        string binding = new BindingMarkupParser(_syntax).Parse(attribute, ImageBrushBindingLookup(resourceDictionary));
        InstallImageBrushBinding(variable, binding);
    }

    /// <summary>Returns a resource lookup for image brush binding options.</summary>
    /// <param name="resourceDictionary">The containing dictionary.</param>
    /// <returns>A lookup with a resource key placeholder.</returns>
    private string ImageBrushBindingLookup(string resourceDictionary)
    {
        if (_inlineOwner is null)
        {
            return $"{resourceDictionary}[{{0}}]";
        }

        return _emitter.ResourceLookup is { } dictionary ? $"{dictionary}[{{0}}]" : $"{_inlineOwner}.FindResource({{0}})";
    }

    /// <summary>Installs an image brush binding at the appropriate initialization stage.</summary>
    /// <param name="variable">The brush variable.</param>
    /// <param name="binding">The generated binding expression.</param>
    private void InstallImageBrushBinding(string variable, string binding)
    {
        string assignment = $"global::System.Windows.Data.BindingOperations.SetBinding({variable}, global::System.Windows.Media.ImageBrush.ImageSourceProperty, {binding});";
        if (_inlineOwner is null || _inlineTemplate)
        {
            Append(assignment);
            return;
        }

        _ = _emitter.DeferredStatements.AppendLine(assignment);
    }

    /// <summary>Resolves an inline brush image from the visual's resource scope.</summary>
    /// <param name="element">The brush declaration.</param>
    /// <param name="value">The static resource markup.</param>
    /// <param name="variable">The brush variable.</param>
    private void EmitInlineImageBrushReference(XamlElement element, string value, string variable)
    {
        string key = ReferenceKey(element, value);
        EmitInlineImageBrushKey(key, variable);
    }

    /// <summary>Resolves a compiled key in the inline owner's scope.</summary>
    /// <param name="key">The generated key expression.</param>
    /// <param name="variable">The brush variable.</param>
    private void EmitInlineImageBrushKey(string key, string variable)
    {
        string lookup = _emitter.ResourceLookup is { } dictionary ? $"{dictionary}[{key}]" : $"{_inlineOwner}.FindResource({key})";
        string assignment = $"{variable}.ImageSource = (global::System.Windows.Media.ImageSource){lookup};";
        if (_inlineTemplate)
        {
            Append(assignment);
            return;
        }

        _ = _emitter.DeferredStatements.AppendLine(assignment);
    }

    /// <summary>Compiles a nested source on an image brush.</summary>
    /// <param name="element">The brush declaration.</param>
    /// <param name="variable">The brush variable.</param>
    /// <param name="dictionary">The containing resource dictionary.</param>
    private void EmitImageBrushSourceElement(XamlElement element, string variable, string dictionary)
    {
        const string diagnostic = "ImageBrush does not support child content.";
        if (HasImageBrushSourceAttribute(element))
        {
            throw _syntax.Error(element, "ImageBrush.ImageSource cannot be assigned twice.");
        }

        var property = _syntax.SingleChild(element, diagnostic);
        if (property.Name != XamlName.Get("ImageBrush.ImageSource", XamlTypes.PresentationNamespace))
        {
            throw _syntax.Error(property, diagnostic);
        }

        _syntax.RejectAttributes(property, diagnostic);
        var child = _syntax.SingleChild(property, diagnostic);
        if (child.Attribute(XamlSyntax.Language + "Key") is not null)
        {
            throw _syntax.Error(child, diagnostic);
        }

        if (child.Name == XamlName.Get("BitmapImage", XamlTypes.PresentationNamespace))
        {
            Append($"{variable}.ImageSource = {EmitBitmapImage(child)};");
        }
        else if (child.Name == XamlName.Get("Binding", XamlTypes.PresentationNamespace))
        {
            EmitImageBrushBindingObject(child, variable, dictionary);
        }
        else if (child.Name == XamlName.Get("DynamicResourceExtension", XamlTypes.PresentationNamespace))
        {
            EmitDynamicImageBrushSourceElement(child, variable);
        }
        else if (child.Name == XamlName.Get("StaticResourceExtension", XamlTypes.PresentationNamespace))
        {
            EmitStaticImageBrushSourceElement(child, variable, dictionary);
        }
        else
        {
            throw _syntax.Error(child, diagnostic);
        }
    }

    /// <summary>Compiles a dynamic resource extension object used as a brush source.</summary>
    /// <param name="element">The extension declaration.</param>
    /// <param name="variable">The brush variable.</param>
    private void EmitDynamicImageBrushSourceElement(XamlElement element, string variable)
    {
        ValidateAttributes(element, ["ResourceKey"]);
        if (element.HasElements || !string.IsNullOrWhiteSpace(element.Value))
        {
            throw _syntax.Error(element, "DynamicResourceExtension does not support child content.");
        }

        var attribute = element.Attribute("ResourceKey") ?? throw _syntax.Error(element, "DynamicResourceExtension requires ResourceKey.");
        EmitDynamicImageBrushSource(variable, ObjectResourceKey(element, attribute));
    }

    /// <summary>Compiles an image brush binding object and its validation rules.</summary>
    /// <param name="element">The binding declaration.</param>
    /// <param name="variable">The brush variable.</param>
    /// <param name="dictionary">The containing dictionary.</param>
    private void EmitImageBrushBindingObject(XamlElement element, string variable, string dictionary)
    {
        int start = _emitter.Statements.Length;
        string binding = new BindingElementEmitter(_syntax, _emitter).EmitObject(element, ImageBrushBindingLookup(dictionary), allowKey: false, _inlineTemplate);
        if (_inlineOwner is not null && !_inlineTemplate)
        {
            string construction = _emitter.Statements.ToString(start, _emitter.Statements.Length - start);
            _emitter.Statements.Length = start;
            _ = _emitter.DeferredStatements.Append(construction);
        }

        InstallImageBrushBinding(variable, binding);
    }

    /// <summary>Compiles a URI-based bitmap resource with the page's resource context.</summary>
    /// <param name="element">The bitmap declaration.</param>
    /// <returns>The bitmap expression.</returns>
    private string EmitBitmapImage(XamlElement element)
    {
        ValidateAttributes(element, ["UriSource", "DecodePixelWidth", "DecodePixelHeight", RotationPropertyName, "SourceRect", "CacheOption", "CreateOptions"]);
        if (element.HasElements || !string.IsNullOrWhiteSpace(element.Value))
        {
            throw _syntax.Error(element, "BitmapImage does not support child content.");
        }

        var source = element.Attribute("UriSource") ?? throw _syntax.Error(element, "BitmapImage requires UriSource.");
        if (source.Value.Length == 0 || source.Value.StartsWith('{'))
        {
            throw _syntax.Error(source, "BitmapImage.UriSource requires an image URI.");
        }

        var variable = _emitter.NextVariable();
        Append($"var {variable} = new global::System.Windows.Media.Imaging.BitmapImage();");
        Append($"{variable}.BeginInit();");
        Append($"((global::System.Windows.Markup.IUriContext){variable}).BaseUri = {_emitter.ResourcePageUri(source)};");
        Append($"{variable}.UriSource = new global::System.Uri({XamlSyntax.Quote(source.Value)}, global::System.UriKind.RelativeOrAbsolute);");
        EmitBitmapOptions(element, variable);
        EmitBitmapDecodeSize(element, variable, "DecodePixelWidth");
        EmitBitmapDecodeSize(element, variable, "DecodePixelHeight");
        if (element.Attribute("SourceRect") is { } sourceRect)
        {
            if (sourceRect.Value.StartsWith('{'))
            {
                throw _syntax.Error(sourceRect, "BitmapImage.SourceRect requires a rectangle literal.");
            }

            Append($"{variable}.SourceRect = global::System.Windows.Int32Rect.Parse({XamlSyntax.Quote(sourceRect.Value)});");
        }

        if (element.Attribute(RotationPropertyName) is { } rotation)
        {
            string value = ImageBrushEnum(rotation, RotationPropertyName, ["Rotate0", "Rotate90", "Rotate180", "Rotate270"], "global::System.Windows.Media.Imaging");
            Append($"{variable}.Rotation = {value};");
        }

        Append($"{variable}.EndInit();");
        return variable;
    }

    /// <summary>Emits the supported bitmap cache and creation options.</summary>
    /// <param name="element">The bitmap declaration.</param>
    /// <param name="variable">The bitmap variable.</param>
    private void EmitBitmapOptions(XamlElement element, string variable)
    {
        const string imaging = "global::System.Windows.Media.Imaging";
        if (element.Attribute("CacheOption") is { } cache)
        {
            string value = string.Equals(cache.Value.Trim(), "OnDemand", StringComparison.OrdinalIgnoreCase)
                ? $"{imaging}.BitmapCacheOption.OnDemand"
                : ImageBrushEnum(cache, "BitmapCacheOption", ["Default", "OnLoad", "None"], imaging);
            Append($"{variable}.CacheOption = {value};");
        }

        if (element.Attribute("CreateOptions") is { } options)
        {
            string value = BitmapCreateOptions(options);
            Append($"{variable}.CreateOptions = {value};");
        }
    }

    /// <summary>Compiles named or numeric bitmap creation flags.</summary>
    /// <param name="attribute">The option literal.</param>
    /// <returns>The qualified flags expression.</returns>
    private string BitmapCreateOptions(XamlAttribute attribute)
    {
        const string type = "global::System.Windows.Media.Imaging.BitmapCreateOptions";
        string value = attribute.Value.Trim();
        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
        {
            return $"({type}){number.ToString(CultureInfo.InvariantCulture)}";
        }

        string[] names = ["None", "PreservePixelFormat", "DelayCreation", "IgnoreColorProfile", "IgnoreImageCache"];
        var result = new List<string>();
        foreach (string part in value.Split(','))
        {
            string name = Array.Find(names, candidate => string.Equals(candidate, part.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? throw _syntax.Error(attribute, "Unsupported BitmapCreateOptions value.");

            result.Add($"{type}.{name}");
        }

        return string.Join(" | ", result);
    }

    /// <summary>Emits a literal decode dimension before bitmap initialization ends.</summary>
    /// <param name="element">The bitmap declaration.</param>
    /// <param name="variable">The bitmap variable.</param>
    /// <param name="name">The dimension property.</param>
    private void EmitBitmapDecodeSize(XamlElement element, string variable, string name)
    {
        if (element.Attribute(name) is not { } attribute)
        {
            return;
        }

        if (!int.TryParse(attribute.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int size))
        {
            throw _syntax.Error(attribute, "BitmapImage decode dimensions require integer literals.");
        }

        Append($"{variable}.{name} = {size.ToString(CultureInfo.InvariantCulture)};");
    }

    /// <summary>Compiles the supported image-brush layout values.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <returns>The typed value expression.</returns>
    private string ImageBrushValue(XamlAttribute attribute)
    {
        if (attribute.Value.StartsWith('{'))
        {
            throw _syntax.Error(attribute, "ImageBrush layout properties require literal values.");
        }

        return attribute.Name.LocalName switch
        {
            OpacityName => _values.Parse(attribute),
            "Stretch" => ImageBrushEnum(attribute, "Stretch", ["None", "Fill", "Uniform", "UniformToFill"]),
            "TileMode" => ImageBrushEnum(attribute, "TileMode", ["None", "FlipX", "FlipY", "FlipXY", "Tile"]),
            "ViewportUnits" or "ViewboxUnits" => ImageBrushEnum(attribute, "BrushMappingMode", ["Absolute", "RelativeToBoundingBox"]),
            "AlignmentX" => ImageBrushEnum(attribute, "AlignmentX", ["Left", "Center", "Right"]),
            "AlignmentY" => ImageBrushEnum(attribute, "AlignmentY", ["Top", "Center", "Bottom"]),
            "Viewport" or "Viewbox" => $"global::System.Windows.Rect.Parse({XamlSyntax.Quote(attribute.Value)})",
            _ => throw _syntax.Error(attribute, "Unsupported ImageBrush layout property."),
        };
    }

    /// <summary>Compiles a named or numeric media enumeration value.</summary>
    /// <param name="attribute">The source value.</param>
    /// <param name="type">The enum type name.</param>
    /// <param name="values">The names in numeric order.</param>
    /// <param name="typeNamespace">The qualified namespace containing the enum.</param>
    /// <returns>The qualified enum expression.</returns>
    private string ImageBrushEnum(XamlAttribute attribute, string type, string[] values, string typeNamespace = "global::System.Windows.Media")
    {
        string text = attribute.Value.Trim();
        foreach (string value in values)
        {
            if (string.Equals(value, text, StringComparison.OrdinalIgnoreCase))
            {
                return $"{typeNamespace}.{type}.{value}";
            }
        }

        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number) && number >= 0 && number < values.Length)
        {
            return $"{typeNamespace}.{type}.{values[number]}";
        }

        throw _syntax.Error(attribute, $"Unsupported {type} value.");
    }

    /// <summary>Emits a URI image source resolved against the compiled page.</summary>
    /// <param name="attribute">The image-source attribute.</param>
    /// <param name="variable">The brush variable.</param>
    private void EmitImageBrushUri(XamlAttribute attribute, string variable)
    {
        if (attribute.Value.Length == 0 || attribute.Value.StartsWith('{'))
        {
            throw _syntax.Error(attribute, "ImageBrush.ImageSource requires an image URI or ColorConvertedBitmap markup.");
        }

        string uri = $"new global::System.Uri({_emitter.ResourcePageUri(attribute)}, {XamlSyntax.Quote(attribute.Value)})";
        Append($"{variable}.ImageSource = global::System.Windows.Media.Imaging.BitmapFrame.Create({uri});");
    }

    /// <summary>Compiles a keyed Color value without changing it into a brush.</summary>
    /// <param name="element">The color declaration.</param>
    /// <returns>The parsed color expression.</returns>
    private string EmitColor(XamlElement element)
    {
        ValidateAttributes(element, []);
        if (element.HasElements)
        {
            throw _syntax.Error(element, "Color resources cannot contain elements.");
        }

        return $"global::System.Windows.Media.Color.Parse({XamlSyntax.Quote(element.Value.Trim())})";
    }

    /// <summary>Compiles a linear-gradient resource and its expression-bearing stop graph.</summary>
    /// <param name="element">The brush declaration.</param>
    /// <param name="dictionary">The live resource lookup expression.</param>
    /// <returns>The constructed brush variable.</returns>
    private string EmitLinearGradientBrush(XamlElement element, string dictionary)
    {
        ValidateAttributes(element, ["StartPoint", "EndPoint", "MappingMode", "SpreadMethod", "ColorInterpolationMode", OpacityName]);
        var variable = _emitter.NextVariable();
        Append($"var {variable} = new global::System.Windows.Media.LinearGradientBrush();");
        foreach (var attribute in element.Attributes())
        {
            if (attribute.Name.Namespace == XamlSyntax.Language)
            {
                continue;
            }

            var value = attribute.Name.LocalName switch
            {
                "StartPoint" or "EndPoint" => Point(attribute),
                "MappingMode" => EnumValue(attribute, "BrushMappingMode", ["RelativeToBoundingBox", "Absolute"]),
                "SpreadMethod" => EnumValue(attribute, "GradientSpreadMethod", ["Pad", "Reflect", "Repeat"]),
                "ColorInterpolationMode" => EnumValue(attribute, "ColorInterpolationMode", ["SRgbLinearInterpolation", "ScRgbLinearInterpolation"]),
                OpacityName => _values.Parse(attribute),
                _ => throw _syntax.Error(attribute, "Unsupported linear-gradient property."),
            };
            Append($"{variable}.{attribute.Name.LocalName} = {value};");
        }

        foreach (var child in element.Elements())
        {
            if (child.Name.LocalName == "LinearGradientBrush.GradientStops")
            {
                ValidateAttributes(child, []);
                foreach (var stop in child.Elements())
                {
                    EmitGradientStop(stop, variable, dictionary);
                }

                continue;
            }

            EmitGradientStop(child, variable, dictionary);
        }

        return variable;
    }

    /// <summary>Compiles a keyed DoubleAnimation with deterministic WPF timing literals.</summary>
    /// <param name="element">The animation declaration.</param>
    /// <returns>The constructed animation variable.</returns>
    private string EmitDoubleAnimation(XamlElement element)
    {
        ValidateAttributes(
            element,
            ["From", "To", "By", "BeginTime", "Duration", "FillBehavior", "RepeatBehavior", "AutoReverse", "SpeedRatio", "IsAdditive", "IsCumulative"]);
        if (element.HasElements)
        {
            throw _syntax.Error(element, "DoubleAnimation does not support property elements.");
        }

        var variable = _emitter.NextVariable();
        Append($"var {variable} = new global::System.Windows.Media.Animation.DoubleAnimation();");
        foreach (var attribute in element.Attributes())
        {
            if (attribute.Name.Namespace == XamlSyntax.Language)
            {
                continue;
            }

            var value = attribute.Name.LocalName switch
            {
                "From" or "To" or "By" => FiniteDouble(attribute),
                "BeginTime" => TimeSpanValue(attribute, allowNegative: true),
                "Duration" => DurationValue(attribute),
                "FillBehavior" => AnimationEnumValue(attribute, "FillBehavior", ["HoldEnd", "Stop"]),
                "RepeatBehavior" => RepeatBehaviorValue(attribute),
                "AutoReverse" or "IsAdditive" or "IsCumulative" => BooleanValue(attribute),
                "SpeedRatio" => PositiveDouble(attribute),
                _ => throw _syntax.Error(attribute, "Unsupported DoubleAnimation property."),
            };
            Append($"{variable}.{attribute.Name.LocalName} = {value};");
        }

        return variable;
    }

    /// <summary>Compiles one gradient stop, including local static and DynamicResource expressions.</summary>
    /// <param name="element">The stop declaration.</param>
    /// <param name="brush">The receiving brush variable.</param>
    /// <param name="dictionary">The captured resource lookup expression.</param>
    private void EmitGradientStop(XamlElement element, string brush, string dictionary)
    {
        if (element.Name.LocalName != "GradientStop")
        {
            throw _syntax.Error(element, "LinearGradientBrush requires GradientStop elements.");
        }

        ValidateAttributes(element, [ColorName, "Offset"]);
        if (element.HasElements)
        {
            throw _syntax.Error(element, "GradientStop does not support property elements.");
        }

        var variable = _emitter.NextVariable();
        Append($"var {variable} = new global::System.Windows.Media.GradientStop();");
        foreach (var attribute in element.Attributes())
        {
            if (attribute.Name.Namespace == XamlSyntax.Language)
            {
                continue;
            }

            EmitGradientStopValue(attribute, variable, dictionary);
        }

        Append($"{brush}.GradientStops.Add({variable});");
    }

    /// <summary>Compiles one literal or resource-backed stop property.</summary>
    /// <param name="attribute">The source property.</param>
    /// <param name="variable">The stop variable.</param>
    /// <param name="dictionary">The captured resource lookup expression.</param>
    private void EmitGradientStopValue(XamlAttribute attribute, string variable, string dictionary)
    {
        var property = attribute.Name.LocalName;
        var propertyIdentity = $"global::System.Windows.Media.GradientStop.{property}Property";
        if (attribute.Value.StartsWith(DynamicPrefix, StringComparison.Ordinal))
        {
            var key = MarkupKey(attribute, DynamicPrefix);
            Append($"{variable}.SetValue({propertyIdentity}, new global::System.Windows.DynamicResourceExtension({XamlSyntax.Quote(key)}).ProvideValue(null!));");
            return;
        }

        string value;
        if (attribute.Value.StartsWith(StaticPrefix, StringComparison.Ordinal))
        {
            var key = MarkupKey(attribute, StaticPrefix);
            var type = property == ColorName ? "global::System.Windows.Media.Color" : "double";
            value = $"({type}){dictionary}[{XamlSyntax.Quote(key)}]";
        }
        else
        {
            value = property == ColorName
                ? $"global::System.Windows.Media.Color.Parse({XamlSyntax.Quote(attribute.Value)})"
                : FiniteDouble(attribute);
        }

        Append($"{variable}.{property} = {value};");
    }

    /// <summary>Compiles a deferred setter resource key without looking up its value.</summary>
    /// <param name="setter">The namespace context.</param>
    /// <param name="attribute">The markup-bearing attribute.</param>
    /// <returns>The string or Type key expression.</returns>
    private string DynamicSetterKey(XamlElement setter, XamlAttribute attribute)
    {
        if (!attribute.Value.EndsWith('}'))
        {
            throw _syntax.Error(attribute, "Resource markup requires a closing brace.");
        }

        var key = attribute.Value[DynamicPrefix.Length..^1].Trim();
        const string KeyProperty = "ResourceKey";
        if (key.StartsWith(KeyProperty, StringComparison.Ordinal) &&
            key[KeyProperty.Length..].TrimStart().StartsWith('='))
        {
            key = key[(key.IndexOf('=') + 1)..].Trim();
        }

        return ResourceKeyExpression(setter, attribute, key);
    }

    /// <summary>Compiles a string or type resource key.</summary>
    /// <param name="setter">The namespace context.</param>
    /// <param name="attribute">The source attribute for diagnostics.</param>
    /// <param name="key">The key text.</param>
    /// <returns>The generated key expression.</returns>
    private string ResourceKeyExpression(XamlElement setter, XamlAttribute attribute, string key)
    {
        const string TypePrefix = "{x:Type ";
        if (key.StartsWith(TypePrefix, StringComparison.Ordinal) && key.EndsWith('}'))
        {
            var type = key[TypePrefix.Length..^1].Trim();
            if (IsResourceKeyType(setter, type))
            {
                return $"typeof({XamlTypes.ResolveType(setter, type)})";
            }

            throw _syntax.Error(attribute, "Resource markup requires a valid x:Type key.");
        }

        return key.Length != 0 && !key.Contains('{') && !key.Contains('}')
            ? XamlSyntax.Quote(key)
            : throw _syntax.Error(attribute, "Resource markup requires a string key or x:Type key.");
    }

    /// <summary>Parses a string-key resource markup extension.</summary>
    /// <param name="attribute">The markup-bearing attribute.</param>
    /// <param name="prefix">The expected extension prefix.</param>
    /// <returns>The resource key.</returns>
    private string MarkupKey(XamlAttribute attribute, string prefix)
    {
        if (!attribute.Value.EndsWith('}'))
        {
            throw _syntax.Error(attribute, "Resource markup requires a closing brace.");
        }

        var key = attribute.Value[prefix.Length..^1].Trim();
        return key.Length != 0 && !key.StartsWith('{')
            ? key
            : throw _syntax.Error(attribute, "Resource markup requires a string key.");
    }

    /// <summary>Compiles a finite two-component Point literal.</summary>
    /// <param name="attribute">The point attribute.</param>
    /// <returns>The Point construction expression.</returns>
    private string Point(XamlAttribute attribute)
    {
        var parts = attribute.Value.Split(',');
        if (parts.Length != 2)
        {
            throw _syntax.Error(attribute, "Expected two finite point components.");
        }

        return $"new global::System.Windows.Point({FiniteDouble(attribute, parts[0])}, {FiniteDouble(attribute, parts[1])})";
    }

    /// <summary>Compiles a defined media enumeration value.</summary>
    /// <param name="attribute">The enum attribute.</param>
    /// <param name="type">The media enum type name.</param>
    /// <param name="values">The accepted public names.</param>
    /// <returns>The qualified enum expression.</returns>
    private string EnumValue(XamlAttribute attribute, string type, string[] values) => values.Contains(attribute.Value, StringComparer.Ordinal)
        ? $"global::System.Windows.Media.{type}.{attribute.Value}"
        : throw _syntax.Error(attribute, $"Unsupported {type} value.");

    /// <summary>Compiles a defined animation enumeration value.</summary>
    /// <param name="attribute">The enum attribute.</param>
    /// <param name="type">The animation enum type name.</param>
    /// <param name="values">The accepted public names.</param>
    /// <returns>The qualified enum expression.</returns>
    private string AnimationEnumValue(XamlAttribute attribute, string type, string[] values) => values.Contains(attribute.Value, StringComparer.Ordinal)
        ? $"global::System.Windows.Media.Animation.{type}.{attribute.Value}"
        : throw _syntax.Error(attribute, $"Unsupported {type} value.");

    /// <summary>Compiles a strict Boolean literal.</summary>
    /// <param name="attribute">The Boolean attribute.</param>
    /// <returns>The lower-case C# literal.</returns>
    private string BooleanValue(XamlAttribute attribute)
    {
        if (!bool.TryParse(attribute.Value.Trim(), out var value))
        {
            throw _syntax.Error(attribute, "Expected True or False.");
        }

        return value ? "true" : "false";
    }

    /// <summary>Compiles an invariant nonnegative Duration literal.</summary>
    /// <param name="attribute">The duration attribute.</param>
    /// <returns>The Duration expression.</returns>
    private string DurationValue(XamlAttribute attribute)
    {
        var text = attribute.Value.Trim();
        return text is "Automatic" or "Forever"
            ? $"global::System.Windows.Duration.{text}"
            : $"new global::System.Windows.Duration({TimeSpanValue(attribute, allowNegative: false)})";
    }

    /// <summary>Compiles an invariant repeat count, duration, or Forever literal.</summary>
    /// <param name="attribute">The repeat attribute.</param>
    /// <returns>The RepeatBehavior expression.</returns>
    private string RepeatBehaviorValue(XamlAttribute attribute)
    {
        var text = attribute.Value.Trim();
        if (text == "Forever")
        {
            return "global::System.Windows.Media.Animation.RepeatBehavior.Forever";
        }

        if (text.EndsWith('x'))
        {
            var countText = text[..^1];
            if (!double.TryParse(countText, NumberStyles.Float, CultureInfo.InvariantCulture, out var count) || !double.IsFinite(count) || count < 0)
            {
                throw _syntax.Error(attribute, "RepeatBehavior count must be a finite nonnegative number followed by 'x'.");
            }

            return $"new global::System.Windows.Media.Animation.RepeatBehavior({count.ToString("R", CultureInfo.InvariantCulture)}d)";
        }

        return $"new global::System.Windows.Media.Animation.RepeatBehavior({TimeSpanValue(attribute, allowNegative: false)})";
    }

    /// <summary>Compiles a positive finite scalar.</summary>
    /// <param name="attribute">The scalar attribute.</param>
    /// <returns>The invariant C# literal.</returns>
    private string PositiveDouble(XamlAttribute attribute)
    {
        if (!double.TryParse(attribute.Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !double.IsFinite(value) || value <= 0)
        {
            throw _syntax.Error(attribute, "Expected a positive finite number.");
        }

        return $"{value.ToString("R", CultureInfo.InvariantCulture)}d";
    }

    /// <summary>Compiles a TimeSpan as stable ticks.</summary>
    /// <param name="attribute">The timespan attribute.</param>
    /// <param name="allowNegative">Whether negative values are accepted.</param>
    /// <returns>The invariant TimeSpan expression.</returns>
    private string TimeSpanValue(XamlAttribute attribute, bool allowNegative)
    {
        if (!TimeSpan.TryParse(attribute.Value.Trim(), CultureInfo.InvariantCulture, out var value) || (!allowNegative && value < TimeSpan.Zero))
        {
            throw _syntax.Error(attribute, "Expected a valid nonnegative TimeSpan.");
        }

        return $"global::System.TimeSpan.FromTicks({value.Ticks.ToString(CultureInfo.InvariantCulture)}L)";
    }

    /// <summary>Compiles a finite double literal.</summary>
    /// <param name="attribute">The source location.</param>
    /// <returns>The invariant double expression.</returns>
    private string FiniteDouble(XamlAttribute attribute) => FiniteDouble(attribute, attribute.Value);

    /// <summary>Compiles a finite double component.</summary>
    /// <param name="attribute">The source location.</param>
    /// <param name="text">The numeric text.</param>
    /// <returns>The invariant double expression.</returns>
    private string FiniteDouble(XamlAttribute attribute, string text)
    {
        if (!double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !double.IsFinite(value))
        {
            throw _syntax.Error(attribute, "Expected a finite number.");
        }

        return $"{value.ToString("R", CultureInfo.InvariantCulture)}d";
    }

    /// <summary>Compiles a XAML or CLR namespace string resource.</summary>
    /// <param name="element">The string declaration.</param>
    /// <returns>The string expression.</returns>
    private string EmitString(XamlElement element)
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
    private void ValidateNamespace(XamlElement element)
    {
        var expected = element.Name.LocalName == "String" ? XamlSyntax.Language.NamespaceName : "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        if (element.Name.NamespaceName == expected ||
            (element.Name.LocalName == "String" && element.Name.NamespaceName == "clr-namespace:System;assembly=mscorlib") ||
            GroupingElementEmitter.IsObject(element) ||
            (element.Name.NamespaceName.StartsWith("clr-namespace:", StringComparison.Ordinal) &&
             !IsBuiltInResource(element.Name.LocalName)))
        {
            return;
        }

        throw _syntax.Error(element, $"Unsupported resource namespace '{element.Name.NamespaceName}'.");
    }

    /// <summary>Appends an initialization statement.</summary>
    /// <param name="statement">The statement input.</param>
    private void Append(string statement) => _ = _emitter.Statements.AppendLine(statement);
}
