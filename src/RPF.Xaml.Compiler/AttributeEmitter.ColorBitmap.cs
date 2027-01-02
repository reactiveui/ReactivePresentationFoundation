// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Emits color-converted bitmap markup.</summary>
internal sealed partial class AttributeEmitter
{
    /// <summary>Framework controls with supported object-valued content.</summary>
    private static readonly HashSet<string> ColorBitmapContentOwners =
    [
        with(comparer: StringComparer.Ordinal),
        "global::System.Windows.Window",
        "global::System.Windows.Controls.Button",
        "global::System.Windows.Controls.ContentControl",
        "global::System.Windows.Controls.ContentPresenter",
        "global::System.Windows.Controls.UserControl",
        "global::System.Windows.Controls.Label",
        "global::System.Windows.Controls.CheckBox",
        "global::System.Windows.Controls.RadioButton",
        "global::System.Windows.Controls.HeaderedContentControl",
        "global::System.Windows.Controls.GroupBox",
        "global::System.Windows.Controls.Expander",
        "global::System.Windows.Controls.ScrollViewer",
        "global::System.Windows.Controls.ListBoxItem",
        "global::System.Windows.Controls.ComboBoxItem",
        "global::System.Windows.Controls.TabItem",
        "global::System.Windows.Controls.ToolTip",
        "global::System.Windows.Controls.Primitives.RepeatButton",
    ];

    /// <summary>Framework header owners and the declaring base of their Header property.</summary>
    private static readonly Dictionary<string, string> ColorBitmapHeaderOwners = new(StringComparer.Ordinal)
    {
        ["global::System.Windows.Controls.HeaderedContentControl"] = "HeaderedContentControl",
        ["global::System.Windows.Controls.GroupBox"] = "HeaderedContentControl",
        ["global::System.Windows.Controls.Expander"] = "HeaderedContentControl",
        ["global::System.Windows.Controls.TabItem"] = "HeaderedContentControl",
        ["global::System.Windows.Controls.HeaderedItemsControl"] = "HeaderedItemsControl",
        ["global::System.Windows.Controls.MenuItem"] = "HeaderedItemsControl",
    };

    /// <summary>Recognizes supported unqualified and owner-qualified content attributes.</summary>
    /// <param name="type">The resolved framework control type.</param>
    /// <param name="name">The attribute's local name.</param>
    /// <returns>Whether the attribute names that control's Content property.</returns>
    internal static bool IsColorBitmapContentProperty(string type, string name)
    {
        if (!ColorBitmapContentOwners.Contains(type))
        {
            return false;
        }

        string owner = type[(type.LastIndexOf('.') + 1)..];
        return name == "Content" || name == $"{owner}.Content" ||
            (name == "ContentControl.Content" && owner != "ContentPresenter");
    }

    /// <summary>Gets the value cast needed by a supported writable custom property.</summary>
    /// <param name="semantics">The application's symbol context.</param>
    /// <param name="receiver">The target element type.</param>
    /// <param name="name">The property name.</param>
    /// <returns>An empty string or a qualified cast type; null means the property is unsupported.</returns>
    private static string? ColorBitmapPropertyCast(CompiledBindingSemantics semantics, Microsoft.CodeAnalysis.INamedTypeSymbol receiver, string name)
    {
        if (semantics.Member(receiver, name) is not Microsoft.CodeAnalysis.IPropertySymbol
            { IsIndexer: false, SetMethod: { IsInitOnly: false } setter } property || !semantics.Accessible(setter))
        {
            return null;
        }

        return property.Type.SpecialType == Microsoft.CodeAnalysis.SpecialType.System_Object
            ? string.Empty
            : property.Type.WithNullableAnnotation(Microsoft.CodeAnalysis.NullableAnnotation.NotAnnotated).ToDisplayString() switch
            {
                "System.Windows.Media.ImageSource" => string.Empty,
                "System.Windows.Media.Imaging.BitmapSource" => "global::System.Windows.Media.Imaging.BitmapSource",
                "System.Windows.Media.Imaging.ColorConvertedBitmap" => "global::System.Windows.Media.Imaging.ColorConvertedBitmap",
                _ => null,
            };
    }

    /// <summary>Recognizes unqualified and owner-qualified source attributes on Image.</summary>
    /// <param name="type">The target type.</param>
    /// <param name="name">The attribute name.</param>
    /// <returns>Whether the attribute targets Image.Source.</returns>
    private static bool IsColorBitmapImageSource(string type, string name) =>
        type == "global::System.Windows.Controls.Image" && name is SourcePropertyName or "Image.Source";

    /// <summary>Recognizes unqualified and owner-qualified source attributes on ImageBrush.</summary>
    /// <param name="type">The target type.</param>
    /// <param name="name">The attribute name.</param>
    /// <returns>Whether the attribute targets ImageBrush.ImageSource.</returns>
    private static bool IsColorBitmapBrushSource(string type, string name) =>
        type == "global::System.Windows.Media.ImageBrush" && name is "ImageSource" or "ImageBrush.ImageSource";

    /// <summary>Recognizes supported direct or inherited Header attribute names.</summary>
    /// <param name="type">The resolved control type.</param>
    /// <param name="name">The attribute name.</param>
    /// <returns>Whether the attribute targets the control's header.</returns>
    private static bool IsColorBitmapHeaderProperty(string type, string name)
    {
        if (!ColorBitmapHeaderOwners.TryGetValue(type, out string? baseOwner))
        {
            return false;
        }

        string owner = type[(type.LastIndexOf('.') + 1)..];
        return name == "Header" || name == $"{owner}.Header" || name == $"{baseOwner}.Header";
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

        string markup = ColorBitmapMarkup(attribute, parts, end, out ColorBitmapArgumentKind kind);
        EmitColorBitmap(attribute, type, variable, template, markup, kind, (resourceLookup, deferResource));
        return true;
    }

    /// <summary>Validates the extension namespace and extracts its positional text.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="parts">The extension token parts.</param>
    /// <param name="end">The character following the extension name.</param>
    /// <param name="kind">The parsed positional argument kind.</param>
    /// <returns>The positional argument.</returns>
    private string ColorBitmapMarkup(XamlAttribute attribute, string[] parts, int end, out ColorBitmapArgumentKind kind)
    {
        string text = attribute.Value;
        ValidateColorBitmapNamespace(attribute, parts);
        if (end < 0 || !text.EndsWith('}') || (text[end] == '}' && end != text.Length - 1))
        {
            throw _syntax.Error(attribute, "ColorConvertedBitmap markup requires a closing brace.");
        }

        string argument = text[end] == '}' ? string.Empty : text[(end + 1)..^1];
        string nested = argument.Trim();
        if (nested.StartsWith(StaticResourcePrefix, StringComparison.Ordinal))
        {
            kind = ColorBitmapArgumentKind.Resource;
            return nested;
        }

        if (StaticMemberMarkup.TryParse(attribute, _syntax, nested, out string expression))
        {
            kind = ColorBitmapArgumentKind.StaticMember;
            return expression;
        }

        kind = ColorBitmapArgumentKind.Literal;
        return DecodeColorBitmapArgument(attribute, argument);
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
    /// <param name="kind">The parsed positional argument kind.</param>
    /// <param name="scope">The optional resource lookup and its deferred-attachment policy.</param>
    private void EmitColorBitmap(XamlAttribute attribute, string type, string variable, bool template, string markup, ColorBitmapArgumentKind kind, (string? Lookup, bool? Defer) scope)
    {
        bool customTarget = IsCustomColorBitmapTarget(attribute, type, template, out string? customCast);
        string property = customTarget ? attribute.Name.LocalName : ColorBitmapTargetProperty(attribute, type);
        string pageUri = PageUriExpression(attribute);
        string services = $"rpfColorServices{_nextColorBitmap.ToString(CultureInfo.InvariantCulture)}";
        _nextColorBitmap++;
        const string Context = "global::System.Windows.Markup.IUriContext";
        var statements = kind == ColorBitmapArgumentKind.Resource && (scope.Defer ?? !template) ? _deferredStatements : _statements;
        string argument = kind switch
        {
            ColorBitmapArgumentKind.Resource => ColorBitmapResource(attribute, markup, variable, scope.Lookup),
            ColorBitmapArgumentKind.StaticMember => markup,
            _ => XamlSyntax.Quote(markup),
        };
        _ = statements.AppendLine(CultureInfo.InvariantCulture, $"var {services} = new global::System.ComponentModel.Design.ServiceContainer();");
        _ = statements.AppendLine(
            CultureInfo.InvariantCulture,
            $"{services}.AddService(typeof({Context}), new global::System.Windows.Markup.ParserContext {{ BaseUri = {pageUri} }});");
        string value = $"(global::System.Windows.Media.ImageSource)new global::System.Windows.ColorConvertedBitmapExtension({argument}).ProvideValue({services})";
        string assignment = customTarget ? CustomColorBitmapAssignment(type, variable, property, (value, customCast), template) : Assignment(type, variable, property, value, template);
        _ = statements.AppendLine(assignment);
    }

    /// <summary>Assigns a custom property, using template or dependency-property storage where it applies.</summary>
    /// <param name="type">The resolved element type.</param>
    /// <param name="variable">The target variable.</param>
    /// <param name="property">The custom property name.</param>
    /// <param name="image">The converted image expression and the cast its CLR property needs.</param>
    /// <param name="template">Whether the element belongs to a template.</param>
    /// <returns>The generated assignment.</returns>
    /// <remarks>The property system rejects an unsuitable image with the same ArgumentException as WPF, so a cast must not fail first.</remarks>
    private string CustomColorBitmapAssignment(string type, string variable, string property, (string Value, string? Cast) image, bool template)
    {
        if (template)
        {
            return $"{variable}.SetTemplateValue({type}.@{property}Property, {image.Value});";
        }

        if (string.IsNullOrEmpty(image.Cast))
        {
            return $"{variable}.@{property} = {image.Value};";
        }

        return _syntax.Semantics is { } semantics && semantics.FindType(type) is { } receiver && semantics.DependencyProperty(receiver, property) is not null
            ? $"{variable}.SetValue({type}.@{property}Property, {image.Value});"
            : $"{variable}.@{property} = ({image.Cast})({image.Value});";
    }

    /// <summary>Checks application-defined image or object properties using compile-time symbols.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="type">The resolved element type.</param>
    /// <param name="template">Whether the element is in template content.</param>
    /// <param name="cast">The cast required for the property type.</param>
    /// <returns>Whether a supported custom property was found.</returns>
    private bool IsCustomColorBitmapTarget(XamlAttribute attribute, string type, bool template, out string? cast)
    {
        cast = null;
        if (attribute.Parent is not { } owner || !XamlTypes.IsCustomClrElement(owner) || attribute.Name.LocalName.Contains('.', StringComparison.Ordinal) ||
            _syntax.Semantics is not { } semantics || semantics.FindType(type) is not { } receiver || !CompiledBindingSemantics.IsFrameworkElement(receiver))
        {
            return false;
        }

        cast = ColorBitmapPropertyCast(semantics, receiver, attribute.Name.LocalName);
        if (cast is null)
        {
            return false;
        }

        if (!template || semantics.DependencyProperty(receiver, attribute.Name.LocalName) is not null)
        {
            return true;
        }

        throw _syntax.Error(attribute, "A custom ColorConvertedBitmap template target requires a dependency property.");
    }

    /// <summary>Validates and normalizes the supported target property.</summary>
    /// <param name="attribute">The target attribute.</param>
    /// <param name="type">The target type.</param>
    /// <returns>The property name used by generated code.</returns>
    private string ColorBitmapTargetProperty(XamlAttribute attribute, string type)
    {
        string name = attribute.Name.LocalName;
        if (IsColorBitmapImageSource(type, name))
        {
            ValidateColorBitmapImageSource(attribute);
            return SourcePropertyName;
        }

        if (IsColorBitmapBrushSource(type, name))
        {
            return "ImageSource";
        }

        if (IsColorBitmapContentProperty(type, name))
        {
            return "Content";
        }

        if (IsColorBitmapHeaderProperty(type, name))
        {
            ValidateColorBitmapHeader(attribute, type);
            return "Header";
        }

        throw _syntax.Error(attribute, "ColorConvertedBitmap markup requires a supported image source, content or header property.");
    }

    /// <summary>Rejects repeated assignments to the same header.</summary>
    /// <param name="attribute">The converted header attribute.</param>
    /// <param name="type">The resolved control type.</param>
    private void ValidateColorBitmapHeader(XamlAttribute attribute, string type)
    {
        if (attribute.Parent is not { } parent)
        {
            return;
        }

        foreach (var other in parent.Attributes())
        {
            if (!ReferenceEquals(attribute, other) && other.Name.Namespace == XamlNamespace.None && IsColorBitmapHeaderProperty(type, other.Name.LocalName))
            {
                throw _syntax.Error(other, "A Header property accepts only one value.");
            }
        }

        foreach (var child in parent.Elements())
        {
            if (child.Name.Namespace == parent.Name.Namespace && IsColorBitmapHeaderProperty(type, child.Name.LocalName))
            {
                throw _syntax.Error(child, "A Header property accepts only one value.");
            }
        }
    }

    /// <summary>Rejects assigning the same Image.Source through both attribute spellings.</summary>
    /// <param name="attribute">The converted source attribute.</param>
    private void ValidateColorBitmapImageSource(XamlAttribute attribute)
    {
        if (attribute.Parent is not { } owner || owner.Attribute(SourcePropertyName) is null || owner.Attribute("Image.Source") is null)
        {
            return;
        }

        throw _syntax.Error(attribute, "Image.Source cannot be assigned twice.");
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

        return ResourceLookup is { } dictionary ? $"{dictionary}[{expression}]" : StaticResourceLookup(attribute, variable, expression);
    }
}
