// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Emits object construction and property-element statements.</summary>
internal sealed partial class XamlEmitter
{
    /// <summary>The optional template target attribute.</summary>
    internal const string DataTypeAttribute = "DataType";

    /// <summary>The optional template target attribute.</summary>
    internal const string TargetTypeAttribute = "TargetType";

    /// <summary>The offset from the lexical scope count to its first outer lookup.</summary>
    private const int OuterLookupOffset = 2;

    /// <summary>The controls with a default Content property.</summary>
    private static readonly HashSet<string> ContentTypes =
    [
        with(comparer: StringComparer.Ordinal),
        "Window", "Page", "PageFunction", "Button", "ContentPresenter", "UserControl", "ContentControl", "Label", "CheckBox",
        "HeaderedContentControl", "GroupBox", "Expander", "RadioButton", "ScrollViewer", "ListBoxItem", "ComboBoxItem", "TabItem", "RepeatButton", "ToolTip",
    ];

    /// <summary>The properties accepting data-template or style resources.</summary>
    private static readonly HashSet<string> ResourceProperties =
    [
        with(comparer: StringComparer.Ordinal),
        "ItemTemplate", "ItemTemplateSelector", "ContentTemplate", "ContentTemplateSelector", "HeaderTemplate", "HeaderTemplateSelector", "HeaderStringFormat", "Style", "FocusVisualStyle",
    ];

    /// <summary>The controls with a default Header property.</summary>
    private static readonly HashSet<string> HeaderTypes =
    [
        with(comparer: StringComparer.Ordinal),
        "MenuItem", "HeaderedContentControl", "HeaderedItemsControl", "GroupBox", "Expander", "TabItem",
    ];

    /// <summary>The controls with a default Child property.</summary>
    private static readonly HashSet<string> ChildTypes =
    [
        with(comparer: StringComparer.Ordinal),
        "Popup", "Border", "Decorator", "AdornedElementPlaceholder",
    ];

    /// <summary>The panels whose children belong to their visual collection.</summary>
    private static readonly HashSet<string> PanelTypes =
    [
        with(comparer: StringComparer.Ordinal),
        "Grid", "StackPanel", "WrapPanel", "Canvas", "DockPanel", "UniformGrid",
    ];

    /// <summary>The controls whose child objects belong to their item collection.</summary>
    private static readonly HashSet<string> ItemTypes =
    [
        with(comparer: StringComparer.Ordinal),
        "Menu", "MenuItem", "ItemsControl", "HeaderedItemsControl", "ComboBox", "ListBox", "TabControl",
    ];

    /// <summary>The actual framework object variables providing ambient resources to scene descendants.</summary>
    private readonly Dictionary<XamlElement, string> _sceneScopes = [];

    /// <summary>The diagnostics for the source page.</summary>
    private readonly XamlSyntax _syntax;

    /// <summary>The attribute emitter sharing this page's output buffers.</summary>
    private readonly AttributeEmitter _attributes;

    /// <summary>The logical page path resolved beneath the published application content directory.</summary>
    private readonly string? _logicalPage;

    /// <summary>The next generated local identifier.</summary>
    private int _nextId;

    /// <summary>The next independent initialization local identifier.</summary>
    private int _nextInitializationId;

    /// <summary>Initializes a new instance of the <see cref="XamlEmitter"/> class.</summary>
    /// <param name="syntax">The source page diagnostics.</param>
    /// <param name="logicalPage">The optional published logical content path used as a relative media URI base.</param>
    internal XamlEmitter(XamlSyntax syntax, string? logicalPage = null)
        : this(syntax, logicalPage, false, true)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlEmitter"/> class with explicit page emission authority.</summary>
    /// <param name="syntax">The source page diagnostics.</param>
    /// <param name="logicalPage">The optional published logical content path.</param>
    /// <param name="pageNames">Whether this emission has an ordinary generated page name scope.</param>
    /// <param name="classFields">Whether generated statements belong to an instance with named fields.</param>
    /// <param name="pageAssembly">The assembly containing the page, when known.</param>
    internal XamlEmitter(XamlSyntax syntax, string? logicalPage, bool pageNames, bool classFields, string? pageAssembly = null)
    {
        _syntax = syntax;
        _logicalPage = logicalPage;
        _attributes = new(syntax, Statements, Fields, DeferredStatements, classFields) { LogicalPage = logicalPage, PageAssembly = pageAssembly };
        if (!pageNames)
        {
            return;
        }

        _attributes.PageNameScope = "rpfPageNameScope";
        _ = Statements.AppendLine("var rpfPageNameScopeOwner = (object)this as global::System.Windows.DependencyObject;");
        _ = Statements.AppendLine(
            "var rpfPageNameScope = rpfPageNameScopeOwner is null ? null : " +
            "global::System.Windows.NameScope.GetNameScope(rpfPageNameScopeOwner);");
        _ = Statements.AppendLine("if (rpfPageNameScopeOwner is not null && rpfPageNameScope is null)");
        _ = Statements.AppendLine("{");
        _ = Statements.AppendLine("    rpfPageNameScope = new global::System.Windows.NameScope();");
        _ = Statements.AppendLine("    global::System.Windows.NameScope.SetNameScope(rpfPageNameScopeOwner, rpfPageNameScope);");
        _ = Statements.AppendLine("}");
    }

    /// <summary>Gets initialization statements in source traversal order.</summary>
    internal StringBuilder Statements { get; } = new();

    /// <summary>Gets assignments requiring an attached visual tree.</summary>
    internal StringBuilder DeferredStatements { get; } = new();

    /// <summary>Gets whether this emission may assign named class fields.</summary>
    internal bool GeneratesClassFields => _attributes.GeneratesClassFields;

    /// <summary>Gets whether generated source requires custom-control literal conversion support.</summary>
    internal bool UsesCustomLiteralConverter => _attributes.UsesCustomLiteralConverter;

    /// <summary>Gets or sets the explicitly owned page scope, temporarily absent during resource emission.</summary>
    internal string? PageNameScope
    {
        get => _attributes.PageNameScope;
        set => _attributes.PageNameScope = value;
    }

    /// <summary>Gets or sets the dictionary captured by a template factory.</summary>
    internal string? ResourceLookup
    {
        get => _attributes.ResourceLookup;
        set => _attributes.ResourceLookup = value;
    }

    /// <summary>Gets fields for named source elements.</summary>
    internal StringBuilder Fields { get; } = new();

    /// <summary>Resolves a source element type.</summary>
    /// <param name="element">The source element.</param>
    /// <returns>The qualified type.</returns>
    internal static string Resolve(XamlElement element) => XamlTypes.Resolve(element);

    /// <summary>Resolves a source type reference.</summary>
    /// <param name="element">The namespace context.</param>
    /// <param name="value">The reference.</param>
    /// <returns>The qualified type.</returns>
    internal static string ResolveType(XamlElement element, string value) => XamlTypes.ResolveType(element, value);

    /// <summary>Emits color-converted image markup for an ImageBrush resource.</summary>
    /// <param name="attribute">The image-source attribute.</param>
    /// <param name="variable">The brush variable.</param>
    /// <param name="resourceLookup">The resource lookup with a key placeholder.</param>
    /// <param name="deferResource">Whether to defer the lookup until the owner is attached.</param>
    /// <returns>Whether the extension was recognized.</returns>
    internal bool EmitColorBitmapBrush(XamlAttribute attribute, string variable, string resourceLookup, bool deferResource) =>
        _attributes.EmitColorBitmapBrush(attribute, variable, resourceLookup, deferResource);

    /// <summary>Builds the compiled page URI for a resource attribute.</summary>
    /// <param name="attribute">The resource attribute.</param>
    /// <returns>The generated URI expression.</returns>
    internal string ResourcePageUri(XamlAttribute attribute) => _attributes.PageUriExpression(attribute);

    /// <summary>Emits an element and its children, returning its C# variable.</summary>
    /// <param name="element">The visual element to emit.</param>
    /// <param name="existing">An existing instance name, or null to create an instance.</param>
    /// <param name="template">True when traversing a template factory.</param>
    /// <param name="attach">Optional template child admission emitted around initialization.</param>
    /// <returns>The generated or existing C# variable.</returns>
    internal string Emit(XamlElement element, string? existing, bool template, Action<string>? attach = null)
    {
        if (TryEmitGroupingObject(element, existing, out var groupingObject))
        {
            attach?.Invoke(groupingObject);
            return groupingObject;
        }

        string type;
        try
        {
            type = Resolve(element);
        }
        catch (InvalidDataException exception)
        {
            throw _syntax.Error(element, exception.Message);
        }

        ValidateConstructible(element);

        var variable = existing ?? NextVariable();
        if (existing is null)
        {
            _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"var {variable} = new {type}();");
        }

        var initialization = BeginInitialization(variable);
        var earlyAttachment = BeginTemplateAttachment(variable, initialization, attach);

        InitializeContext(element, variable, type);

        if (element.Name.LocalName == "ResourceDictionary")
        {
            new ResourceEmitter(_syntax, this).EmitDictionary(element, variable);
            EndInitialization(initialization);
            EndTemplateAttachment(variable, earlyAttachment, attach);
            return variable;
        }

        foreach (var resources in element.Elements())
        {
            if (resources.Name.LocalName.EndsWith(".Resources", StringComparison.Ordinal))
            {
                EmitProperty(resources, variable, template);
            }
        }

        foreach (var attribute in element.Attributes())
        {
            if (!EmitSpecializedAttribute(element, attribute, variable, template))
            {
                _attributes.Emit(element, attribute, type, variable, template);
            }
        }

        EmitChildren(element, variable, template);
        ValidateText(element);
        EndInitialization(initialization);
        EndTemplateAttachment(variable, earlyAttachment, attach);
        return variable;
    }

    /// <summary>Finds a real framework ancestor for scene resource lookups or page name registration.</summary>
    /// <param name="element">The scene declaration.</param>
    /// <param name="root">Whether to choose the outermost scope for page names.</param>
    /// <returns>The actual ancestor variable or null.</returns>
    internal string? SceneScope(XamlElement element, bool root = false)
    {
        string? selected = null;
        for (var ancestor = element; ancestor is not null; ancestor = ancestor.Parent)
        {
            if (!_sceneScopes.TryGetValue(ancestor, out var variable))
            {
                continue;
            }

            selected = variable;
            if (!root)
            {
                return selected;
            }
        }

        return selected;
    }

    /// <summary>Builds lexical framework resource lookups before generated ancestors have been attached to the visual tree.</summary>
    /// <param name="element">The scene declaration.</param>
    /// <param name="key">The quoted string resource key.</param>
    /// <returns>The actual resource lookup expression or null without a framework scope.</returns>
    internal string? SceneLookup(XamlElement element, string key)
    {
        List<string> scopes = [];
        for (var ancestor = element; ancestor is not null; ancestor = ancestor.Parent)
        {
            if (_sceneScopes.TryGetValue(ancestor, out var variable))
            {
                scopes.Add(variable);
            }
        }

        if (scopes.Count == 0)
        {
            return null;
        }

        var lookup = $"{scopes[^1]}.FindResource({key})";
        for (var index = scopes.Count - OuterLookupOffset; index >= 0; index--)
        {
            var value = NextVariable();
            lookup = $"{scopes[index]}.Resources.TryGetValue({key}, out var {value}) ? {value} : ({lookup})";
        }

        return lookup;
    }

    /// <summary>Produces a unique local identifier within the page.</summary>
    /// <returns>The generated local variable name.</returns>
    internal string NextVariable()
    {
        var variable = $"rpf{_nextId.ToString(CultureInfo.InvariantCulture)}";
        _nextId++;
        return variable;
    }

    /// <summary>Compiles a resource or template property.</summary>
    /// <param name="child">The property element.</param>
    /// <param name="variable">The owning C# variable.</param>
    /// <param name="template">Whether the property belongs to a template factory.</param>
    internal void EmitProperty(XamlElement child, string variable, bool template)
    {
        const string UnsupportedProperty = "Unsupported property element.";
        ValidatePropertyAttributes(child);
        if (EmitEarlyProperty(child, variable, template))
        {
            return;
        }

        var property = child.Name.LocalName.Split('.')[1];

        if (property == "InputScope")
        {
            var scope = EmitInputScopeObject(_syntax.SingleChild(child, UnsupportedProperty));
            var method = template ? "SetTemplateValue" : "SetValue";
            _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"{variable}.{method}(global::System.Windows.Input.InputMethod.InputScopeProperty, {scope});");
            return;
        }

        if (EmitGridDefinitions(child, variable, property, template))
        {
            return;
        }

        if (EmitItemCollection(child, variable, template))
        {
            return;
        }

        if (IsContentProperty(child.Name.LocalName))
        {
            EmitAttachedChild(_syntax.SingleChild(child, UnsupportedProperty), template, content => $"{variable}.{property} = {content};");
            return;
        }

        if (property == "Resources")
        {
            EmitResourcesProperty(child, variable);
            return;
        }

        if (ResourceProperties.Contains(property))
        {
            var resource = new ResourceEmitter(_syntax, this).EmitValue(
                _syntax.SingleChild(child, UnsupportedProperty),
                $"{variable}.Resources");
            _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"{variable}.{property} = {resource};");
            return;
        }

        if (EmitSpecialObjectProperty(child, variable, property, template))
        {
            return;
        }

        EmitTemplateProperty(child, variable, property, UnsupportedProperty);
    }

    /// <summary>Emits a Binding object used as a keyed resource.</summary>
    /// <param name="binding">The Binding resource declaration.</param>
    /// <param name="dictionary">The resource dictionary lookup expression.</param>
    /// <returns>The generated Binding variable.</returns>
    internal string EmitBindingResource(XamlElement binding, string dictionary) =>
        new BindingElementEmitter(_syntax, this).EmitObject(binding, $"{dictionary}[{{0}}]", allowKey: true, template: false);

    /// <summary>Emits a PriorityBinding object used as a keyed resource.</summary>
    /// <param name="binding">The PriorityBinding resource declaration.</param>
    /// <param name="dictionary">The owning dictionary lookup.</param>
    /// <returns>The generated PriorityBinding variable.</returns>
    internal string EmitPriorityBindingResource(XamlElement binding, string dictionary) =>
        new PriorityBindingElementEmitter(_syntax, this).EmitObject(binding, $"{dictionary}[{{0}}]", allowKey: true, template: false);

    /// <summary>Emits a MultiBinding object used as a keyed resource.</summary>
    /// <param name="binding">The MultiBinding resource declaration.</param>
    /// <param name="dictionary">The resource dictionary lookup expression.</param>
    /// <returns>The generated MultiBinding variable.</returns>
    internal string EmitMultiBindingResource(XamlElement binding, string dictionary) =>
        new MultiBindingElementEmitter(_syntax, this).EmitObject(binding, $"{dictionary}[{{0}}]", allowKey: true, template: false);

    /// <summary>Captures the nearest declared framework resources for a nonvisual grouping object.</summary>
    /// <param name="element">The grouping declaration.</param>
    /// <returns>The dictionary expression used by its resource values.</returns>
    internal string SceneResourceDictionary(XamlElement element) => SceneScope(element) is { } scope ? $"{scope}.Resources" : "this.Resources";

    /// <summary>Builds a category or phrase value with WPF's distinct text policy.</summary>
    /// <param name="item">The source item.</param>
    /// <param name="literal">The explicit property value, if any.</param>
    /// <param name="names">Whether this item is a category.</param>
    /// <returns>The generated construction expression.</returns>
    private static string InputScopeItemValue(XamlElement item, string? literal, bool names)
    {
        if (names)
        {
            return literal is null
                ? "new global::System.Windows.Input.InputScopeName()"
                : $"new global::System.Windows.Input.InputScopeNameConverter().ConvertFromInvariantString({XamlSyntax.Quote(literal)})!";
        }

        var text = literal is null && string.IsNullOrWhiteSpace(item.Value) ? "null" : XamlSyntax.Quote(literal ?? item.Value);
        return $"new global::System.Windows.Input.InputScopePhrase {{ Name = {text} }}";
    }

    /// <summary>Checks content hosts.</summary>
    /// <param name="name">The name value.</param>
    /// <returns>The computed result.</returns>
    private static bool IsContent(string name) => ContentTypes.Contains(name);

    /// <summary>Checks explicit content properties on supported content hosts.</summary>
    /// <param name="name">The owner-qualified property element name.</param>
    /// <returns>Whether the property hosts one content visual.</returns>
    private static bool IsContentProperty(string name)
    {
        var parts = name.Split('.');
        return parts[1] switch
        {
            "Header" => HeaderTypes.Contains(parts[0]),
            "ToolTip" => true,
            _ => false,
        };
    }

    /// <summary>Identifies the supported inline image-brush owners.</summary>
    /// <param name="name">The owner-qualified property name.</param>
    /// <returns>The owner name, or null when unsupported.</returns>
    private static string? InlineImageBrushOwner(string name) => name switch
    {
        "Border.Background" or "Border.BorderBrush" => "Border",
        "Grid.Background" => "Grid",
        "StackPanel.Background" => "StackPanel",
        "Canvas.Background" => "Canvas",
        "DockPanel.Background" => "DockPanel",
        "WrapPanel.Background" => "WrapPanel",
        "UniformGrid.Background" => "UniformGrid",
        "Panel.Background" => "Panel",
        "Button.Background" or "Button.BorderBrush" => "Button",
        _ => InlineImageBrushControlOwner(name),
    };

    /// <summary>Identifies additional supported control brush owners.</summary>
    /// <param name="name">The owner-qualified property name.</param>
    /// <returns>The owner name, or null when unsupported.</returns>
    private static string? InlineImageBrushControlOwner(string name) => name switch
    {
        "CheckBox.Background" or "CheckBox.BorderBrush" => "CheckBox",
        "TextBox.Background" or "TextBox.BorderBrush" => "TextBox",
        "ComboBox.Background" or "ComboBox.BorderBrush" => "ComboBox",
        "Slider.Background" or "Slider.BorderBrush" => "Slider",
        "ProgressBar.Background" or "ProgressBar.BorderBrush" => "ProgressBar",
        "Label.Background" or "Label.BorderBrush" => "Label",
        "Control.Background" or "Control.BorderBrush" => "Control",
        "TextBlock.Background" => "TextBlock",
        _ => InlineImageBrushForegroundOwner(name),
    };

    /// <summary>Identifies supported text and control foreground owners.</summary>
    /// <param name="name">The owner-qualified property name.</param>
    /// <returns>The owner name, or null when unsupported.</returns>
    private static string? InlineImageBrushForegroundOwner(string name)
    {
        const string suffix = ".Foreground";
        if (!name.EndsWith(suffix, StringComparison.Ordinal))
        {
            return null;
        }

        string owner = name[..^suffix.Length];
        return owner is "TextBlock" or "Control" || IsInlineImageBrushControl(owner) ? owner : null;
    }

    /// <summary>Checks whether a control supports the inline image-brush forms.</summary>
    /// <param name="name">The presentation element name.</param>
    /// <returns>Whether the element is a supported control.</returns>
    private static bool IsInlineImageBrushControl(string name) =>
        name is "Button" or "CheckBox" or "TextBox" or "ComboBox" or "Slider" or "ProgressBar" or "Label";

    /// <summary>Checks whether the property owner is the element or a supported base class.</summary>
    /// <param name="owner">The declaring property owner.</param>
    /// <param name="parent">The containing element.</param>
    /// <returns>Whether the property may be assigned to the element.</returns>
    private static bool IsInlineImageBrushParent(string owner, XamlElement? parent)
    {
        if (parent is null || parent.Name.NamespaceName != XamlTypes.PresentationNamespace)
        {
            return false;
        }

        return owner switch
        {
            "Panel" => PanelTypes.Contains(parent.Name.LocalName),
            "Control" => IsInlineImageBrushControl(parent.Name.LocalName),
            _ => parent.Name.LocalName == owner,
        };
    }

    /// <summary>Checks both supported attribute spellings of an Image source.</summary>
    /// <param name="image">The owning image.</param>
    /// <returns>Whether the source has already been assigned.</returns>
    private static bool HasImageSourceAttribute(XamlElement image) =>
        image.Attribute("Source") is not null || image.Attribute("Image.Source") is not null;

    /// <summary>Builds a managed input hint without treating its category and phrase lists as visual children.</summary>
    /// <param name="element">The input scope object.</param>
    /// <returns>The generated scope variable.</returns>
    private string EmitInputScopeObject(XamlElement element)
    {
        if (element.Name != XamlName.Get("InputScope", XamlTypes.PresentationNamespace))
        {
            throw _syntax.Error(element, "Expected an InputScope object.");
        }

        var scope = NextVariable();
        _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"var {scope} = new global::System.Windows.Input.InputScope();");
        EmitInputScopeAttributes(element, scope);
        foreach (var collection in element.Elements())
        {
            EmitInputScopeCollection(collection, scope);
        }

        return scope;
    }

    /// <summary>Emits the two managed pattern hints.</summary>
    /// <param name="element">The input scope declaration.</param>
    /// <param name="scope">The generated scope variable.</param>
    private void EmitInputScopeAttributes(XamlElement element, string scope)
    {
        foreach (var attribute in element.Attributes())
        {
            if (attribute.Name.Namespace != XamlNamespace.None || attribute.Name.LocalName is not ("RegularExpression" or "SrgsMarkup"))
            {
                throw _syntax.Error(attribute, "Unsupported InputScope attribute.");
            }

            _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"{scope}.{attribute.Name.LocalName} = {XamlSyntax.Quote(attribute.Value)};");
        }
    }

    /// <summary>Emits a category or phrase collection.</summary>
    /// <param name="collection">The collection declaration.</param>
    /// <param name="scope">The generated scope variable.</param>
    private void EmitInputScopeCollection(XamlElement collection, string scope)
    {
        var names = collection.Name == XamlName.Get("InputScope.Names", XamlTypes.PresentationNamespace);
        if (!names && collection.Name != XamlName.Get("InputScope.PhraseList", XamlTypes.PresentationNamespace))
        {
            throw _syntax.Error(collection, "Unsupported InputScope collection.");
        }

        ValidatePropertyAttributes(collection);
        foreach (var item in collection.Elements())
        {
            EmitInputScopeItem(item, scope, names);
        }
    }

    /// <summary>Builds one category or phrase in an explicitly declared input scope list.</summary>
    /// <param name="item">The list item.</param>
    /// <param name="scope">The owning scope variable.</param>
    /// <param name="names">Whether this list contains categories.</param>
    private void EmitInputScopeItem(XamlElement item, string scope, bool names)
    {
        var type = names ? "InputScopeName" : "InputScopePhrase";
        var property = names ? "NameValue" : "Name";
        if (item.Name != XamlName.Get(type, XamlTypes.PresentationNamespace) || item.HasElements)
        {
            throw _syntax.Error(item, "Unsupported InputScope item.");
        }

        foreach (var attribute in item.Attributes())
        {
            if (attribute.Name != property)
            {
                throw _syntax.Error(attribute, "Unsupported InputScope item attribute.");
            }
        }

        var literal = item.Attribute(property)?.Value;
        var value = InputScopeItemValue(item, literal, names);
        var collection = names ? "Names" : "PhraseList";
        _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"_ = {scope}.{collection}.Add({value});");
    }

    /// <summary>Emits an eligible nonvisual grouping object.</summary>
    /// <param name="element">The object declaration.</param>
    /// <param name="existing">The optional existing object expression.</param>
    /// <param name="result">The emitted grouping object variable.</param>
    /// <returns>Whether grouping-object emission handled the declaration.</returns>
    private bool TryEmitGroupingObject(XamlElement element, string? existing, out string result)
    {
        if (existing is not null || !GroupingElementEmitter.IsObject(element))
        {
            result = string.Empty;
            return false;
        }

        result = new GroupingElementEmitter(_syntax, this).EmitObject(
            element,
            ResourceLookup ?? SceneResourceDictionary(element),
            allowKey: false,
            useSceneLookup: ResourceLookup is null);
        return true;
    }

    /// <summary>Dispatches specialized property emitters before the general property path.</summary>
    /// <param name="child">The property declaration.</param>
    /// <param name="variable">The owning variable.</param>
    /// <param name="template">Whether emission occurs within a template factory.</param>
    /// <returns>Whether a specialized emitter handled the property.</returns>
    private bool EmitEarlyProperty(XamlElement child, string variable, bool template) =>
        new GroupingElementEmitter(_syntax, this).EmitProperty(child, variable) ||
        EmitSpecializedProperty(child, variable, template);

    /// <summary>Emits a resource dictionary property with initialization cleanup when it is populated.</summary>
    /// <param name="child">The resource property declaration.</param>
    /// <param name="variable">The owning variable.</param>
    private void EmitResourcesProperty(XamlElement child, string variable)
    {
        var resources = new ResourceEmitter(_syntax, this);
        var lookup = $"{variable}.Resources";
        if (!ResourceEmitter.HasDictionaryPopulation(child))
        {
            resources.EmitDictionary(child, lookup);
            return;
        }

        // Only population captures this target; deferred and factory resource reads retain their live expression.
        var target = $"rpfResourceTarget{_nextInitializationId.ToString(CultureInfo.InvariantCulture)}";
        _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"var {target} = {lookup};");
        var initialization = BeginInitialization(target);
        resources.EmitDictionary(child, target, lookup);
        EndInitialization(initialization);
    }

    /// <summary>Emits a control-template property after validating its child declaration.</summary>
    /// <param name="child">The template property declaration.</param>
    /// <param name="variable">The owning variable.</param>
    /// <param name="property">The unqualified property name.</param>
    /// <param name="diagnostic">The diagnostic used for unsupported declarations.</param>
    private void EmitTemplateProperty(XamlElement child, string variable, string property, string diagnostic)
    {
        if (property != "Template")
        {
            throw _syntax.Error(child, diagnostic);
        }

        var controlTemplate = _syntax.SingleChild(child, diagnostic);
        if (controlTemplate.Name.LocalName != "ControlTemplate")
        {
            throw _syntax.Error(child, diagnostic);
        }

        var value = new ResourceEmitter(_syntax, this).EmitValue(controlTemplate, $"{variable}.Resources");
        _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"{variable}.Template = {value};");
    }

    /// <summary>Emits supported specialized object properties.</summary>
    /// <param name="propertyElement">The property declaration.</param>
    /// <param name="variable">The owner variable.</param>
    /// <param name="property">The unqualified property name.</param>
    /// <param name="template">Whether the owner belongs to a template.</param>
    /// <returns>Whether the property was handled.</returns>
    private bool EmitSpecialObjectProperty(XamlElement propertyElement, string variable, string property, bool template) =>
        EmitInlineBitmapImage(propertyElement, variable, template) ||
        EmitInlineImageBrush(propertyElement, variable, property, template) || EmitCompiledObjectProperty(propertyElement, variable, template);

    /// <summary>Emits a BitmapImage assigned through an Image.Source property element.</summary>
    /// <param name="propertyElement">The source property declaration.</param>
    /// <param name="variable">The owning image variable.</param>
    /// <param name="template">Whether the image belongs to a template.</param>
    /// <returns>Whether the property was handled.</returns>
    private bool EmitInlineBitmapImage(XamlElement propertyElement, string variable, bool template)
    {
        var parent = propertyElement.Parent;
        if (propertyElement.Name != XamlName.Get("Image.Source", XamlTypes.PresentationNamespace) ||
            parent is null || parent.Name != XamlName.Get("Image", XamlTypes.PresentationNamespace))
        {
            return false;
        }

        var children = propertyElement.Elements();
        if (children.Length != 1 || children[0].Name != XamlName.Get("BitmapImage", XamlTypes.PresentationNamespace))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(propertyElement.Value) || children[0].Attribute(XamlSyntax.Language + "Key") is not null ||
            HasImageSourceAttribute(parent))
        {
            throw _syntax.Error(propertyElement, "Image.Source requires one unkeyed bitmap and cannot be assigned twice.");
        }

        var bitmap = new ResourceEmitter(_syntax, this).EmitValue(children[0], $"{variable}.Resources");
        string assignment = template
            ? $"{variable}.SetTemplateValue(global::System.Windows.Controls.Image.SourceProperty, {bitmap});"
            : $"{variable}.Source = {bitmap};";
        _ = Statements.AppendLine(assignment);
        return true;
    }

    /// <summary>Emits an inline ImageBrush assigned to a supported brush property.</summary>
    /// <param name="propertyElement">The property declaration.</param>
    /// <param name="variable">The owner variable.</param>
    /// <param name="property">The unqualified property name.</param>
    /// <param name="template">Whether the owner is part of a template.</param>
    /// <returns>Whether the property was handled.</returns>
    private bool EmitInlineImageBrush(XamlElement propertyElement, string variable, string property, bool template)
    {
        string? owner = InlineImageBrushOwner(propertyElement.Name.LocalName);
        if (propertyElement.Name.NamespaceName != XamlTypes.PresentationNamespace ||
            owner is null || !IsInlineImageBrushParent(owner, propertyElement.Parent))
        {
            return false;
        }

        var children = propertyElement.Elements();
        if (children.Length != 1 || children[0].Name != XamlName.Get("ImageBrush", XamlTypes.PresentationNamespace))
        {
            return false;
        }

        if (ResourceEmitter.HasImageBrushDirectText(propertyElement))
        {
            throw _syntax.Error(propertyElement, "An inline brush property cannot contain text.");
        }

        var child = _syntax.SingleChild(propertyElement, "An inline brush property requires exactly one ImageBrush.");
        var brush = new ResourceEmitter(_syntax, this, variable, template).EmitValue(child, $"{variable}.Resources");
        string ownerType = owner == "UniformGrid" ? "global::System.Windows.Controls.Primitives.UniformGrid" : $"global::System.Windows.Controls.{owner}";
        string assignment = template
            ? $"{variable}.SetTemplateValue({ownerType}.{property}Property, {brush});"
            : $"{variable}.{property} = {brush};";
        _ = Statements.AppendLine(assignment);
        return true;
    }

    /// <summary>Rejects property-element writes to the computed header state.</summary>
    /// <param name="child">The original source property element.</param>
    private void ValidateHeaderedItemsProperty(XamlElement child)
    {
        if (child.Name.LocalName != "HeaderedItemsControl.HasHeader")
        {
            return;
        }

        throw _syntax.Error(child, "HasHeader is read-only.");
    }

    /// <summary>Rejects abstract scene construction before generating object initialization.</summary>
    /// <param name="element">The source object declaration.</param>
    private void ValidateConstructible(XamlElement element)
    {
        if (!SceneTypes.IsScene(element) || !SceneTypes.IsAbstract(element.Name.LocalName))
        {
            return;
        }

        throw _syntax.Error(element, "Abstract scene types cannot be constructed.");
    }

    /// <summary>Records actual framework resource scopes and initializes relative media contexts before source assignments.</summary>
    /// <param name="element">The object declaration.</param>
    /// <param name="variable">The constructed object variable.</param>
    /// <param name="type">The resolved runtime type.</param>
    private void InitializeContext(XamlElement element, string variable, string type)
    {
        if ((!SceneTypes.IsScene(element) || element.Name.LocalName == SceneTypes.ViewportType) &&
            (type.StartsWith("global::System.Windows.Controls.", StringComparison.Ordinal) || element.Name.LocalName is "Window" or "PageFunction"))
        {
            _sceneScopes[element] = variable;
        }

        if (type != "global::System.Windows.Controls.MediaElement" || _logicalPage is null)
        {
            return;
        }

        var context = $"((global::System.Windows.Markup.IUriContext){variable}).BaseUri";
        var path = $"global::System.IO.Path.Combine(global::System.AppContext.BaseDirectory, {XamlSyntax.Quote(_logicalPage)})";
        _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"{context} = new global::System.Uri(global::System.IO.Path.GetFullPath({path}));");
    }

    /// <summary>Preserves property-element attribute diagnostics before specialized scene or document emission.</summary>
    /// <param name="child">The source property node.</param>
    private void ValidatePropertyAttributes(XamlElement child)
    {
        _syntax.RejectAttributes(child, "Property elements do not support attributes.");
    }

    /// <summary>Emits owned grid definition collections.</summary>
    /// <param name="child">The property element.</param>
    /// <param name="variable">The owning variable.</param>
    /// <param name="property">The collection name.</param>
    /// <param name="template">Whether this belongs to a template.</param>
    /// <returns>Whether definitions were emitted.</returns>
    private bool EmitGridDefinitions(XamlElement child, string variable, string property, bool template)
    {
        if (child.Name.LocalName is not ("Grid.RowDefinitions" or "Grid.ColumnDefinitions"))
        {
            return false;
        }

        var expected = property == "RowDefinitions" ? "RowDefinition" : "ColumnDefinition";
        foreach (var definition in child.Elements())
        {
            if (definition.Name.LocalName != expected)
            {
                throw _syntax.Error(definition, "Grid definitions require the corresponding definition type.");
            }

            var nested = Emit(definition, null, template);
            _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"{variable}.{property}.Add({nested});");
        }

        return true;
    }

    /// <summary>Emits explicit item collections on supported items controls.</summary>
    /// <param name="element">The owner-qualified collection declaration.</param>
    /// <param name="variable">The collection's owning visual.</param>
    /// <param name="template">Whether the items belong to a template.</param>
    /// <returns>Whether an item collection was emitted.</returns>
    private bool EmitItemCollection(XamlElement element, string variable, bool template)
    {
        var parts = element.Name.LocalName.Split('.');
        if (parts[1] != "Items" || !ItemTypes.Contains(parts[0]))
        {
            return false;
        }

        EmitItemNodes(element, variable, template);
        return true;
    }

    /// <summary>Emits child visuals and supported property elements.</summary>
    /// <param name="element">The containing visual.</param>
    /// <param name="variable">The containing C# variable.</param>
    /// <param name="template">True inside a template factory.</param>
    private void EmitChildren(XamlElement element, string variable, bool template)
    {
        ValidateChildAssignments(element);
        ValidateContentAssignments(element);
        if (EmitMarkupChildren(element, variable, template))
        {
            return;
        }

        if (ItemTypes.Contains(element.Name.LocalName))
        {
            ValidateItemAssignments(element);
            EmitItemNodes(element, variable, template);
            return;
        }

        if (new SceneEmitter(_syntax, this).EmitChildren(element, variable, template))
        {
            return;
        }

        if (new DocumentEmitter(_syntax, this).EmitChildren(element, variable, template))
        {
            return;
        }

        foreach (var child in element.Elements())
        {
            if (child.Name.LocalName.EndsWith(".Resources", StringComparison.Ordinal))
            {
                continue;
            }

            if (child.Name.LocalName.Contains('.', StringComparison.Ordinal))
            {
                EmitProperty(child, variable, template);
                continue;
            }

            var member = GetChildMember(element.Name.LocalName, child);
            var discard = member == "Items.Add" ? "_ = " : string.Empty;
            EmitAttachedChild(child, template, nested => member.EndsWith(".Add", StringComparison.Ordinal)
                ? $"{discard}{variable}.{member}({nested});"
                : $"{variable}.{member} = {nested};");
        }
    }

    /// <summary>Resolves the collection or content property for a child.</summary>
    /// <param name="parentName">The parent element type.</param>
    /// <param name="child">The child element.</param>
    /// <returns>The target member.</returns>
    private string GetChildMember(string parentName, XamlElement child)
    {
        if (PanelTypes.Contains(parentName))
        {
            return "Children.Add";
        }

        if (ChildTypes.Contains(parentName))
        {
            return "Child";
        }

        if (ItemTypes.Contains(parentName))
        {
            return "Items.Add";
        }

        return IsContent(parentName) ? "Content" : throw _syntax.Error(child, "This element cannot contain children.");
    }

    /// <summary>Rejects non-whitespace text content.</summary>
    /// <param name="element">The visual being validated.</param>
    private void ValidateText(XamlElement element)
    {
        if (XamlTypes.IsCustomClrElement(element) || IsCanonicalContentMarkupOwner(element) || ItemTypes.Contains(element.Name.LocalName) || DocumentEmitter.AllowsText(element.Name.LocalName) ||
            (SceneTypes.IsScene(element) && SceneTypes.AllowsText(element.Name.LocalName)))
        {
            return;
        }

        foreach (var node in element.Nodes())
        {
            if (node is XamlText text && !string.IsNullOrWhiteSpace(text.Value))
            {
                throw _syntax.Error(element, "Text nodes require an explicit Text or Content attribute.");
            }
        }
    }
}
