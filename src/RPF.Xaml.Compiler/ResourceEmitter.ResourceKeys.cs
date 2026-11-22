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
}
