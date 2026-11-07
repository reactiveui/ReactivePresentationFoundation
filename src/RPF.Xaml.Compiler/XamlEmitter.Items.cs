// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using WpfText = System.Xaml.XamlText;

namespace RPF.Xaml.Compiler;

/// <summary>Emits ordered item collection content with XAML whitespace semantics.</summary>
internal sealed partial class XamlEmitter
{
    /// <summary>Applies a neighboring type's inherited TrimSurroundingWhitespace attribute.</summary>
    /// <param name="value">The generated text expression.</param>
    /// <param name="neighbor">The neighboring object element.</param>
    /// <param name="leading">Whether to trim the leading boundary.</param>
    /// <returns>The generated conditional text expression.</returns>
    private static string TrimItemBoundary(string value, XamlElement neighbor, bool leading)
    {
        var type = Resolve(neighbor);
        var method = leading ? "TrimStart" : "TrimEnd";
        return $"(global::System.Attribute.IsDefined(typeof({type}), typeof(global::System.Windows.Markup.TrimSurroundingWhitespaceAttribute), true) ? " +
            $"({value}).{method}(' ', '\\t', '\\n') : {value})";
    }

    /// <summary>Builds the text expression with surrounding type-specific trimming.</summary>
    /// <param name="value">The accumulated text.</param>
    /// <param name="preserve">Whether XML whitespace is preserved.</param>
    /// <param name="previous">The preceding object.</param>
    /// <param name="next">The following object or property.</param>
    /// <returns>The generated expression.</returns>
    private static string ItemTextExpression(string value, bool preserve, XamlElement? previous, XamlElement? next)
    {
        if (preserve)
        {
            return XamlSyntax.Quote(value);
        }

        if (previous is null)
        {
            value = WpfText.TrimLeadingWhitespace(value);
        }

        if (next?.Name.LocalName.Contains('.', StringComparison.Ordinal) != false)
        {
            value = WpfText.TrimTrailingWhitespace(value);
        }

        return ConditionalItemBoundaries(value, previous, next);
    }

    /// <summary>Builds conditional trims for neighboring objects.</summary>
    /// <param name="value">The boundary-normalized value.</param>
    /// <param name="previous">The preceding object.</param>
    /// <param name="next">The following object or property.</param>
    /// <returns>The generated expression.</returns>
    private static string ConditionalItemBoundaries(string value, XamlElement? previous, XamlElement? next)
    {
        var expression = XamlSyntax.Quote(value);
        if (previous is not null && value != WpfText.TrimLeadingWhitespace(value))
        {
            expression = TrimItemBoundary(expression, previous, true);
        }

        if (next?.Name.LocalName.Contains('.', StringComparison.Ordinal) == false && value != WpfText.TrimTrailingWhitespace(value))
        {
            expression = TrimItemBoundary(expression, next, false);
        }

        return expression;
    }

    /// <summary>Rejects multiple declarations of the same Items content member.</summary>
    /// <param name="element">The items owner.</param>
    private void ValidateItemAssignments(XamlElement element)
    {
        var state = new ItemAssignmentState();
        foreach (var node in element.Nodes())
        {
            if (node is XamlElement child && child.Name.LocalName.Contains('.', StringComparison.Ordinal))
            {
                state.Property(child, _syntax);
                continue;
            }

            if (node is XamlText text && WpfText.IsWhitespace(text.Value))
            {
                continue;
            }

            state.Content(node, _syntax);
        }
    }

    /// <summary>Emits text runs and objects in their original order.</summary>
    /// <param name="element">The owner or explicit Items property.</param>
    /// <param name="variable">The items control variable.</param>
    /// <param name="template">Whether this belongs to a template.</param>
    private void EmitItemNodes(XamlElement element, string variable, bool template)
    {
        var nodes = element.Nodes();
        XamlElement? previous = null;
        var inContent = false;
        for (var index = 0; index < nodes.Length;)
        {
            if (nodes[index] is XamlText)
            {
                EmitItemText(nodes, ref index, element.PreserveSpace, previous, inContent, variable);
                inContent = true;
                continue;
            }

            var child = (XamlElement)nodes[index];
            index++;
            if (child.Name.LocalName.EndsWith(".Resources", StringComparison.Ordinal))
            {
                continue;
            }

            if (child.Name.LocalName.Contains('.', StringComparison.Ordinal))
            {
                if (element.Name.LocalName.EndsWith(".Items", StringComparison.Ordinal))
                {
                    throw _syntax.Error(child, "An Items collection cannot contain a property element.");
                }

                EmitProperty(child, variable, template);
                previous = null;
                inContent = false;
                continue;
            }

            if (child.Name.Namespace == XamlSyntax.Language && child.Name.LocalName == "String")
            {
                EmitStringItem(child, variable);
            }
            else
            {
                EmitAttachedChild(child, template, item => $"_ = {variable}.Items.Add({item});");
            }

            previous = child;
            inContent = true;
        }
    }

    /// <summary>Emits a string object used as an item.</summary>
    /// <param name="element">The string declaration.</param>
    /// <param name="variable">The items control variable.</param>
    private void EmitStringItem(XamlElement element, string variable)
    {
        foreach (var attribute in element.Attributes())
        {
            if (attribute.Name.NamespaceName != "http://www.w3.org/XML/1998/namespace" || attribute.Name.LocalName != "space")
            {
                throw _syntax.Error(attribute, "Unsupported string item attribute.");
            }
        }

        var text = new WpfText(element.PreserveSpace);
        var inContent = false;
        foreach (var node in element.Nodes())
        {
            if (node is not XamlText part)
            {
                throw _syntax.Error(node, "A string item cannot contain an object element.");
            }

            text.Paste(part.Value, !inContent);
            inContent = true;
        }

        var value = text.Text;
        if (!element.PreserveSpace)
        {
            value = WpfText.TrimTrailingWhitespace(WpfText.TrimLeadingWhitespace(value));
        }

        _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"_ = {variable}.Items.Add({XamlSyntax.Quote(value)});");
    }

    /// <summary>Normalizes and emits one contiguous run of XML character data.</summary>
    /// <param name="nodes">The ordered content nodes.</param>
    /// <param name="index">The first text node, advanced past the run.</param>
    /// <param name="preserve">Whether XML whitespace is preserved.</param>
    /// <param name="previous">The previous object child, if any.</param>
    /// <param name="inContent">Whether this content member has already received a value.</param>
    /// <param name="variable">The items control variable.</param>
    private void EmitItemText(ReadOnlySpan<XamlNode> nodes, ref int index, bool preserve, XamlElement? previous, bool inContent, string variable)
    {
        var text = new WpfText(preserve);
        while (index < nodes.Length && nodes[index] is XamlText part)
        {
            text.Paste(part.Value, !inContent);
            inContent = true;
            index++;
        }

        if (text.IsWhiteSpaceOnly)
        {
            return;
        }

        var next = index < nodes.Length ? nodes[index] as XamlElement : null;
        var expression = ItemTextExpression(text.Text, preserve, previous, next);
        _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"_ = {variable}.Items.Add({expression});");
    }

    /// <summary>Tracks whether the Items member has been assigned.</summary>
    private sealed class ItemAssignmentState
    {
        /// <summary>Whether implicit item content has begun.</summary>
        private bool _implicitContent;

        /// <summary>Whether an explicit Items property has appeared.</summary>
        private bool _explicitItems;

        /// <summary>Whether another property interrupted implicit items.</summary>
        private bool _interrupted;

        /// <summary>Records an explicit property element.</summary>
        /// <param name="child">The property element.</param>
        /// <param name="syntax">The diagnostic source.</param>
        internal void Property(XamlElement child, XamlSyntax syntax)
        {
            if (!child.Name.LocalName.EndsWith(".Items", StringComparison.Ordinal))
            {
                _interrupted |= _implicitContent;
                return;
            }

            if (_implicitContent || _explicitItems)
            {
                throw syntax.Error(child, "The Items property is assigned more than once.");
            }

            _explicitItems = true;
        }

        /// <summary>Records an implicit content node.</summary>
        /// <param name="node">The content node.</param>
        /// <param name="syntax">The diagnostic source.</param>
        internal void Content(XamlNode node, XamlSyntax syntax)
        {
            if (_explicitItems || _interrupted)
            {
                throw syntax.Error(node, "The Items property is assigned more than once.");
            }

            _implicitContent = true;
        }
    }
}
