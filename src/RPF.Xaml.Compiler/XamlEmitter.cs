// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Emits object construction and property-element statements.</summary>
internal sealed class XamlEmitter
{
    /// <summary>The optional template target attribute.</summary>
    internal const string TargetTypeAttribute = "TargetType";

    /// <summary>The controls with a default Content property.</summary>
    private static readonly HashSet<string> ContentTypes =
    [
        with(comparer: StringComparer.Ordinal),
        "Window", "Button", "ContentPresenter", "UserControl", "ContentControl", "Label", "CheckBox",
        "HeaderedContentControl", "GroupBox", "Expander", "RadioButton", "ScrollViewer", "ListBoxItem", "TabItem", "RepeatButton", "ToolTip",
    ];

    /// <summary>The properties accepting data-template or style resources.</summary>
    private static readonly HashSet<string> ResourceProperties =
    [
        with(comparer: StringComparer.Ordinal),
        "ItemTemplate", "ContentTemplate", "HeaderTemplate", "Style",
    ];

    /// <summary>The controls with a default Header property.</summary>
    private static readonly HashSet<string> HeaderTypes =
    [
        with(comparer: StringComparer.Ordinal),
        "HeaderedContentControl", "GroupBox", "Expander", "TabItem",
    ];

    /// <summary>The controls with a default Child property.</summary>
    private static readonly HashSet<string> ChildTypes =
    [
        with(comparer: StringComparer.Ordinal),
        "Popup", "Border",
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
        "ItemsControl", "ComboBox", "ListBox", "TabControl",
    ];

    /// <summary>The diagnostics for the source page.</summary>
    private readonly XamlSyntax _syntax;

    /// <summary>The attribute emitter sharing this page's output buffers.</summary>
    private readonly AttributeEmitter _attributes;

    /// <summary>The logical page path resolved beneath the published application content directory.</summary>
    private readonly string? _logicalPage;

    /// <summary>The next generated local identifier.</summary>
    private int _nextId;

    /// <summary>Initializes a new instance of the <see cref="XamlEmitter"/> class.</summary>
    /// <param name="syntax">The source page diagnostics.</param>
    /// <param name="logicalPage">The optional published logical content path used as a relative media URI base.</param>
    internal XamlEmitter(XamlSyntax syntax, string? logicalPage = null)
    {
        _syntax = syntax;
        _logicalPage = logicalPage;
        _attributes = new(syntax, Statements, Fields, DeferredStatements);
    }

    /// <summary>Gets initialization statements in source traversal order.</summary>
    internal StringBuilder Statements { get; } = new();

    /// <summary>Gets assignments requiring an attached visual tree.</summary>
    internal StringBuilder DeferredStatements { get; } = new();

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
    internal static string Resolve(XElement element) => XamlTypes.Resolve(element);

    /// <summary>Resolves a source type reference.</summary>
    /// <param name="element">The namespace context.</param>
    /// <param name="value">The reference.</param>
    /// <returns>The qualified type.</returns>
    internal static string ResolveType(XElement element, string value) => XamlTypes.ResolveType(element, value);

    /// <summary>Emits an element and its children, returning its C# variable.</summary>
    /// <param name="element">The visual element to emit.</param>
    /// <param name="existing">An existing instance name, or null to create an instance.</param>
    /// <param name="template">True when traversing a template factory.</param>
    /// <returns>The generated or existing C# variable.</returns>
    internal string Emit(XElement element, string? existing, bool template)
    {
        string type;
        try
        {
            type = Resolve(element);
        }
        catch (InvalidDataException exception)
        {
            throw _syntax.Error(element, exception.Message);
        }

        var variable = existing ?? NextVariable();
        if (existing is null)
        {
            _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"var {variable} = new {type}();");
        }

        if (type == "global::System.Windows.Controls.MediaElement" && _logicalPage is not null)
        {
            var context = $"((global::System.Windows.Markup.IUriContext){variable}).BaseUri";
            var path = $"global::System.IO.Path.Combine(global::System.AppContext.BaseDirectory, {XamlSyntax.Quote(_logicalPage)})";
            _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"{context} = new global::System.Uri(global::System.IO.Path.GetFullPath({path}));");
        }

        if (element.Name.LocalName == "ResourceDictionary")
        {
            new ResourceEmitter(_syntax, this).EmitDictionary(element, variable);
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
            if (!attribute.IsNamespaceDeclaration)
            {
                _attributes.Emit(element, attribute, type, variable, template);
            }
        }

        EmitChildren(element, variable, template);
        ValidateText(element);
        return variable;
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
    internal void EmitProperty(XElement child, string variable, bool template)
    {
        const string UnsupportedProperty = "Unsupported property element.";
        foreach (var attribute in child.Attributes())
        {
            if (!attribute.IsNamespaceDeclaration)
            {
                throw _syntax.Error(attribute, "Property elements do not support attributes.");
            }
        }

        var property = child.Name.LocalName.Split('.')[1];
        if (new DocumentEmitter(_syntax, this).EmitProperty(child, variable, template))
        {
            return;
        }

        if (EmitGridDefinitions(child, variable, property, template))
        {
            return;
        }

        if (IsContentProperty(child.Name.LocalName))
        {
            var content = Emit(_syntax.SingleChild(child, UnsupportedProperty), null, template);
            _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"{variable}.{property} = {content};");
            return;
        }

        if (property == "Resources")
        {
            new ResourceEmitter(_syntax, this).EmitDictionary(child, $"{variable}.Resources");
            return;
        }

        if (ResourceProperties.Contains(property))
        {
            var resource = new ResourceEmitter(_syntax, this).EmitValue(_syntax.SingleChild(child, UnsupportedProperty), $"{variable}.Resources");
            _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"{variable}.{property} = {resource};");
            return;
        }

        if (property != "Template")
        {
            throw _syntax.Error(child, UnsupportedProperty);
        }

        var controlTemplate = _syntax.SingleChild(child, UnsupportedProperty);
        if (controlTemplate.Name.LocalName != "ControlTemplate")
        {
            throw _syntax.Error(child, UnsupportedProperty);
        }

        var value = new ResourceEmitter(_syntax, this).EmitValue(controlTemplate, $"{variable}.Resources");
        _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"{variable}.Template = {value};");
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
            "Content" => IsContent(parts[0]),
            "Header" => HeaderTypes.Contains(parts[0]),
            "Child" => ChildTypes.Contains(parts[0]),
            "ToolTip" => true,
            _ => false,
        };
    }

    /// <summary>Emits owned grid definition collections.</summary>
    /// <param name="child">The property element.</param>
    /// <param name="variable">The owning variable.</param>
    /// <param name="property">The collection name.</param>
    /// <param name="template">Whether this belongs to a template.</param>
    /// <returns>Whether definitions were emitted.</returns>
    private bool EmitGridDefinitions(XElement child, string variable, string property, bool template)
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

    /// <summary>Emits child visuals and supported property elements.</summary>
    /// <param name="element">The containing visual.</param>
    /// <param name="variable">The containing C# variable.</param>
    /// <param name="template">True inside a template factory.</param>
    private void EmitChildren(XElement element, string variable, bool template)
    {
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

            var nested = Emit(child, null, template);
            var member = GetChildMember(element.Name.LocalName, child);
            var discard = member == "Items.Add" ? "_ = " : string.Empty;
            _ = Statements.AppendLine(member.EndsWith(".Add", StringComparison.Ordinal) ? $"{discard}{variable}.{member}({nested});" : $"{variable}.{member} = {nested};");
        }
    }

    /// <summary>Resolves the collection or content property for a child.</summary>
    /// <param name="parentName">The parent element type.</param>
    /// <param name="child">The child element.</param>
    /// <returns>The target member.</returns>
    private string GetChildMember(string parentName, XElement child)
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
    private void ValidateText(XElement element)
    {
        if (DocumentEmitter.AllowsText(element.Name.LocalName))
        {
            return;
        }

        foreach (var node in element.Nodes())
        {
            if (node is XText text && !string.IsNullOrWhiteSpace(text.Value))
            {
                throw _syntax.Error(element, "Text nodes require an explicit Text or Content attribute.");
            }
        }
    }
}
