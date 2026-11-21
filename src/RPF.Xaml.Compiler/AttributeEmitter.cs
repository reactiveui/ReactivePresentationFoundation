// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Emits named fields, event adapters, bindings, and scalar assignments.</summary>
internal sealed class AttributeEmitter
{
    /// <summary>The generated local value method.</summary>
    private const string SetValueMethod = "SetValue";

    /// <summary>The generated template value method.</summary>
    private const string SetTemplateValueMethod = "SetTemplateValue";

    /// <summary>The dynamic resource markup prefix.</summary>
    private const string DynamicResourcePrefix = "{DynamicResource ";

    /// <summary>The static resource markup prefix.</summary>
    private const string StaticResourcePrefix = "{StaticResource ";

    /// <summary>The binding markup prefix.</summary>
    private const string BindingPrefix = "{Binding";

    /// <summary>The color-converted bitmap extension's short name.</summary>
    private const string ColorBitmapName = "ColorConvertedBitmap";

    /// <summary>The prefix identifying ToolTipService attached properties.</summary>
    private const string ToolTipServicePrefix = "ToolTipService.";

    /// <summary>The prefix identifying keyboard navigation attached properties.</summary>
    private const string KeyboardNavigationPrefix = "KeyboardNavigation.";

    /// <summary>The prefix identifying logical-focus attached properties.</summary>
    private const string FocusManagerPrefix = "FocusManager.";

    /// <summary>The browser navigation source property name.</summary>
    private const string SourcePropertyName = "Source";

    /// <summary>The namespace containing presentation controls.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The CLR namespace containing the WPF color bitmap extension.</summary>
    private const string ColorBitmapClrNamespace = "clr-namespace:System.Windows;assembly=PresentationFramework";

    /// <summary>The supported attached tooltip service settings.</summary>
    private static readonly HashSet<string> ToolTipSettings =
    [
        with(comparer: StringComparer.Ordinal),
        "ToolTip", "IsEnabled", "ShowOnDisabled", "InitialShowDelay", "ShowDuration", "BetweenShowDelay",
        "Placement", "PlacementTarget", "HorizontalOffset", "VerticalOffset",
    ];

    /// <summary>The XAML event names and runtime event members.</summary>
    private static readonly Dictionary<string, string> EventNames = new(StringComparer.Ordinal)
    {
        ["Click"] = "Click",
        ["SubmenuOpened"] = "SubmenuOpened",
        ["SubmenuClosed"] = "SubmenuClosed",
        ["Initialized"] = "Initialized",
        ["Loaded"] = "Loaded",
        ["Unloaded"] = "Unloaded",
        ["KeyDown"] = "KeyDown",
        ["KeyUp"] = "KeyUp",
        ["TextInput"] = "TextInput",
        ["TextChanged"] = "TextChanged",
        ["SelectionChanged"] = "SelectionChanged",
        ["DropDownOpened"] = "DropDownOpened",
        ["DropDownClosed"] = "DropDownClosed",
        ["LostFocus"] = "LostFocus",
        ["GotFocus"] = "GotFocus",
        ["Checked"] = "Checked",
        ["Unchecked"] = "Unchecked",
        ["Indeterminate"] = "Indeterminate",
        ["ValueChanged"] = "ValueChanged",
        ["Expanded"] = "Expanded",
        ["Collapsed"] = "Collapsed",
        ["Selected"] = "Selected",
        ["Unselected"] = "Unselected",
        ["PasswordChanged"] = "PasswordChanged",
        ["DragStarted"] = "DragStarted",
        ["DragDelta"] = "DragDelta",
        ["DragCompleted"] = "DragCompleted",
        ["Opened"] = "Opened",
        ["Closed"] = "Closed",
        ["MediaOpened"] = "MediaOpened",
        ["MediaEnded"] = "MediaEnded",
        ["MediaFailed"] = "MediaFailed",
        ["BufferingStarted"] = "BufferingStarted",
        ["BufferingEnded"] = "BufferingEnded",
        ["ScriptCommand"] = "ScriptCommand",
        ["Navigating"] = "Navigating",
        ["Navigated"] = "Navigated",
        ["LoadCompleted"] = "LoadCompleted",
    };

    /// <summary>The supported attributes with dependency-property storage.</summary>
    private static readonly HashSet<string> DependencyProperties =
    [
        with(comparer: StringComparer.Ordinal),
        "Background", "Foreground", "BorderBrush", "BorderThickness", "Padding", "CornerRadius",
        "Text", "Content", "DataContext", "Style", "FocusVisualStyle", "Template", "ContentTemplate", "ContentTemplateSelector", "ItemTemplate", "ItemTemplateSelector", "ItemsSource",
        "Width", "Height", "FontSize", "Opacity", "Margin", "HorizontalAlignment", "VerticalAlignment", "HorizontalContentAlignment", "VerticalContentAlignment",
        "IsCheckable", "IsSubmenuOpen", "StaysOpenOnClick", "IsEnabled", "IsChecked", "IsReadOnly", "AcceptsReturn", "AcceptsTab", "MaxLength", "CharacterCasing",
        "Minimum", "Maximum", "Value", "SmallChange", "LargeChange", "Orientation", "IsDirectionReversed", "IsMoveToPointEnabled",
        "Header", "HeaderTemplate", "HeaderTemplateSelector", "HeaderStringFormat", "IsExpanded", "ExpandDirection", "GroupName", "Visibility",
        "SelectedIndex", "SelectedItem", "SelectedValue", "SelectedValuePath", "DisplayMemberPath", "IsEditable", "IsDropDownOpen",
        "IsTextSearchEnabled", "IsTextSearchCaseSensitive", "StaysOpenOnEdit", "ItemWidth", "ItemHeight", "MaxDropDownHeight",
        "HorizontalScrollBarVisibility", "VerticalScrollBarVisibility", "CanContentScroll",
        "MinWidth", "MinHeight", "MaxWidth", "MaxHeight", "LastChildFill", "ClipToBounds", "Rows", "Columns", "FirstColumn",
        "IsSelected", "IsSynchronizedWithCurrentItem", "SelectionMode", "TabStripPlacement", "ContentStringFormat",
        "Command", "CommandParameter", "CommandTarget", "ClickMode", "Delay", "Interval", "ResizeDirection", "ResizeBehavior", "ShowsPreview", "PreviewStyle", "KeyboardIncrement", "DragIncrement",
        "PasswordChar", "CaretBrush", "SelectionBrush", "SelectionTextBrush", "SelectionOpacity", "IsInactiveSelectionHighlightEnabled",
        "IsOpen", "StaysOpen", "Placement", "PlacementTarget", "HorizontalOffset", "VerticalOffset", "ToolTip",
        "Source", "Volume", "Balance", "IsMuted", "ScrubbingEnabled", "LoadedBehavior", "UnloadedBehavior", "Stretch", "StretchDirection",
        "RetainsContent", "TabIndex", "IsTabStop", "InputScope",
    ];

    /// <summary>The supported resource property cast types.</summary>
    private static readonly Dictionary<string, string> ResourceTypes = new(StringComparer.Ordinal)
    {
        ["Background"] = "global::System.Windows.Media.Brush",
        ["Foreground"] = "global::System.Windows.Media.Brush",
        ["BorderBrush"] = "global::System.Windows.Media.Brush",
        ["Style"] = "global::System.Windows.Style",
        ["FocusVisualStyle"] = "global::System.Windows.Style",
        ["Template"] = "global::System.Windows.Controls.ControlTemplate",
        ["ContentTemplate"] = "global::System.Windows.DataTemplate",
        ["ContentTemplateSelector"] = "global::System.Windows.Controls.DataTemplateSelector",
        ["ContentStringFormat"] = "string",
        ["IsSelected"] = "bool",
        ["IsSynchronizedWithCurrentItem"] = "bool?",
        ["SelectionMode"] = "global::System.Windows.Controls.SelectionMode",
        ["TabStripPlacement"] = "global::System.Windows.Controls.Dock",
        ["HeaderTemplate"] = "global::System.Windows.DataTemplate",
        ["HeaderTemplateSelector"] = "global::System.Windows.Controls.DataTemplateSelector",
        ["Header"] = "object",
        ["HeaderStringFormat"] = "string",
        ["GroupName"] = "string",
        ["IsExpanded"] = "bool",
        ["ExpandDirection"] = "global::System.Windows.Controls.ExpandDirection",
        ["Visibility"] = "global::System.Windows.Visibility",
        ["ItemTemplate"] = "global::System.Windows.DataTemplate",
        ["ItemTemplateSelector"] = "global::System.Windows.Controls.DataTemplateSelector",
        ["GroupStyleSelector"] = "global::System.Windows.Controls.GroupStyleSelector",
        ["ItemsSource"] = "global::System.Collections.IEnumerable",
        ["DisplayMemberPath"] = "string",
        ["IsTextSearchEnabled"] = "bool",
        ["IsTextSearchCaseSensitive"] = "bool",
        ["Content"] = "object",
        ["DataContext"] = "object",
        ["Text"] = "string",
        ["CharacterCasing"] = "global::System.Windows.Controls.CharacterCasing",
        ["HorizontalContentAlignment"] = "global::System.Windows.HorizontalAlignment",
        ["VerticalContentAlignment"] = "global::System.Windows.VerticalAlignment",
        ["Title"] = "string",
        ["Width"] = "double",
        ["Height"] = "double",
        ["FontSize"] = "double",
        ["Opacity"] = "double",
        ["Minimum"] = "double",
        ["Maximum"] = "double",
        ["Value"] = "double",
        ["SmallChange"] = "double",
        ["LargeChange"] = "double",
        ["Canvas.Left"] = "double",
        ["Canvas.Top"] = "double",
        ["Canvas.Right"] = "double",
        ["Canvas.Bottom"] = "double",
        ["Panel.ZIndex"] = "int",
        ["DockPanel.Dock"] = "global::System.Windows.Controls.Dock",
        ["LastChildFill"] = "bool",
        ["ClipToBounds"] = "bool",
        ["Margin"] = "global::System.Windows.Thickness",
        ["Padding"] = "global::System.Windows.Thickness",
        ["BorderThickness"] = "global::System.Windows.Thickness",
        ["CornerRadius"] = "global::System.Windows.CornerRadius",
        ["Command"] = "global::System.Windows.Input.ICommand",
        ["CommandParameter"] = "object",
        ["CommandTarget"] = "global::System.Windows.IInputElement",
        ["ClickMode"] = "global::System.Windows.Controls.ClickMode",
        ["Delay"] = "int",
        ["Interval"] = "int",
        ["ResizeDirection"] = "global::System.Windows.Controls.GridResizeDirection",
        ["ResizeBehavior"] = "global::System.Windows.Controls.GridResizeBehavior",
        ["ShowsPreview"] = "bool",
        ["PreviewStyle"] = "global::System.Windows.Style",
        ["KeyboardIncrement"] = "double",
        ["DragIncrement"] = "double",
        ["PasswordChar"] = "char",
        ["CaretBrush"] = "global::System.Windows.Media.Brush",
        ["SelectionBrush"] = "global::System.Windows.Media.Brush",
        ["SelectionTextBrush"] = "global::System.Windows.Media.Brush",
        ["SelectionOpacity"] = "double",
        ["IsInactiveSelectionHighlightEnabled"] = "bool",
        ["IsOpen"] = "bool",
        ["StaysOpen"] = "bool",
        ["Placement"] = "global::System.Windows.Controls.Primitives.PlacementMode",
        ["PlacementTarget"] = "global::System.Windows.UIElement",
        ["HorizontalOffset"] = "double",
        ["VerticalOffset"] = "double",
        ["ToolTip"] = "object",
        ["Password"] = "string",
        ["Volume"] = "double",
        ["Balance"] = "double",
        ["SpeedRatio"] = "double",
        ["IsMuted"] = "bool",
        ["ScrubbingEnabled"] = "bool",
        ["LoadedBehavior"] = "global::System.Windows.Controls.MediaState",
        ["UnloadedBehavior"] = "global::System.Windows.Controls.MediaState",
        ["Stretch"] = "global::System.Windows.Media.Stretch",
        ["StretchDirection"] = "global::System.Windows.Controls.StretchDirection",
        ["IsEnabled"] = "bool",
        ["ShowOnDisabled"] = "bool",
        ["InitialShowDelay"] = "int",
        ["ShowDuration"] = "int",
        ["BetweenShowDelay"] = "int",
        ["TabIndex"] = "int",
        ["IsTabStop"] = "bool",
        ["KeyboardNavigation.TabIndex"] = "int",
        ["KeyboardNavigation.IsTabStop"] = "bool",
        ["KeyboardNavigation.TabNavigation"] = "global::System.Windows.Input.KeyboardNavigationMode",
        ["KeyboardNavigation.ControlTabNavigation"] = "global::System.Windows.Input.KeyboardNavigationMode",
        ["KeyboardNavigation.DirectionalNavigation"] = "global::System.Windows.Input.KeyboardNavigationMode",
        ["FocusManager.IsFocusScope"] = "bool",
        ["FocusManager.FocusedElement"] = "global::System.Windows.IInputElement",
    };

    /// <summary>The source page diagnostics.</summary>
    private readonly XamlSyntax _syntax;

    /// <summary>The emitted initialization statements.</summary>
    private readonly StringBuilder _statements;

    /// <summary>The named-element fields.</summary>
    private readonly StringBuilder _fields;

    /// <summary>The assignments evaluated after parent resources become available.</summary>
    private readonly StringBuilder _deferredStatements;

    /// <summary>The scalar value parser.</summary>
    private readonly AttributeValues _values;

    /// <summary>The binding markup parser.</summary>
    private readonly BindingMarkupParser _bindings;

    /// <summary>The next color-conversion service identifier.</summary>
    private int _nextColorBitmap;

    /// <summary>Initializes a new instance of the <see cref="AttributeEmitter"/> class.</summary>
    /// <param name="syntax">The source page diagnostics.</param>
    /// <param name="statements">The initialization statement buffer.</param>
    /// <param name="fields">The named-element field buffer.</param>
    /// <param name="deferredStatements">The assignments requiring a completed visual tree.</param>
    internal AttributeEmitter(XamlSyntax syntax, StringBuilder statements, StringBuilder fields, StringBuilder deferredStatements)
        : this(syntax, statements, fields, deferredStatements, true)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AttributeEmitter"/> class with explicit field ownership.</summary>
    /// <param name="syntax">The source page diagnostics.</param>
    /// <param name="statements">The initialization statement buffer.</param>
    /// <param name="fields">The named-element field buffer.</param>
    /// <param name="deferredStatements">The assignments requiring a completed visual tree.</param>
    /// <param name="classFields">Whether statements can assign fields on the generated class instance.</param>
    internal AttributeEmitter(XamlSyntax syntax, StringBuilder statements, StringBuilder fields, StringBuilder deferredStatements, bool classFields)
    {
        _syntax = syntax;
        _statements = statements;
        _fields = fields;
        _deferredStatements = deferredStatements;
        GeneratesClassFields = classFields;
        _values = new(syntax);
        _bindings = new(syntax);
    }

    /// <summary>Gets the XAML event attribute names the compiler wires to runtime events.</summary>
    internal static IReadOnlyCollection<string> KnownEventNames => EventNames.Keys;

    /// <summary>Gets or sets the dictionary captured by a resource template factory.</summary>
    internal string? ResourceLookup { get; set; }

    /// <summary>Gets or sets the compiled page's application part path.</summary>
    internal string? LogicalPage { get; set; }

    /// <summary>Gets or sets the assembly containing the compiled page.</summary>
    internal string? PageAssembly { get; set; }

    /// <summary>Gets whether this emission owns generated named fields.</summary>
    internal bool GeneratesClassFields { get; }

    /// <summary>Gets whether this page uses typed literal conversion for an application-defined property.</summary>
    internal bool UsesCustomLiteralConverter { get; private set; }

    /// <summary>Gets or sets the cached page root scope used for ordinary names.</summary>
    internal string? PageNameScope { get; set; }

    /// <summary>Emits one non-namespace attribute.</summary>
    /// <param name="element">The owning visual.</param>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="type">The qualified runtime type.</param>
    /// <param name="variable">The owning C# variable.</param>
    /// <param name="template">True inside a template factory.</param>
    internal void Emit(XamlElement element, XamlAttribute attribute, string type, string variable, bool template)
    {
        var name = attribute.Name.LocalName;
        ValidatePasswordAttribute(element, attribute);
        ValidateHeaderedItemsAttribute(attribute, type);

        if (TryEmitCompiledBinding(attribute, variable, template))
        {
            return;
        }

        if (attribute.Name.Namespace == XamlSyntax.Language)
        {
            EmitLanguage(attribute, type, variable, template);
            return;
        }

        if (attribute.Name.Namespace != XamlNamespace.None)
        {
            EmitCustomAttachedProperty(this, attribute, variable, template);
            return;
        }

        if (name == "Name")
        {
            EmitName(attribute, type, variable, template);
            return;
        }

        if (EventNames.TryGetValue(name, out var eventName))
        {
            EmitEvent(attribute, variable, eventName);
            return;
        }

        if (name == XamlEmitter.TargetTypeAttribute && element.Name.LocalName == "ControlTemplate")
        {
            return;
        }

        if (EmitAttachedProperty(attribute, variable, template))
        {
            return;
        }

        if (EmitMarkup(attribute, type, variable, template))
        {
            return;
        }

        EmitScalar(attribute, type, variable, name, template);
    }

    /// <summary>Installs compiled markup before specialized attribute emission.</summary>
    /// <param name="attribute">The binding attribute.</param>
    /// <param name="variable">The target object local.</param>
    /// <param name="template">Whether the target belongs to a template.</param>
    /// <param name="resourceLookup">The optional captured resource expression.</param>
    /// <returns>Whether compiled markup was handled.</returns>
    internal bool EmitCompiledBinding(XamlAttribute attribute, string variable, bool template, string? resourceLookup = null) =>
        TryEmitCompiledBinding(attribute, variable, template, resourceLookup);

    /// <summary>Emits a color-converted bitmap for an ImageBrush resource.</summary>
    /// <param name="attribute">The image-source attribute.</param>
    /// <param name="variable">The target brush variable.</param>
    /// <param name="resourceLookup">The containing resource lookup with a key placeholder.</param>
    /// <param name="deferResource">Whether resource lookup must wait for the owner to be attached.</param>
    /// <returns>Whether the extension was recognized.</returns>
    internal bool EmitColorBitmapBrush(XamlAttribute attribute, string variable, string resourceLookup, bool deferResource) =>
        TryEmitColorBitmap(attribute, "global::System.Windows.Media.ImageBrush", variable, false, resourceLookup, deferResource);

    /// <summary>Builds the application package URI for an attribute's compiled page.</summary>
    /// <param name="attribute">The source attribute for diagnostics.</param>
    /// <returns>The generated page URI expression.</returns>
    internal string PageUriExpression(XamlAttribute attribute)
    {
        if (LogicalPage is null)
        {
            throw _syntax.Error(attribute, "A logical page path is required to resolve image resources.");
        }

        string part = PageAssembly is null ? $"/{LogicalPage}" : $"/{PageAssembly};component/{LogicalPage}";
        const string Prefix = "global::System.IO.Packaging.PackUriHelper.Create(new global::System.Uri(\"application:///\"), ";
        return $"{Prefix}new global::System.Uri({XamlSyntax.Quote(part)}, global::System.UriKind.Relative))";
    }

    /// <summary>Reads a possible color bitmap extension token.</summary>
    /// <param name="text">The source attribute value.</param>
    /// <param name="parts">The optional prefix and extension name.</param>
    /// <param name="end">The character following the extension name, or minus one.</param>
    /// <returns>Whether the token names the extension.</returns>
    private static bool TryReadColorBitmapName(string text, out string[] parts, out int end)
    {
        parts = [];
        end = -1;
        if (!text.StartsWith('{'))
        {
            return false;
        }

        end = text.IndexOfAny([' ', '\t', '\r', '\n', '}'], 1);
        int tokenEnd = end < 0 ? text.Length : end;
        string token = text[1..tokenEnd];
        parts = token.Split(':');
        string name = parts[^1];
        return name is ColorBitmapName or "ColorConvertedBitmapExtension";
    }

    /// <summary>Checks the presentation namespace and its canonical CLR mapping.</summary>
    /// <param name="name">The resolved XAML namespace.</param>
    /// <returns>Whether the namespace identifies the color bitmap extension.</returns>
    private static bool IsColorBitmapNamespace(string? name) => name is PresentationNamespace or ColorBitmapClrNamespace;

    /// <summary>Builds a template or local property assignment.</summary>
    /// <param name="type">The dependency-property owner type.</param>
    /// <param name="variable">The target variable.</param>
    /// <param name="name">The property name.</param>
    /// <param name="value">The value expression.</param>
    /// <param name="template">Whether the assignment belongs to a template.</param>
    /// <returns>The assignment statement.</returns>
    private static string Assignment(string type, string variable, string name, string value, bool template)
    {
        if (IsAttachedProperty(name))
        {
            var method = template ? SetTemplateValueMethod : SetValueMethod;
            return $"{variable}.{method}({BindingTarget(name)}, {value});";
        }

        return template && DependencyProperties.Contains(name)
            ? $"{variable}.SetTemplateValue({type}.{name}Property, {value});"
            : $"{variable}.{name} = {value};";
    }

    /// <summary>Emits an application-defined attached property from a CLR XML namespace.</summary>
    /// <param name="emitter">The owning attribute emitter.</param>
    /// <param name="attribute">The owner-qualified attached attribute.</param>
    /// <param name="variable">The target object.</param>
    /// <param name="template">Whether the target belongs to template content.</param>
    private static void EmitCustomAttachedProperty(AttributeEmitter emitter, XamlAttribute attribute, string variable, bool template)
    {
        if (!attribute.Name.NamespaceName.StartsWith("clr-namespace:", StringComparison.Ordinal))
        {
            throw emitter._syntax.Error(attribute, "Namespaced attributes require a CLR namespace.");
        }

        var name = attribute.Name.LocalName;
        var separator = name.IndexOf('.', StringComparison.Ordinal);
        if (separator <= 0 || separator != name.LastIndexOf('.') || separator == name.Length - 1)
        {
            throw emitter._syntax.Error(attribute, "Attached property attributes require Owner.Property syntax.");
        }

        var ownerName = name[..separator];
        var property = name[(separator + 1)..];
        if (!XamlSyntax.IsIdentifier(ownerName) || !XamlSyntax.IsIdentifier(property))
        {
            throw emitter._syntax.Error(attribute, "Attached property owners and names must be valid identifiers.");
        }

        var owner = XamlTypes.ResolveAttachedOwner(attribute, ownerName);
        var target = $"{owner}.{property}Property";
        if (TryEmitCustomAttachedMarkup(emitter, attribute, variable, template, target, owner, property))
        {
            return;
        }

        EmitCustomAttachedLiteral(emitter, attribute, variable, template, target, owner, property);
    }

    /// <summary>Emits markup-extension forms of a custom attached property.</summary>
    /// <param name="emitter">The owning attribute emitter.</param>
    /// <param name="attribute">The attached attribute.</param>
    /// <param name="variable">The target object.</param>
    /// <param name="template">Whether the target belongs to template content.</param>
    /// <param name="target">The attached dependency-property identity.</param>
    /// <param name="owner">The attached owner type.</param>
    /// <param name="property">The attached property name.</param>
    /// <returns>Whether the attribute was a supported markup extension.</returns>
    private static bool TryEmitCustomAttachedMarkup(AttributeEmitter emitter, XamlAttribute attribute, string variable, bool template, string target, string owner, string property)
    {
        if (StaticMemberMarkup.TryParse(attribute, emitter._syntax, out var staticMember))
        {
            EmitCustomAttachedValue(emitter, variable, template, target, owner, property, staticMember);
            return true;
        }

        if (attribute.Value.StartsWith(BindingPrefix, StringComparison.Ordinal))
        {
            emitter.EmitBinding(attribute, variable, template, target);
            return true;
        }

        const string TemplateBindingPrefix = "{TemplateBinding ";
        if (attribute.Value.StartsWith(TemplateBindingPrefix, StringComparison.Ordinal))
        {
            emitter.EmitTemplateBinding(attribute, variable, template, target);
            return true;
        }

        if (attribute.Value.StartsWith(DynamicResourcePrefix, StringComparison.Ordinal))
        {
            var method = template ? "SetTemplateResourceReference" : "SetResourceReference";
            _ = emitter._statements.AppendLine(CultureInfo.InvariantCulture, $"{variable}.{method}({target}, {emitter.ResourceKey(attribute)});");
            return true;
        }

        if (!attribute.Value.StartsWith(StaticResourcePrefix, StringComparison.Ordinal))
        {
            return false;
        }

        EmitCustomAttachedStaticResource(emitter, attribute, variable, template, target);
        return true;
    }

    /// <summary>Emits a typed literal for a custom attached property.</summary>
    /// <param name="emitter">The owning attribute emitter.</param>
    /// <param name="attribute">The attached attribute.</param>
    /// <param name="variable">The target object.</param>
    /// <param name="template">Whether the target belongs to template content.</param>
    /// <param name="target">The attached dependency-property identity.</param>
    /// <param name="owner">The attached owner type.</param>
    /// <param name="property">The attached property name.</param>
    private static void EmitCustomAttachedLiteral(AttributeEmitter emitter, XamlAttribute attribute, string variable, bool template, string target, string owner, string property)
    {
        emitter.UsesCustomLiteralConverter = true;
        var converter = $"global::RPF.Xaml.Generated.XamlLiteralConverter.Convert({variable}, static rpfTarget => {owner}.Get{property}(rpfTarget), " +
            $"{XamlSyntax.QuoteEscapedMarkupString(attribute.Value)})";
        var statement = template
            ? $"{variable}.SetTemplateValue({target}, {converter});"
            : $"global::RPF.Xaml.Generated.XamlLiteralConverter.Set({variable}, static rpfTarget => {owner}.Get{property}(rpfTarget), " +
                $"static (rpfTarget, rpfValue) => {owner}.Set{property}(rpfTarget, rpfValue), {XamlSyntax.QuoteEscapedMarkupString(attribute.Value)});";
        _ = emitter._statements.AppendLine(statement);
    }

    /// <summary>Emits a custom attached x:Static value with the correct template precedence.</summary>
    /// <param name="emitter">The owning attribute emitter.</param>
    /// <param name="variable">The target object.</param>
    /// <param name="template">Whether the target belongs to template content.</param>
    /// <param name="target">The attached dependency-property identity.</param>
    /// <param name="owner">The attached owner type.</param>
    /// <param name="property">The attached property name.</param>
    /// <param name="value">The static value expression.</param>
    private static void EmitCustomAttachedValue(AttributeEmitter emitter, string variable, bool template, string target, string owner, string property, string value)
    {
        var statement = template
            ? $"{variable}.SetTemplateValue({target}, {value});"
            : $"{owner}.Set{property}({variable}, {value});";
        _ = emitter._statements.AppendLine(statement);
    }

    /// <summary>Defers a custom attached static resource until its resource ancestors are available.</summary>
    /// <param name="emitter">The owning attribute emitter.</param>
    /// <param name="attribute">The static-resource attribute.</param>
    /// <param name="variable">The target object.</param>
    /// <param name="template">Whether the target belongs to template content.</param>
    /// <param name="target">The attached dependency-property identity.</param>
    private static void EmitCustomAttachedStaticResource(AttributeEmitter emitter, XamlAttribute attribute, string variable, bool template, string target)
    {
        var key = emitter.ResourceKey(attribute);
        var lookup = emitter.ResourceLookup is { } dictionary ? $"{dictionary}[{key}]" : $"{variable}.FindResource({key})";
        var method = template ? SetTemplateValueMethod : SetValueMethod;
        var statements = template ? emitter._statements : emitter._deferredStatements;
        _ = statements.AppendLine(CultureInfo.InvariantCulture, $"{variable}.{method}({target}, {lookup});");
    }

    /// <summary>Validates a simple or namespace-qualified Type key before emitting source.</summary>
    /// <param name="element">The namespace context.</param>
    /// <param name="type">The Type reference.</param>
    /// <returns>Whether the key contains a valid Type reference.</returns>
    private static bool IsResourceKeyType(XamlElement element, string type)
    {
        var parts = type.Split(':');
        if (parts.Length > 2 || (parts.Length == 2 && element.GetNamespaceOfPrefix(parts[0]) is null))
        {
            return false;
        }

        foreach (var part in parts)
        {
            if (!XamlSyntax.IsIdentifier(part))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks the supported attached panel properties.</summary>
    /// <param name="name">The owner-qualified property name.</param>
    /// <returns>Whether the property belongs to a panel.</returns>
    private static bool IsPanelLayout(string name) => name is "Canvas.Left" or "Canvas.Top" or "Canvas.Right" or "Canvas.Bottom" or "DockPanel.Dock" or "Panel.ZIndex";

    /// <summary>Checks attached properties whose assignments require their declared dependency-property owner.</summary>
    /// <param name="name">The owner-qualified property name.</param>
    /// <returns>Whether the property uses an attached owner.</returns>
    private static bool IsAttachedProperty(string name) => IsPanelLayout(name) || name.StartsWith(ToolTipServicePrefix, StringComparison.Ordinal) ||
        name.StartsWith(KeyboardNavigationPrefix, StringComparison.Ordinal) || name.StartsWith(FocusManagerPrefix, StringComparison.Ordinal);

    /// <summary>Preserves attached-property owners in binding target expressions.</summary>
    /// <param name="name">The source property name.</param>
    /// <returns>The dependency-property expression or quoted CLR property name.</returns>
    private static string BindingTarget(string name)
    {
        if (name.StartsWith(KeyboardNavigationPrefix, StringComparison.Ordinal))
        {
            return $"global::System.Windows.Input.{name}Property";
        }

        if (name.StartsWith(FocusManagerPrefix, StringComparison.Ordinal))
        {
            return $"global::System.Windows.Input.{name}Property";
        }

        return IsAttachedProperty(name)
            ? $"global::System.Windows.Controls.{name}Property"
            : XamlSyntax.Quote(name);
    }

    /// <summary>Resolves known UniformGrid properties directly to their dependency-property fields.</summary>
    /// <param name="attribute">The source binding attribute.</param>
    /// <returns>The dependency-property expression or CLR property name.</returns>
    private static string BindingTarget(XamlAttribute attribute) =>
        attribute.Name.LocalName is "Rows" or "Columns" or "FirstColumn" &&
        attribute.Parent?.Name == XamlName.Get("UniformGrid", "http://schemas.microsoft.com/winfx/2006/xaml/presentation")
            ? $"global::System.Windows.Controls.Primitives.UniformGrid.{attribute.Name.LocalName}Property"
            : BindingTarget(attribute.Name.LocalName);

    /// <summary>Installs a generated binding after ordinary initialization completes.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="variable">The target local.</param>
    /// <param name="template">Whether the target is in a template.</param>
    /// <param name="resourceLookup">An optional lexical resource expression from specialized construction.</param>
    /// <returns>Whether compiled markup was handled.</returns>
    private bool TryEmitCompiledBinding(XamlAttribute attribute, string variable, bool template, string? resourceLookup = null)
    {
        if (attribute.Name.Namespace == XamlSyntax.Language || !CompiledBindingEmitter.IsMarkup(attribute))
        {
            return false;
        }

        var lookup = resourceLookup ?? CompiledResourceLookup(attribute, variable);
        var statement = new CompiledBindingEmitter(_syntax).Emit(attribute, variable, template, lookup);
        var output = !template && ResourceLookup is null ? _deferredStatements : _statements;
        _ = output.AppendLine(statement);
        return true;
    }

    /// <summary>Chooses lexical dictionary or framework resource lookup for a compiled target.</summary>
    /// <param name="attribute">The binding target attribute.</param>
    /// <param name="variable">The target local.</param>
    /// <returns>The lookup with a resource-key placeholder.</returns>
    private string CompiledResourceLookup(XamlAttribute attribute, string variable)
    {
        if (ResourceLookup is { } dictionary)
        {
            return $"{dictionary}[{{0}}]";
        }

        var receiver = _syntax.Semantics?.FindType(XamlTypes.Resolve(attribute.Parent!));
        var frameworkScope = receiver is not null &&
            (CompiledBindingSemantics.IsFrameworkElement(receiver) || CompiledBindingSemantics.IsFrameworkContentElement(receiver));
        return frameworkScope
            ? $"{variable}.FindResource({{0}})"
            : $"global::RPF.CompiledBindings.CompiledBinding.FindResource({variable}, {{0}})";
    }

    /// <summary>Dispatches attached layout, search and scrolling properties to their emitters.</summary>
    /// <param name="attribute">The source attached attribute.</param>
    /// <param name="variable">The target visual variable.</param>
    /// <param name="template">Whether the target belongs to a template.</param>
    /// <returns>Whether an attached property was emitted.</returns>
    private bool EmitAttachedProperty(XamlAttribute attribute, string variable, bool template) =>
        EmitInputScope(attribute, variable, template) ||
        EmitPanelLayout(attribute, variable, template) || EmitGridCell(attribute, variable) ||
        EmitKeyboardNavigation(attribute, variable, template) || EmitFocusManager(attribute, variable, template) ||
        EmitSearchMetadata(attribute, variable) || EmitScrollPolicy(attribute, variable, template) || EmitToolTipSetting(attribute, variable, template);

    /// <summary>Emits an attached input scope using the same template value layer as its CLR wrapper.</summary>
    /// <param name="attribute">The attached literal.</param>
    /// <param name="variable">The target dependency object.</param>
    /// <param name="template">Whether this value belongs to a template.</param>
    /// <returns>Whether the attribute specified an input scope.</returns>
    private bool EmitInputScope(XamlAttribute attribute, string variable, bool template)
    {
        if (attribute.Name.LocalName != "InputMethod.InputScope")
        {
            return false;
        }

        var method = template ? SetTemplateValueMethod : SetValueMethod;
        _ = _statements.AppendLine(CultureInfo.InvariantCulture, $"{variable}.{method}(global::System.Windows.Input.InputMethod.InputScopeProperty, {_values.Parse(attribute)});");
        return true;
    }

    /// <summary>Emits supported logical-focus attached properties.</summary>
    /// <param name="attribute">The attached property.</param>
    /// <param name="variable">The target element.</param>
    /// <param name="template">Whether the target belongs to a template.</param>
    /// <returns>Whether this is a logical-focus property.</returns>
    private bool EmitFocusManager(XamlAttribute attribute, string variable, bool template)
    {
        var name = attribute.Name.LocalName;
        if (!name.StartsWith(FocusManagerPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        var property = name[FocusManagerPrefix.Length..];
        if (property is not ("IsFocusScope" or "FocusedElement"))
        {
            throw _syntax.Error(attribute, "Unsupported FocusManager setting.");
        }

        const string owner = "global::System.Windows.Input.FocusManager";
        if (EmitMarkup(attribute, owner, variable, template))
        {
            return true;
        }

        if (property != "IsFocusScope")
        {
            throw _syntax.Error(attribute, "FocusManager.FocusedElement requires a binding or resource value.");
        }

        var value = _values.Parse(attribute, name);
        var statement = template
            ? $"{variable}.SetTemplateValue({owner}.{property}Property, {value});"
            : $"{owner}.Set{property}({variable}, {value});";
        _ = _statements.AppendLine(statement);
        return true;
    }

    /// <summary>Emits supported keyboard-navigation attached properties.</summary>
    /// <param name="attribute">The attached property.</param>
    /// <param name="variable">The target element.</param>
    /// <param name="template">Whether the target belongs to a template.</param>
    /// <returns>Whether this is a keyboard-navigation property.</returns>
    private bool EmitKeyboardNavigation(XamlAttribute attribute, string variable, bool template)
    {
        var name = attribute.Name.LocalName;
        if (!name.StartsWith(KeyboardNavigationPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        var property = name[KeyboardNavigationPrefix.Length..];
        if (property is not ("TabIndex" or "IsTabStop" or "TabNavigation" or "ControlTabNavigation" or "DirectionalNavigation"))
        {
            throw _syntax.Error(attribute, "Unsupported KeyboardNavigation setting.");
        }

        const string owner = "global::System.Windows.Input.KeyboardNavigation";
        if (EmitMarkup(attribute, owner, variable, template))
        {
            return true;
        }

        var value = _values.Parse(attribute, name);
        var statement = template
            ? $"{variable}.SetTemplateValue({owner}.{property}Property, {value});"
            : $"{owner}.Set{property}({variable}, {value});";
        _ = _statements.AppendLine(statement);
        return true;
    }

    /// <summary>Rejects binding and live resource markup for PasswordBox's CLR password property.</summary>
    /// <param name="element">The owning visual.</param>
    /// <param name="attribute">The original source attribute.</param>
    private void ValidatePasswordAttribute(XamlElement element, XamlAttribute attribute)
    {
        if (attribute.Name.LocalName != "Password" || element.Name.LocalName != "PasswordBox")
        {
            return;
        }

        if (!attribute.Value.StartsWith(BindingPrefix, StringComparison.Ordinal) &&
            !attribute.Value.StartsWith("{TemplateBinding", StringComparison.Ordinal) &&
            !attribute.Value.StartsWith(DynamicResourcePrefix, StringComparison.Ordinal))
        {
            return;
        }

        throw _syntax.Error(attribute, "Password is a CLR property and cannot be bound.");
    }

    /// <summary>Rejects every assignment form for the derived read-only header state.</summary>
    /// <param name="attribute">The original source attribute.</param>
    /// <param name="type">The resolved runtime owner type.</param>
    private void ValidateHeaderedItemsAttribute(XamlAttribute attribute, string type)
    {
        if (type != "global::System.Windows.Controls.HeaderedItemsControl" || attribute.Name.LocalName != "HasHeader")
        {
            return;
        }

        throw _syntax.Error(attribute, "HasHeader is read-only.");
    }

    /// <summary>Emits supported tooltip service settings.</summary>
    /// <param name="attribute">The attached property.</param>
    /// <param name="variable">The visual target.</param>
    /// <param name="template">Whether the target belongs to a template.</param>
    /// <returns>Whether this is a tooltip service setting.</returns>
    private bool EmitToolTipSetting(XamlAttribute attribute, string variable, bool template)
    {
        var name = attribute.Name.LocalName;
        if (!name.StartsWith(ToolTipServicePrefix, StringComparison.Ordinal))
        {
            return false;
        }

        var property = name[ToolTipServicePrefix.Length..];
        if (!ToolTipSettings.Contains(property))
        {
            throw _syntax.Error(attribute, "Unsupported ToolTipService setting.");
        }

        if (EmitMarkup(attribute, "global::System.Windows.Controls.ToolTipService", variable, template))
        {
            return true;
        }

        var value = _values.Parse(attribute, property);
        var statement = template
            ? $"{variable}.SetTemplateValue(global::System.Windows.Controls.ToolTipService.{property}Property, {value});"
            : $"global::System.Windows.Controls.ToolTipService.Set{property}({variable}, {value});";
        _ = _statements.AppendLine(statement);
        return true;
    }

    /// <summary>Emits supported markup assignments.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="type">The owning type.</param>
    /// <param name="variable">The target variable.</param>
    /// <param name="template">Whether this is template content.</param>
    /// <returns>Whether markup was emitted.</returns>
    private bool EmitMarkup(XamlAttribute attribute, string type, string variable, bool template)
    {
        if (TryEmitColorBitmap(attribute, type, variable, template))
        {
            return true;
        }

        if (StaticMemberMarkup.TryParse(attribute, _syntax, out var staticMember))
        {
            _ = _statements.AppendLine(Assignment(type, variable, attribute.Name.LocalName, staticMember, template));
            return true;
        }

        if (attribute.Value.StartsWith(BindingPrefix, StringComparison.Ordinal))
        {
            EmitBinding(attribute, variable, template);
            return true;
        }

        const string TemplateBindingPrefix = "{TemplateBinding ";
        if (attribute.Value.StartsWith(TemplateBindingPrefix, StringComparison.Ordinal))
        {
            EmitTemplateBinding(attribute, variable, template);
            return true;
        }

        if (!attribute.Value.StartsWith(StaticResourcePrefix, StringComparison.Ordinal) && !attribute.Value.StartsWith(DynamicResourcePrefix, StringComparison.Ordinal))
        {
            return false;
        }

        EmitResource(attribute, type, variable, template);
        return true;
    }

    /// <summary>Recognizes color-converted image markup in the presentation namespace.</summary>
    /// <param name="attribute">The source markup.</param>
    /// <param name="type">The target type.</param>
    /// <param name="variable">The target variable.</param>
    /// <param name="template">Whether this is template content.</param>
    /// <param name="resourceLookup">The optional resource lookup with a key placeholder.</param>
    /// <param name="deferResource">Whether lookup must wait for an owner to be attached.</param>
    /// <returns>Whether the extension was emitted.</returns>
    private bool TryEmitColorBitmap(XamlAttribute attribute, string type, string variable, bool template, string? resourceLookup = null, bool? deferResource = null)
    {
        if (!TryReadColorBitmapName(attribute.Value, out var parts, out int end))
        {
            return false;
        }

        string markup = ColorBitmapMarkup(attribute, parts, end, out bool resource);
        EmitColorBitmap(attribute, type, variable, template, markup, resource, (resourceLookup, deferResource));
        return true;
    }

    /// <summary>Validates the extension namespace and extracts its positional text.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="parts">The extension token parts.</param>
    /// <param name="end">The character following the extension name.</param>
    /// <param name="resource">Whether the argument is a nested static resource.</param>
    /// <returns>The positional argument.</returns>
    private string ColorBitmapMarkup(XamlAttribute attribute, string[] parts, int end, out bool resource)
    {
        string text = attribute.Value;
        ValidateColorBitmapNamespace(attribute, parts);
        if (end < 0 || !text.EndsWith('}') || (text[end] == '}' && end != text.Length - 1))
        {
            throw _syntax.Error(attribute, "ColorConvertedBitmap markup requires a closing brace.");
        }

        string argument = text[end] == '}' ? string.Empty : text[(end + 1)..^1];
        string nested = argument.Trim();
        resource = nested.StartsWith(StaticResourcePrefix, StringComparison.Ordinal);
        return resource ? nested : DecodeColorBitmapArgument(attribute, argument);
    }

    /// <summary>Decodes positional argument escapes and optional quotation as WPF markup-extension syntax does.</summary>
    /// <param name="attribute">The source attribute for diagnostics.</param>
    /// <param name="argument">The extension argument text.</param>
    /// <returns>The argument with quotation delimiters and escapes removed.</returns>
    private string DecodeColorBitmapArgument(XamlAttribute attribute, string argument)
    {
        string trimmed = argument.TrimStart();
        if (trimmed.Length == 0 || trimmed[0] is not ('\'' or '"'))
        {
            return DecodeUnquotedColorBitmapArgument(attribute, trimmed.TrimEnd());
        }

        char quote = trimmed[0];
        var result = new StringBuilder();
        for (int index = 1; index < trimmed.Length; index++)
        {
            char current = trimmed[index];
            if (current == '\\' && index + 1 < trimmed.Length)
            {
                index++;
                _ = result.Append(trimmed[index]);
            }
            else if (current == quote)
            {
                if (!string.IsNullOrWhiteSpace(trimmed[(index + 1)..]))
                {
                    throw _syntax.Error(attribute, "ColorConvertedBitmap requires one positional argument.");
                }

                return result.ToString();
            }
            else
            {
                _ = result.Append(current);
            }
        }

        throw _syntax.Error(attribute, "ColorConvertedBitmap contains an unterminated quoted argument.");
    }

    /// <summary>Removes markup escapes from an unquoted positional argument.</summary>
    /// <param name="attribute">The source attribute for diagnostics.</param>
    /// <param name="argument">The positional argument.</param>
    /// <returns>The decoded text.</returns>
    private string DecodeUnquotedColorBitmapArgument(XamlAttribute attribute, string argument)
    {
        var result = new StringBuilder(argument.Length);
        for (int index = 0; index < argument.Length; index++)
        {
            char current = argument[index];
            if (current == '\\')
            {
                if (index + 1 == argument.Length)
                {
                    throw _syntax.Error(attribute, "ColorConvertedBitmap contains an incomplete escape.");
                }

                index++;
                current = argument[index];
            }
            else if (current is ',' or '=')
            {
                throw _syntax.Error(attribute, "ColorConvertedBitmap requires one positional argument; escape commas and equals signs in the argument.");
            }

            _ = result.Append(current);
        }

        return result.ToString();
    }

    /// <summary>Checks that an extension token resolves to the presentation namespace.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="parts">The extension token parts.</param>
    private void ValidateColorBitmapNamespace(XamlAttribute attribute, string[] parts)
    {
        var element = attribute.Parent ?? throw _syntax.Error(attribute, "ColorConvertedBitmap requires an owning element.");
        var extensionNamespace = parts.Length == 1 ? element.GetDefaultNamespace() : element.GetNamespaceOfPrefix(parts[0]);
        if (parts.Length <= 2 && (parts.Length != 2 || parts[0].Length != 0) && IsColorBitmapNamespace(extensionNamespace?.NamespaceName))
        {
            return;
        }

        throw _syntax.Error(attribute, "ColorConvertedBitmap must use the presentation namespace.");
    }

    /// <summary>Emits the supported color-converted image markup with its page URI context.</summary>
    /// <param name="attribute">The source markup.</param>
    /// <param name="type">The target type.</param>
    /// <param name="variable">The target variable.</param>
    /// <param name="template">Whether this is template content.</param>
    /// <param name="markup">The extension's positional argument.</param>
    /// <param name="resource">Whether the argument is a nested static resource.</param>
    /// <param name="scope">The optional resource lookup and its deferred-attachment policy.</param>
    private void EmitColorBitmap(XamlAttribute attribute, string type, string variable, bool template, string markup, bool resource, (string? Lookup, bool? Defer) scope)
    {
        var name = attribute.Name.LocalName;
        bool imageSource = type == "global::System.Windows.Controls.Image" && name == SourcePropertyName;
        bool brushSource = type == "global::System.Windows.Media.ImageBrush" && name == "ImageSource";
        if (!imageSource && !brushSource)
        {
            throw _syntax.Error(attribute, "ColorConvertedBitmap markup is supported on Image.Source and ImageBrush.ImageSource.");
        }

        string pageUri = PageUriExpression(attribute);
        string services = $"rpfColorServices{_nextColorBitmap.ToString(CultureInfo.InvariantCulture)}";
        _nextColorBitmap++;
        const string Context = "global::System.Windows.Markup.IUriContext";
        var statements = resource && (scope.Defer ?? !template) ? _deferredStatements : _statements;
        string argument = resource ? ColorBitmapResource(attribute, markup, variable, scope.Lookup) : XamlSyntax.Quote(markup);
        _ = statements.AppendLine(CultureInfo.InvariantCulture, $"var {services} = new global::System.ComponentModel.Design.ServiceContainer();");
        _ = statements.AppendLine(
            CultureInfo.InvariantCulture,
            $"{services}.AddService(typeof({Context}), new global::System.Windows.Markup.ParserContext {{ BaseUri = {pageUri} }});");
        string value = $"(global::System.Windows.Media.ImageSource)new global::System.Windows.ColorConvertedBitmapExtension({argument}).ProvideValue({services})";
        _ = statements.AppendLine(Assignment(type, variable, name, value, template));
    }

    /// <summary>Resolves a nested static resource used as the extension's argument.</summary>
    /// <param name="attribute">The source attribute for diagnostics.</param>
    /// <param name="markup">The nested markup.</param>
    /// <param name="variable">The target image.</param>
    /// <param name="resourceLookup">The optional resource lookup with a key placeholder.</param>
    /// <returns>The expression retrieving the resource value.</returns>
    private string ColorBitmapResource(XamlAttribute attribute, string markup, string variable, string? resourceLookup)
    {
        if (!markup.EndsWith('}'))
        {
            throw _syntax.Error(attribute, "Nested ColorConvertedBitmap resource requires a closing brace.");
        }

        string key = markup[StaticResourcePrefix.Length..^1].Trim();
        string keyValue = key;
        const string KeyProperty = "ResourceKey";
        if (keyValue.StartsWith(KeyProperty, StringComparison.Ordinal) && keyValue[KeyProperty.Length..].TrimStart().StartsWith('='))
        {
            keyValue = keyValue[(keyValue.IndexOf('=') + 1)..].Trim();
        }

        if (keyValue.Contains('=') || keyValue.Contains(','))
        {
            throw _syntax.Error(attribute, "Nested ColorConvertedBitmap resource requires a string or x:Type key.");
        }

        string expression = ResourceKeyExpression(attribute, key);
        if (resourceLookup is not null)
        {
            return resourceLookup.Replace("{0}", expression, StringComparison.Ordinal);
        }

        return ResourceLookup is { } dictionary ? $"{dictionary}[{expression}]" : $"{variable}.FindResource({expression})";
    }

    /// <summary>Emits attached Canvas offsets and DockPanel docking values.</summary>
    /// <param name="attribute">The source layout attribute.</param>
    /// <param name="variable">The target visual variable.</param>
    /// <param name="template">Whether the target belongs to a template.</param>
    /// <returns>Whether a panel layout attribute was emitted.</returns>
    private bool EmitPanelLayout(XamlAttribute attribute, string variable, bool template)
    {
        var name = attribute.Name.LocalName;
        if (!IsPanelLayout(name))
        {
            return false;
        }

        var separator = name.IndexOf('.', StringComparison.Ordinal);
        var owner = $"global::System.Windows.Controls.{name[..separator]}";
        var property = name[(separator + 1)..];
        if (EmitMarkup(attribute, owner, variable, template))
        {
            return true;
        }

        var value = _values.Parse(attribute);
        var assignment = template
            ? $"{variable}.SetTemplateValue({owner}.{property}Property, {value});"
            : $"{owner}.Set{property}({variable}, {value});";
        _ = _statements.AppendLine(assignment);
        return true;
    }

    /// <summary>Emits an attached grid cell value.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="variable">The target variable.</param>
    /// <returns>Whether the attribute is a cell coordinate.</returns>
    private bool EmitGridCell(XamlAttribute attribute, string variable)
    {
        var name = attribute.Name.LocalName;
        if (name is not ("Grid.Row" or "Grid.Column" or "Grid.RowSpan" or "Grid.ColumnSpan"))
        {
            return false;
        }

        const int GridPrefixLength = 5;
        var value = _values.Parse(attribute);
        _ = _statements.AppendLine(CultureInfo.InvariantCulture, $"global::System.Windows.Controls.Grid.Set{name[GridPrefixLength..]}({variable}, {value});");
        return true;
    }

    /// <summary>Emits attached text-search metadata.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="variable">The target variable.</param>
    /// <returns>Whether the attribute supplies text-search metadata.</returns>
    private bool EmitSearchMetadata(XamlAttribute attribute, string variable)
    {
        var property = attribute.Name.LocalName switch
        {
            "TextSearch.Text" => "Text",
            "TextSearch.TextPath" => "TextPath",
            _ => null,
        };
        if (property is null)
        {
            return false;
        }

        _ = _statements.AppendLine(CultureInfo.InvariantCulture, $"global::System.Windows.Controls.TextSearch.Set{property}({variable}, {XamlSyntax.Quote(attribute.Value)});");
        return true;
    }

    /// <summary>Emits attached scrollbar visibility policies.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="variable">The target variable.</param>
    /// <param name="template">Whether the policy belongs to a template.</param>
    /// <returns>Whether the attribute supplies a scrolling policy.</returns>
    private bool EmitScrollPolicy(XamlAttribute attribute, string variable, bool template)
    {
        var property = attribute.Name.LocalName switch
        {
            "ScrollViewer.HorizontalScrollBarVisibility" => "HorizontalScrollBarVisibility",
            "ScrollViewer.VerticalScrollBarVisibility" => "VerticalScrollBarVisibility",
            "ScrollViewer.CanContentScroll" => "CanContentScroll",
            _ => null,
        };
        if (property is null)
        {
            return false;
        }

        var value = _values.Parse(attribute);
        var statement = template
            ? $"{variable}.SetTemplateValue(global::System.Windows.Controls.ScrollViewer.{property}Property, {value});"
            : $"global::System.Windows.Controls.ScrollViewer.Set{property}({variable}, {value});";
        _ = _statements.AppendLine(statement);
        return true;
    }

    /// <summary>Emits a property binding to a template owner.</summary>
    /// <param name="attribute">The binding attribute.</param>
    /// <param name="variable">The target variable.</param>
    /// <param name="template">Whether the attribute belongs to a template.</param>
    private void EmitTemplateBinding(XamlAttribute attribute, string variable, bool template) =>
        EmitTemplateBinding(attribute, variable, template, BindingTarget(attribute.Name.LocalName));

    /// <summary>Emits a property binding to an explicit dependency-property target.</summary>
    /// <param name="attribute">The binding attribute.</param>
    /// <param name="variable">The target variable.</param>
    /// <param name="template">Whether the attribute belongs to a template.</param>
    /// <param name="target">The dependency-property identity expression.</param>
    private void EmitTemplateBinding(XamlAttribute attribute, string variable, bool template, string target)
    {
        const string TemplateBindingPrefix = "{TemplateBinding ";
        if (!template || !attribute.Value.EndsWith('}'))
        {
            throw _syntax.Error(attribute, "TemplateBinding requires a template and a closing brace.");
        }

        var path = attribute.Value[TemplateBindingPrefix.Length..^1].Trim();
        if (!XamlSyntax.IsIdentifier(path))
        {
            throw _syntax.Error(attribute, "TemplateBinding requires a property name.");
        }

        _ = _statements.Append(
            CultureInfo.InvariantCulture,
            $"{variable}.SetTemplateBinding({target}, new global::System.Windows.Data.Binding({XamlSyntax.Quote(path)}) ");
        _ = _statements.AppendLine("{ RelativeSource = new global::System.Windows.Data.RelativeSource(global::System.Windows.Data.RelativeSourceMode.TemplatedParent) }, templateBinding: true);");
    }

    /// <summary>Emits a literal assignment and rejects attempts to set read-only state.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="type">The dependency-property owner type.</param>
    /// <param name="variable">The target visual variable.</param>
    /// <param name="name">The source property name.</param>
    /// <param name="template">Whether the attribute belongs to a template.</param>
    private void EmitScalar(XamlAttribute attribute, string type, string variable, string name, bool template)
    {
        if (name == "IsKeyboardFocused")
        {
            throw _syntax.Error(attribute, "IsKeyboardFocused is read-only.");
        }

        if (attribute.Parent is { } element && XamlTypes.IsCustomClrElement(element))
        {
            EmitCustomScalar(attribute, variable, name);
            return;
        }

        var value = _values.Parse(attribute);
        var assignment = Assignment(type, variable, name, value, template);
        _ = _statements.AppendLine(assignment);
    }

    /// <summary>Uses the application's CLR property to infer and convert a custom-control literal type.</summary>
    /// <param name="attribute">The literal attribute.</param>
    /// <param name="variable">The application-defined target.</param>
    /// <param name="name">The CLR property name.</param>
    private void EmitCustomScalar(XamlAttribute attribute, string variable, string name)
    {
        if (!XamlSyntax.IsIdentifier(name))
        {
            throw _syntax.Error(attribute, "Custom property names must be valid identifiers.");
        }

        UsesCustomLiteralConverter = true;
        _ = _statements.AppendLine(
            CultureInfo.InvariantCulture,
            $"global::RPF.Xaml.Generated.XamlLiteralConverter.Set({variable}, static rpfTarget => rpfTarget.{name} = default!, " +
            $"static (rpfTarget, rpfValue) => rpfTarget.{name} = rpfValue, {XamlSyntax.Quote(attribute.Value)});");
    }

    /// <summary>Emits an x:Name field or ignores the page's x:Class.</summary>
    /// <param name="attribute">The source language attribute.</param>
    /// <param name="type">The element's runtime type.</param>
    /// <param name="variable">The element's C# variable.</param>
    /// <param name="template">True inside a template factory.</param>
    private void EmitLanguage(XamlAttribute attribute, string type, string variable, bool template)
    {
        var name = attribute.Name.LocalName;
        if (name is "Class" or "Key" or "DataType")
        {
            return;
        }

        if (name != "Name")
        {
            throw _syntax.Error(attribute, $"Unsupported x:{name}.");
        }

        EmitName(attribute, type, variable, template);
    }

    /// <summary>Emits equivalent literal Name and x:Name fields with their actual page registration.</summary>
    /// <param name="attribute">The validated name attribute.</param>
    /// <param name="type">The named runtime type.</param>
    /// <param name="variable">The constructed object.</param>
    /// <param name="template">Whether this name belongs to a template instance.</param>
    private void EmitName(XamlAttribute attribute, string type, string variable, bool template)
    {
        if (attribute.Parent is { } element && element.Attribute(XamlSyntax.Language + "Name") is not null &&
            element.Attribute("Name") is not null)
        {
            throw _syntax.Error(attribute, "Name and x:Name cannot both be specified on one object.");
        }

        if (attribute.Value.StartsWith('{'))
        {
            throw _syntax.Error(attribute, "Name does not support markup extensions.");
        }

        if (!XamlSyntax.IsIdentifier(attribute.Value))
        {
            throw _syntax.Error(attribute, "Name must be a valid identifier.");
        }

        if (template || !GeneratesClassFields)
        {
            _ = _statements.AppendLine(CultureInfo.InvariantCulture, $"{variable}.Name = {XamlSyntax.Quote(attribute.Value)};");
            return;
        }

        _ = _fields.AppendLine(CultureInfo.InvariantCulture, $"internal {type} {attribute.Value} = null!;");
        _ = _statements.AppendLine(CultureInfo.InvariantCulture, $"this.{attribute.Value} = {variable}; {variable}.Name = {XamlSyntax.Quote(attribute.Value)};");
        if (PageNameScope is not { } scope)
        {
            return;
        }

        _ = _statements.AppendLine(CultureInfo.InvariantCulture, $"{scope}?.RegisterName({XamlSyntax.Quote(attribute.Value)}, {variable});");
    }

    /// <summary>Emits a nullable-sender adapter for a named event method.</summary>
    /// <param name="attribute">The click handler attribute.</param>
    /// <param name="variable">The sender visual's variable.</param>
    /// <param name="eventName">The event member name.</param>
    private void EmitEvent(XamlAttribute attribute, string variable, string eventName)
    {
        if (!XamlSyntax.IsIdentifier(attribute.Value))
        {
            throw _syntax.Error(attribute, $"{eventName} requires a method name.");
        }

        _ = _statements.AppendLine(
            CultureInfo.InvariantCulture,
            $"{variable}.{eventName} += (rpfSender, rpfEventArgs) => this.{attribute.Value}(rpfSender ?? {variable}, rpfEventArgs);");
    }

    /// <summary>Emits a resource lookup or a live property reference.</summary>
    /// <param name="attribute">The resource attribute.</param>
    /// <param name="type">The owning type.</param>
    /// <param name="variable">The owning variable.</param>
    /// <param name="template">Whether the variable belongs to a template factory.</param>
    private void EmitResource(XamlAttribute attribute, string type, string variable, bool template)
    {
        var browserSource = attribute.Name.LocalName == SourcePropertyName && attribute.Parent?.Name == XamlName.Get("WebBrowser", PresentationNamespace);
        var key = ResourceKey(attribute);
        if (attribute.Value.StartsWith(DynamicResourcePrefix, StringComparison.Ordinal))
        {
            if (attribute.Name.LocalName == "GroupStyleSelector")
            {
                throw _syntax.Error(attribute, "GroupStyleSelector is a CLR delegate and does not support DynamicResource.");
            }

            if (browserSource)
            {
                throw _syntax.Error(attribute, "WebBrowser.Source is a CLR property and does not support DynamicResource.");
            }

            EmitDynamicResource(type, variable, attribute.Name.LocalName, key, template);
            return;
        }

        EmitStaticResource(attribute, type, variable, template, key);
    }

    /// <summary>Validates and returns a resource markup key.</summary>
    /// <param name="attribute">The resource attribute.</param>
    /// <returns>The resource key.</returns>
    private string ResourceKey(XamlAttribute attribute)
    {
        var prefix = attribute.Value.StartsWith(DynamicResourcePrefix, StringComparison.Ordinal)
            ? DynamicResourcePrefix
            : StaticResourcePrefix;
        if (!attribute.Value.EndsWith('}'))
        {
            throw _syntax.Error(attribute, "Resource markup requires a closing brace.");
        }

        return ResourceKey(attribute, prefix);
    }

    /// <summary>Parses the resource key while retaining diagnostics on the original attribute.</summary>
    /// <param name="attribute">The resource markup attribute.</param>
    /// <param name="prefix">The resource markup prefix.</param>
    /// <returns>The validated string or Type resource key expression.</returns>
    private string ResourceKey(XamlAttribute attribute, string prefix) => ResourceKeyExpression(attribute, attribute.Value[prefix.Length..^1]);

    /// <summary>Converts a resource key's text to a string or Type expression.</summary>
    /// <param name="attribute">The source attribute for diagnostics and namespaces.</param>
    /// <param name="value">The resource key text.</param>
    /// <returns>The generated key expression.</returns>
    private string ResourceKeyExpression(XamlAttribute attribute, string value)
    {
        var key = value.Trim();
        const string KeyProperty = "ResourceKey";
        if (key.StartsWith(KeyProperty, StringComparison.Ordinal) && key[KeyProperty.Length..].TrimStart().StartsWith('='))
        {
            key = key[(key.IndexOf('=') + 1)..].Trim();
        }

        const string TypePrefix = "{x:Type ";
        if (key.StartsWith(TypePrefix, StringComparison.Ordinal) && key.EndsWith('}'))
        {
            var type = key[TypePrefix.Length..^1].Trim();
            if (attribute.Parent is { } parent && IsResourceKeyType(parent, type))
            {
                return $"typeof({XamlTypes.ResolveType(parent, type)})";
            }

            throw _syntax.Error(attribute, "Resource markup requires a valid x:Type key.");
        }

        if (key.Length == 0 || key.Contains('{', StringComparison.Ordinal) || key.Contains('}', StringComparison.Ordinal))
        {
            throw _syntax.Error(attribute, "Resource markup requires a string key or x:Type key.");
        }

        return XamlSyntax.Quote(key);
    }

    /// <summary>Emits a deferred static resource assignment.</summary>
    /// <param name="attribute">The resource attribute.</param>
    /// <param name="type">The owning type.</param>
    /// <param name="variable">The owning variable.</param>
    /// <param name="template">Whether the variable belongs to a template factory.</param>
    /// <param name="key">The resource key.</param>
    private void EmitStaticResource(XamlAttribute attribute, string type, string variable, bool template, string key)
    {
        var property = attribute.Name.LocalName;
        var valueType = ResourceValueType(attribute);
        var statements = template ? _statements : _deferredStatements;
        var lookup = ResourceLookup is { } dictionary
            ? $"{dictionary}[{key}]"
            : $"{variable}.FindResource({key})";
        var assignment = Assignment(type, variable, property, $"({valueType}){lookup}", template);
        _ = statements.AppendLine(assignment);
    }

    /// <summary>Emits live resource references with the correct dependency-property owner.</summary>
    /// <param name="type">The owning runtime type.</param>
    /// <param name="variable">The target visual variable.</param>
    /// <param name="property">The source property name.</param>
    /// <param name="key">The validated resource key.</param>
    /// <param name="template">Whether the reference belongs to template content.</param>
    private void EmitDynamicResource(string type, string variable, string property, string key, bool template)
    {
        var method = template ? "SetTemplateResourceReference" : "SetResourceReference";
        var target = IsAttachedProperty(property)
            ? BindingTarget(property)
            : $"{type}.{property}Property";
        _ = _statements.AppendLine(CultureInfo.InvariantCulture, $"{variable}.{method}({target}, {key});");
    }

    /// <summary>Maps resource assignments to their CLR types.</summary>
    /// <param name="attribute">The resource attribute.</param>
    /// <returns>The fully qualified cast type.</returns>
    private string ResourceValueType(XamlAttribute attribute)
    {
        var name = attribute.Name.LocalName;
        var element = attribute.Parent?.Name;
        if (name == SourcePropertyName && element is { NamespaceName: PresentationNamespace, LocalName: "Image" })
        {
            return "global::System.Windows.Media.ImageSource";
        }

        if (name == SourcePropertyName && element is { NamespaceName: PresentationNamespace, LocalName: "MediaElement" or "WebBrowser" })
        {
            return "global::System.Uri";
        }

        var property = name.StartsWith(ToolTipServicePrefix, StringComparison.Ordinal) ? name[ToolTipServicePrefix.Length..] : name;
        return ResourceTypes.TryGetValue(property, out var type)
            ? type
            : throw _syntax.Error(attribute, "Unsupported resource property.");
    }

    /// <summary>Emits a parsed binding expression.</summary>
    /// <param name="attribute">The binding attribute.</param>
    /// <param name="variable">The bound visual's variable.</param>
    /// <param name="template">Whether the binding belongs to a template.</param>
    private void EmitBinding(XamlAttribute attribute, string variable, bool template) =>
        EmitBinding(attribute, variable, template, BindingTarget(attribute));

    /// <summary>Emits a parsed binding expression for an explicit target identity.</summary>
    /// <param name="attribute">The binding attribute.</param>
    /// <param name="variable">The bound visual's variable.</param>
    /// <param name="template">Whether the binding belongs to template content.</param>
    /// <param name="target">The dependency-property identity or CLR property name.</param>
    private void EmitBinding(XamlAttribute attribute, string variable, bool template, string target)
    {
        var lookup = ResourceLookup is { } dictionary
            ? $"{dictionary}[{{0}}]"
            : $"{variable}.FindResource({{0}})";
        var binding = _bindings.Parse(attribute, lookup);
        var method = template ? "SetTemplateBinding" : "SetBinding";

        // Converter resources on ancestors cannot be resolved until the target is attached.
        var statements = !template && ResourceLookup is null && attribute.Value.Contains(StaticResourcePrefix, StringComparison.Ordinal)
            ? _deferredStatements
            : _statements;
        _ = statements.AppendLine(
            CultureInfo.InvariantCulture,
            $"{variable}.{method}({target}, {binding});");
    }
}
