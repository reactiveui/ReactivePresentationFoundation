// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Xaml.Compiler;

/// <summary>Validates bounded Content owners and emits ordinary statically checked assignments.</summary>
internal sealed partial class XamlEmitter
{
    /// <summary>The diagnostic for repeated content values.</summary>
    private const string MultipleContentValues = "A Content property accepts only one value.";

    /// <summary>Recognizes only the two actual canonical interface contracts admitted in this slice.</summary>
    /// <param name="element">The source object.</param>
    /// <returns>Whether its exact framework type has the proven markup interface.</returns>
    private static bool IsCanonicalContentMarkupOwner(XamlElement element) => Resolve(element) is
        "global::System.Windows.Controls.ContentControl" or "global::System.Windows.Controls.UserControl";

    /// <summary>Recognizes explicitly selected Content without inspecting application type metadata.</summary>
    /// <param name="element">The actual source owner.</param>
    /// <returns>Whether a Content property is selected.</returns>
    private static bool HasExplicitContent(XamlElement element)
    {
        foreach (var child in element.Elements())
        {
            if (child.Name.LocalName.EndsWith(".Content", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks the actual namespace of an existing supported framework Content declaration.</summary>
    /// <param name="property">The source property QName.</param>
    /// <param name="owner">Its declaring local name.</param>
    /// <returns>Whether the QName denotes a known framework Content owner.</returns>
    private static bool IsFrameworkContentOwner(XamlElement property, string owner)
    {
        if (!ContentTypes.Contains(owner))
        {
            return false;
        }

        return property.Name.NamespaceName == XamlTypes.PresentationNamespace ||
            (property.Name.NamespaceName.StartsWith("clr-namespace:", StringComparison.Ordinal) &&
            !XamlTypes.IsCustomClrElement(new(property.Name.Namespace + owner)));
    }

    /// <summary>Recognizes real content values without counting unrelated property/resource elements.</summary>
    /// <param name="node">The next original XML node.</param>
    /// <returns>Whether it assigns a content value.</returns>
    private static bool IsContentAssignment(XamlNode node) => node switch
    {
        XamlElement element => !element.Name.LocalName.Contains('.', StringComparison.Ordinal) || element.Name.LocalName.EndsWith(".Content", StringComparison.Ordinal),
        XamlText text => text.IsCData || !string.IsNullOrWhiteSpace(text.Value),
        _ => false,
    };

    /// <summary>Rejects multiple assignments while leaving custom implicit interface policy to the application.</summary>
    /// <param name="element">The actual source owner.</param>
    private void ValidateContentAssignments(XamlElement element)
    {
        if (!HasExplicitContent(element) && (XamlTypes.IsCustomClrElement(element) || !ContentTypes.Contains(element.Name.LocalName)))
        {
            return;
        }

        var count = CountContentAttributes(element);
        foreach (var node in element.Nodes())
        {
            if (IsContentAssignment(node))
            {
                count++;
                if (count > 1)
                {
                    throw _syntax.Error(node, MultipleContentValues);
                }
            }
        }
    }

    /// <summary>Counts supported content attributes and rejects repeated attributes.</summary>
    /// <param name="element">The content owner.</param>
    /// <returns>The count of content attributes.</returns>
    private int CountContentAttributes(XamlElement element)
    {
        var count = 0;
        string type = Resolve(element);
        foreach (var attribute in element.Attributes())
        {
            if (attribute.Name.Namespace == XamlNamespace.None &&
                (attribute.Name.LocalName == "Content" || AttributeEmitter.IsColorBitmapContentProperty(type, attribute.Name.LocalName)))
            {
                count++;
                if (count > 1)
                {
                    throw _syntax.Error(attribute, MultipleContentValues);
                }
            }
        }

        return count;
    }

    /// <summary>Emits one explicit Content value after namespace-aware static owner selection.</summary>
    /// <param name="property">The explicit source property.</param>
    /// <param name="variable">The actual owner variable.</param>
    /// <param name="template">Whether its object value belongs to a template.</param>
    /// <returns>Whether Content was emitted.</returns>
    private bool EmitContentProperty(XamlElement property, string variable, bool template)
    {
        var parts = property.Name.LocalName.Split('.');
        if (parts[1] != "Content")
        {
            return false;
        }

        if (parts.Length != 2)
        {
            throw _syntax.Error(property, "Unsupported Content property owner.");
        }

        var target = ContentPropertyTarget(property, variable, parts[0]);
        EmitContentValue(property, template, target);
        return true;
    }

    /// <summary>Uses direct custom QNames or framework casts validated by the ordinary C# compiler.</summary>
    /// <param name="property">The source property QName.</param>
    /// <param name="variable">The actual generated owner.</param>
    /// <param name="owner">The selected declaring local name.</param>
    /// <returns>The actual property target.</returns>
    private string ContentPropertyTarget(XamlElement property, string variable, string owner)
    {
        var parent = property.Parent ?? throw _syntax.Error(property, "A Content property requires an owning element.");
        if (property.Name.Namespace == parent.Name.Namespace && owner == parent.Name.LocalName &&
            (XamlTypes.IsCustomClrElement(parent) || IsFrameworkContentOwner(property, owner)))
        {
            return variable;
        }

        if (!IsFrameworkContentOwner(property, owner))
        {
            throw _syntax.Error(property, "Unsupported Content property owner.");
        }

        var declaring = Resolve(new(property.Name.Namespace + owner));
        return $"(({declaring}){variable})";
    }

    /// <summary>Emits exactly one object or a text-only lexical value, preserving CDATA text order.</summary>
    /// <param name="property">The actual Content property.</param>
    /// <param name="template">Whether its object belongs to a template.</param>
    /// <param name="target">The receiving content control expression.</param>
    private void EmitContentValue(XamlElement property, bool template, string target)
    {
        XamlElement? content = null;
        string? text = null;
        var significant = false;
        foreach (var node in property.Nodes())
        {
            if (node is XamlElement element)
            {
                if (content is not null)
                {
                    throw _syntax.Error(element, MultipleContentValues);
                }

                content = element;
            }
            else if (node is XamlText value)
            {
                text = text is null ? value.Value : string.Concat(text, value.Value);
                significant |= value.IsCData || !string.IsNullOrWhiteSpace(value.Value);
            }
        }

        if (content is null)
        {
            if (text is null)
            {
                throw _syntax.Error(property, "A Content property requires one object or text value.");
            }

            _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"{target}.Content = {XamlSyntax.Quote(text)};");
            return;
        }

        if (significant)
        {
            throw _syntax.Error(property, "A Content property cannot mix text and an object.");
        }

        EmitAttachedChild(content, template, value => $"{target}.Content = {value};");
    }
}
