// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Compiles supported image-brush property elements.</summary>
internal sealed partial class ResourceEmitter
{
    /// <summary>Checks text directly inside a brush without examining property-element values.</summary>
    /// <param name="element">The brush declaration.</param>
    /// <returns>Whether the brush has non-whitespace direct text.</returns>
    internal static bool HasImageBrushDirectText(XamlElement element)
    {
        foreach (var node in element.Nodes())
        {
            if (node is XamlText text && !string.IsNullOrWhiteSpace(text.Value))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Compiles the source and opacity property elements without duplicate assignments.</summary>
    /// <param name="element">The image brush.</param>
    /// <param name="variable">The brush variable.</param>
    /// <param name="dictionary">The resource dictionary.</param>
    private void EmitImageBrushPropertyElements(XamlElement element, string variable, string dictionary)
    {
        bool sourceSeen = HasImageBrushSourceAttribute(element);
        bool opacitySeen = element.Attribute(OpacityName) is not null;
        foreach (var property in element.Elements())
        {
            if (property.Name == XamlName.Get("ImageBrush.ImageSource", XamlTypes.PresentationNamespace))
            {
                if (sourceSeen)
                {
                    throw _syntax.Error(property, "ImageBrush.ImageSource cannot be assigned twice.");
                }

                sourceSeen = true;
                EmitImageBrushSourceElement(property, variable, dictionary);
            }
            else if (property.Name == XamlName.Get("ImageBrush.Opacity", XamlTypes.PresentationNamespace) ||
                property.Name == XamlName.Get("Brush.Opacity", XamlTypes.PresentationNamespace))
            {
                if (opacitySeen)
                {
                    throw _syntax.Error(property, "ImageBrush.Opacity cannot be assigned twice.");
                }

                opacitySeen = true;
                EmitImageBrushOpacityElement(property, variable, dictionary);
            }
            else
            {
                throw _syntax.Error(property, "ImageBrush does not support child content.");
            }
        }
    }

    /// <summary>Compiles supported opacity property content.</summary>
    /// <param name="property">The opacity property element.</param>
    /// <param name="variable">The brush variable.</param>
    /// <param name="dictionary">The resource dictionary.</param>
    private void EmitImageBrushOpacityElement(XamlElement property, string variable, string dictionary)
    {
        const string diagnostic = "ImageBrush.Opacity requires a numeric literal, Double, Binding or resource object.";
        _syntax.RejectAttributes(property, diagnostic);
        if (!property.HasElements)
        {
            Append($"{variable}.Opacity = {EmitDoubleText(property, property.Value)};");
            return;
        }

        if (HasImageBrushDirectText(property))
        {
            throw _syntax.Error(property, diagnostic);
        }

        var binding = _syntax.SingleChild(property, diagnostic);
        if (binding.Attribute(XamlSyntax.Language + "Key") is not null)
        {
            throw _syntax.Error(binding, diagnostic);
        }

        if (binding.Name == XamlName.Get("Binding", XamlTypes.PresentationNamespace))
        {
            EmitImageBrushBindingObject(binding, variable, dictionary, opacity: true);
            return;
        }

        if (binding.Name == XamlName.Get(nameof(Double), "clr-namespace:System;assembly=mscorlib"))
        {
            Append($"{variable}.Opacity = {EmitDoubleResource(binding)};");
            return;
        }

        if (TryEmitOpacityResourceObject(binding, variable, dictionary))
        {
            return;
        }

        throw _syntax.Error(binding, diagnostic);
    }

    /// <summary>Compiles a static or dynamic opacity resource object.</summary>
    /// <param name="element">The resource extension.</param>
    /// <param name="variable">The brush variable.</param>
    /// <param name="dictionary">The containing dictionary.</param>
    /// <returns>Whether the declaration was handled.</returns>
    private bool TryEmitOpacityResourceObject(XamlElement element, string variable, string dictionary)
    {
        bool isDynamic = element.Name == XamlName.Get("DynamicResourceExtension", XamlTypes.PresentationNamespace);
        if (!isDynamic && element.Name != XamlName.Get("StaticResourceExtension", XamlTypes.PresentationNamespace))
        {
            return false;
        }

        ValidateAttributes(element, ["ResourceKey"]);
        if (element.HasElements || !string.IsNullOrWhiteSpace(element.Value))
        {
            throw _syntax.Error(element, "Opacity resource objects do not support child content.");
        }

        var attribute = element.Attribute("ResourceKey") ?? throw _syntax.Error(element, "Opacity resource objects require ResourceKey.");
        string key = ObjectResourceKey(element, attribute);
        if (isDynamic)
        {
            EmitDynamicImageBrushOpacity(variable, key);
        }
        else
        {
            EmitStaticImageBrushOpacity(element, key, variable, dictionary);
        }

        return true;
    }
}
