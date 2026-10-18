// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Populates ordered validation-rule collections for binding declarations.</summary>
internal sealed class ValidationRuleCollectionEmitter
{
    /// <summary>The framework validation-rule elements that can be proven without loading application assemblies.</summary>
    private static readonly HashSet<string> FrameworkRules =
    [
        with(comparer: StringComparer.Ordinal),
        "DataErrorValidationRule", "ExceptionValidationRule",
    ];

    /// <summary>The source diagnostics.</summary>
    private readonly XamlSyntax _syntax;

    /// <summary>The shared page emitter.</summary>
    private readonly XamlEmitter _emitter;

    /// <summary>Initializes a new instance of the <see cref="ValidationRuleCollectionEmitter"/> class.</summary>
    /// <param name="syntax">The source diagnostics.</param>
    /// <param name="emitter">The shared page emitter.</param>
    internal ValidationRuleCollectionEmitter(XamlSyntax syntax, XamlEmitter emitter)
    {
        _syntax = syntax;
        _emitter = emitter;
    }

    /// <summary>Populates one existing read-only ValidationRules collection in source order.</summary>
    /// <param name="property">The ValidationRules property element.</param>
    /// <param name="owner">The generated collection owner variable.</param>
    /// <param name="displayName">The source-facing collection name used by diagnostics.</param>
    /// <param name="template">Whether rule objects belong to template content.</param>
    internal void Emit(XElement property, string owner, string displayName, bool template)
    {
        foreach (var attribute in property.Attributes())
        {
            if (!attribute.IsNamespaceDeclaration)
            {
                throw _syntax.Error(attribute, $"{displayName} does not support attributes.");
            }
        }

        ValidateWhitespace(property, $"{displayName} cannot contain text.");
        foreach (var rule in property.Elements())
        {
            var frameworkRule = rule.Name.NamespaceName == XamlTypes.PresentationNamespace && FrameworkRules.Contains(rule.Name.LocalName);
            if (!frameworkRule && !XamlTypes.IsCustomClrElement(rule))
            {
                throw _syntax.Error(rule, $"{displayName} requires ValidationRule objects.");
            }

            var value = _emitter.Emit(rule, null, template);
            _ = _emitter.Statements.AppendLine(CultureInfo.InvariantCulture, $"{owner}.ValidationRules.Add({value});");
        }
    }

    /// <summary>Rejects significant text while retaining ordinary indentation.</summary>
    /// <param name="element">The containing element.</param>
    /// <param name="message">The source diagnostic.</param>
    internal void ValidateWhitespace(XElement element, string message)
    {
        foreach (var node in element.Nodes())
        {
            if (node is XText text && !string.IsNullOrWhiteSpace(text.Value))
            {
                throw _syntax.Error(text, message);
            }
        }
    }
}
