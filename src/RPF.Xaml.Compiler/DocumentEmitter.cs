// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Xaml.Compiler;

/// <summary>Compiles document children without losing mixed inline text order.</summary>
/// <param name="syntax">The source diagnostics.</param>
/// <param name="emitter">The containing object emitter.</param>
internal sealed class DocumentEmitter(XamlSyntax syntax, XamlEmitter emitter)
{
    /// <summary>The default child member for each document container.</summary>
    private static readonly Dictionary<string, string> Members = new(StringComparer.Ordinal)
    {
        ["TextBlock"] = "Inlines.Add",
        ["RichTextBox"] = "Document",
        ["FlowDocument"] = "Blocks.Add",
        ["Section"] = "Blocks.Add",
        ["ListItem"] = "Blocks.Add",
        ["TableCell"] = "Blocks.Add",
        ["Paragraph"] = "Inlines.Add",
        ["Span"] = "Inlines.Add",
        ["Bold"] = "Inlines.Add",
        ["Italic"] = "Inlines.Add",
        ["Underline"] = "Inlines.Add",
        ["Hyperlink"] = "Inlines.Add",
        ["List"] = "ListItems.Add",
        ["Table"] = "RowGroups.Add",
        ["TableRowGroup"] = "Rows.Add",
        ["TableRow"] = "Cells.Add",
        ["BlockUIContainer"] = "Child",
        ["InlineUIContainer"] = "Child",
    };

    /// <summary>Checks whether text belongs to a supported inline container.</summary>
    /// <param name="name">The element name.</param>
    /// <returns>Whether direct text is supported.</returns>
    internal static bool AllowsText(string name) => name == "Run" || Members.GetValueOrDefault(name) == "Inlines.Add";

    /// <summary>Compiles a document's default content.</summary>
    /// <param name="element">The document element.</param>
    /// <param name="variable">The owning variable.</param>
    /// <param name="template">Whether it belongs to a template.</param>
    /// <returns>Whether the owner is a document container.</returns>
    internal bool EmitChildren(XamlElement element, string variable, bool template)
    {
        if (element.Name.LocalName == "Run")
        {
            EmitRunText(element, variable);
            return true;
        }

        if (!Members.TryGetValue(element.Name.LocalName, out var member))
        {
            return false;
        }

        foreach (var node in element.Nodes())
        {
            EmitNode(node, variable, member, template);
        }

        return true;
    }

    /// <summary>Compiles an explicit document content property.</summary>
    /// <param name="element">The property element.</param>
    /// <param name="variable">The owning variable.</param>
    /// <param name="template">Whether it belongs to a template.</param>
    /// <returns>Whether the property is document content.</returns>
    internal bool EmitProperty(XamlElement element, string variable, bool template)
    {
        var parts = element.Name.LocalName.Split('.');
        if (!Members.TryGetValue(parts[0], out var member) || (member != parts[1] && member != $"{parts[1]}.Add"))
        {
            return false;
        }

        if (!member.EndsWith(".Add", StringComparison.Ordinal))
        {
            Attach(syntax.SingleChild(element, "A document content property requires one child."), variable, member, template);
            return true;
        }

        foreach (var node in element.Nodes())
        {
            EmitNode(node, variable, member, template);
        }

        return true;
    }

    /// <summary>Compiles one mixed content node.</summary>
    /// <param name="node">The source node.</param>
    /// <param name="variable">The owning variable.</param>
    /// <param name="member">The default child member.</param>
    /// <param name="template">Whether it belongs to a template.</param>
    private void EmitNode(XamlNode node, string variable, string member, bool template)
    {
        if (node is XamlText text && member == "Inlines.Add")
        {
            EmitInlineText(text, variable);
        }
        else if (node is XamlElement child)
        {
            if (child.Name.LocalName.Contains('.', StringComparison.Ordinal))
            {
                emitter.EmitProperty(child, variable, template);
            }
            else
            {
                Attach(child, variable, member, template);
            }
        }
    }

    /// <summary>Compiles and attaches one document element.</summary>
    /// <param name="child">The source child.</param>
    /// <param name="variable">The owning variable.</param>
    /// <param name="member">The child member.</param>
    /// <param name="template">Whether it belongs to a template.</param>
    private void Attach(XamlElement child, string variable, string member, bool template)
    {
        var nested = emitter.Emit(child, null, template);
        _ = emitter.Statements.AppendLine(member.EndsWith(".Add", StringComparison.Ordinal)
            ? $"{variable}.{member}({nested});"
            : $"{variable}.{member} = {nested};");
    }

    /// <summary>Compiles literal text inside an inline collection.</summary>
    /// <param name="text">The source text.</param>
    /// <param name="variable">The owning variable.</param>
    private void EmitInlineText(XamlText text, string variable)
    {
        if (text.Value.Length == 0 || (string.IsNullOrWhiteSpace(text.Value) && text.Value.Contains('\n')))
        {
            return;
        }

        _ = emitter.Statements.AppendLine(CultureInfo.InvariantCulture, $"{variable}.Inlines.Add(new global::System.Windows.Documents.Run({XamlSyntax.Quote(text.Value)}));");
    }

    /// <summary>Compiles a run's direct text, rejecting duplicate content.</summary>
    /// <param name="element">The run element.</param>
    /// <param name="variable">The run variable.</param>
    private void EmitRunText(XamlElement element, string variable)
    {
        if (element.HasElements)
        {
            throw syntax.Error(element, "Run cannot contain child elements.");
        }

        if (element.Value.Length == 0)
        {
            return;
        }

        if (element.Attribute("Text") is not null)
        {
            throw syntax.Error(element, "Run text cannot be supplied twice.");
        }

        _ = emitter.Statements.AppendLine(CultureInfo.InvariantCulture, $"{variable}.Text = {XamlSyntax.Quote(element.Value)};");
    }
}
