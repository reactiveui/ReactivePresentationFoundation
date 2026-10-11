// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Validates resource keys used by generated dictionary and expression code.</summary>
internal sealed partial class ResourceEmitter
{
    /// <summary>Validates a simple or namespace-qualified resource key Type.</summary>
    /// <param name="element">The namespace context.</param>
    /// <param name="type">The Type reference.</param>
    /// <returns>Whether the reference can safely produce a resolved Type expression.</returns>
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

    /// <summary>Compiles a resource markup key with optional named-argument syntax.</summary>
    /// <param name="setter">The namespace context.</param>
    /// <param name="attribute">The markup-bearing attribute.</param>
    /// <param name="prefix">The resource extension prefix.</param>
    /// <returns>The string or type key expression.</returns>
    private string ResourceMarkupKey(XamlElement setter, XamlAttribute attribute, string prefix)
    {
        if (!attribute.Value.EndsWith('}'))
        {
            throw _syntax.Error(attribute, "Resource markup requires a closing brace.");
        }

        var key = attribute.Value[prefix.Length..^1].Trim();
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

    /// <summary>Compiles an extension object's resource key without trimming literal text.</summary>
    /// <param name="element">The namespace context.</param>
    /// <param name="attribute">The key attribute.</param>
    /// <returns>The generated key expression.</returns>
    private string ObjectResourceKey(XamlElement element, XamlAttribute attribute)
    {
        const string escape = "{}";
        string value = attribute.Value;
        if (value.StartsWith(escape, StringComparison.Ordinal))
        {
            return XamlSyntax.Quote(value[escape.Length..]);
        }

        return value.StartsWith('{') ? ResourceKeyExpression(element, attribute, value) : XamlSyntax.Quote(value);
    }

    /// <summary>Compiles a static resource object used as an image-brush source.</summary>
    /// <param name="element">The extension declaration.</param>
    /// <param name="variable">The brush variable.</param>
    /// <param name="dictionary">The containing resource dictionary.</param>
    private void EmitStaticImageBrushSourceElement(XamlElement element, string variable, string dictionary)
    {
        ValidateAttributes(element, ["ResourceKey"]);
        if (element.HasElements || !string.IsNullOrWhiteSpace(element.Value))
        {
            throw _syntax.Error(element, "StaticResourceExtension does not support child content.");
        }

        var attribute = element.Attribute("ResourceKey") ?? throw _syntax.Error(element, "StaticResourceExtension requires ResourceKey.");
        string key = ObjectResourceKey(element, attribute);
        if (_inlineOwner is not null)
        {
            EmitInlineImageBrushKey(key, variable);
            return;
        }

        EmitKeyedImageBrushReference(element, key, variable, dictionary);
    }

    /// <summary>Resolves a keyed brush source in its dictionary and enclosing lexical scopes.</summary>
    /// <param name="element">The resource declaration.</param>
    /// <param name="key">The generated key expression.</param>
    /// <param name="variable">The brush variable.</param>
    /// <param name="dictionary">The containing dictionary.</param>
    private void EmitKeyedImageBrushReference(XamlElement element, string key, string variable, string dictionary)
    {
        string lookup = ImageBrushColorBitmapLookup(element, dictionary).Replace("{0}", key, StringComparison.Ordinal);
        Append($"{variable}.ImageSource = (global::System.Windows.Media.ImageSource)({lookup});");
    }

    /// <summary>Installs a dynamic resource expression on image-brush opacity.</summary>
    /// <param name="element">The brush declaration.</param>
    /// <param name="attribute">The resource markup.</param>
    /// <param name="variable">The brush variable.</param>
    private void EmitDynamicImageBrushOpacity(XamlElement element, XamlAttribute attribute, string variable)
    {
        string key = DynamicSetterKey(element, attribute);
        EmitDynamicImageBrushOpacity(variable, key);
    }

    /// <summary>Installs a dynamic opacity resource using a compiled key.</summary>
    /// <param name="variable">The brush variable.</param>
    /// <param name="key">The generated key expression.</param>
    private void EmitDynamicImageBrushOpacity(string variable, string key)
    {
        Append($"{variable}.SetValue(global::System.Windows.Media.Brush.OpacityProperty, " +
            $"new global::System.Windows.DynamicResourceExtension({key}).ProvideValue(null!));");
    }

    /// <summary>Compiles supported opacity resource expressions.</summary>
    /// <param name="element">The brush declaration.</param>
    /// <param name="attribute">The property attribute.</param>
    /// <param name="variable">The brush variable.</param>
    /// <param name="dictionary">The containing dictionary.</param>
    /// <returns>Whether the attribute was handled.</returns>
    private bool TryEmitImageBrushOpacityResource(XamlElement element, XamlAttribute attribute, string variable, string dictionary)
    {
        if (attribute.Name.LocalName != OpacityName)
        {
            return false;
        }

        if (attribute.Value.StartsWith(DynamicPrefix, StringComparison.Ordinal))
        {
            EmitDynamicImageBrushOpacity(element, attribute, variable);
            return true;
        }

        if (attribute.Value.StartsWith("{Binding", StringComparison.Ordinal) &&
            (_inlineOwner is not null || element.Attribute(XamlSyntax.Language + "Key") is not null))
        {
            EmitImageBrushBinding(attribute, variable, dictionary, opacity: true);
            return true;
        }

        if (!attribute.Value.StartsWith(StaticPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        EmitStaticImageBrushOpacity(element, attribute, variable, dictionary);
        return true;
    }

    /// <summary>Resolves a static opacity resource in the brush's lexical scope.</summary>
    /// <param name="element">The brush declaration.</param>
    /// <param name="attribute">The resource markup.</param>
    /// <param name="variable">The brush variable.</param>
    /// <param name="dictionary">The containing dictionary.</param>
    private void EmitStaticImageBrushOpacity(XamlElement element, XamlAttribute attribute, string variable, string dictionary)
    {
        string key = ResourceMarkupKey(element, attribute, StaticPrefix);
        EmitStaticImageBrushOpacity(element, key, variable, dictionary);
    }

    /// <summary>Resolves static opacity with a compiled key.</summary>
    /// <param name="element">The brush or resource declaration.</param>
    /// <param name="key">The generated key expression.</param>
    /// <param name="variable">The brush variable.</param>
    /// <param name="dictionary">The containing dictionary.</param>
    private void EmitStaticImageBrushOpacity(XamlElement element, string key, string variable, string dictionary)
    {
        string lookup = ImageBrushColorBitmapLookup(element, dictionary).Replace("{0}", key, StringComparison.Ordinal);
        string assignment = $"{variable}.Opacity = (double)({lookup});";
        if (_inlineOwner is not null && !_inlineTemplate)
        {
            _ = _emitter.DeferredStatements.AppendLine(assignment);
            return;
        }

        Append(assignment);
    }
}
