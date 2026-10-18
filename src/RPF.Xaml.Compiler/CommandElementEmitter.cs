// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Emits canonical command and input binding collections in their declared order.</summary>
internal sealed class CommandElementEmitter
{
    /// <summary>The canonical runtime input namespace.</summary>
    private const string InputNamespace = "global::System.Windows.Input.";

    /// <summary>The routed command property name.</summary>
    private const string CommandAttributeName = "Command";

    /// <summary>The source diagnostics.</summary>
    private readonly XamlSyntax _syntax;

    /// <summary>The shared page output.</summary>
    private readonly XamlEmitter _emitter;

    /// <summary>Initializes a new instance of the <see cref="CommandElementEmitter"/> class.</summary>
    /// <param name="syntax">The source diagnostics.</param>
    /// <param name="emitter">The shared page output.</param>
    internal CommandElementEmitter(XamlSyntax syntax, XamlEmitter emitter)
    {
        _syntax = syntax;
        _emitter = emitter;
    }

    /// <summary>Emits a canonical command collection property without treating its entries as visuals.</summary>
    /// <param name="property">The owner-qualified collection declaration.</param>
    /// <param name="target">The owning object variable.</param>
    /// <returns>Whether this is a command collection declaration.</returns>
    internal bool EmitProperty(XElement property, string target)
    {
        if (!TryGetCollectionName(property, out var ownerName, out var collectionName))
        {
            return false;
        }

        var parent = property.Parent ?? throw _syntax.Error(property, "Command collections require an owning element.");
        var canonicalOwner = IsCanonicalOwner(property, ownerName);
        ValidateOwner(property, parent, ownerName, canonicalOwner);
        ValidateSingleDeclaration(property, parent, collectionName);
        ValidateWhitespace(property);
        var owner = canonicalOwner ? $"((global::System.Windows.{ownerName}){target})" : target;
        EmitEntries(property, owner, collectionName);
        return true;
    }

    /// <summary>Extracts a supported qualified command collection name.</summary>
    /// <param name="property">The proposed collection property.</param>
    /// <param name="ownerName">The parsed owner name.</param>
    /// <param name="collectionName">The parsed collection name.</param>
    /// <returns>Whether the property represents a supported command collection.</returns>
    private static bool TryGetCollectionName(XElement property, out string ownerName, out string collectionName)
    {
        var parts = property.Name.LocalName.Split('.');
        if (parts.Length != 2 || parts[1] is not ("CommandBindings" or "InputBindings"))
        {
            ownerName = string.Empty;
            collectionName = string.Empty;
            return false;
        }

        ownerName = parts[0];
        collectionName = parts[1];
        return true;
    }

    /// <summary>Determines whether a declaration uses one of the canonical base owners.</summary>
    /// <param name="property">The collection property.</param>
    /// <param name="ownerName">The parsed owner name.</param>
    /// <returns>Whether the property explicitly selects a canonical base owner.</returns>
    private static bool IsCanonicalOwner(XElement property, string ownerName) =>
        property.Name.NamespaceName == XamlTypes.PresentationNamespace && ownerName is "UIElement" or "ContentElement";

    /// <summary>Determines whether a sibling is another declaration of the same collection.</summary>
    /// <param name="sibling">The sibling to inspect.</param>
    /// <param name="property">The original collection property.</param>
    /// <param name="collectionName">The parsed collection name.</param>
    /// <returns>Whether the sibling is a duplicate declaration.</returns>
    private static bool IsDuplicateCollection(XElement sibling, XElement property, string collectionName)
    {
        if (ReferenceEquals(sibling, property))
        {
            return false;
        }

        var siblingParts = sibling.Name.LocalName.Split('.');
        return siblingParts.Length == 2 && siblingParts[1] == collectionName;
    }

    /// <summary>Determines whether an attribute is supplied through the KeyBinding constructor.</summary>
    /// <param name="attribute">The attribute to inspect.</param>
    /// <returns>Whether the generated constructor consumes the attribute.</returns>
    private static bool IsKeyBindingConstructorAttribute(XAttribute attribute) =>
        attribute.IsNamespaceDeclaration ||
        (attribute.Name.Namespace == XNamespace.None &&
         attribute.Name.LocalName is CommandAttributeName or "Key" or "Modifiers");

    /// <summary>Validates the declared collection owner.</summary>
    /// <param name="property">The collection property.</param>
    /// <param name="parent">The owning XAML element.</param>
    /// <param name="ownerName">The parsed owner name.</param>
    /// <param name="canonicalOwner">Whether a canonical base owner was selected.</param>
    private void ValidateOwner(XElement property, XElement parent, string ownerName, bool canonicalOwner)
    {
        var directOwner = property.Name.Namespace == parent.Name.Namespace && ownerName == parent.Name.LocalName;
        if (directOwner || canonicalOwner)
        {
            return;
        }

        throw _syntax.Error(property, "Command collections require their owning element, UIElement, or ContentElement as the declared owner.");
    }

    /// <summary>Rejects duplicate declarations of the same command collection.</summary>
    /// <param name="property">The collection property.</param>
    /// <param name="parent">The owning XAML element.</param>
    /// <param name="collectionName">The parsed collection name.</param>
    private void ValidateSingleDeclaration(XElement property, XElement parent, string collectionName)
    {
        foreach (var sibling in parent.Elements())
        {
            if (IsDuplicateCollection(sibling, property, collectionName))
            {
                throw _syntax.Error(property, $"{collectionName} can be declared only once.");
            }
        }
    }

    /// <summary>Emits each validated command binding into its owning collection.</summary>
    /// <param name="property">The collection property.</param>
    /// <param name="owner">The generated owning expression.</param>
    /// <param name="collectionName">The parsed collection name.</param>
    private void EmitEntries(XElement property, string owner, string collectionName)
    {
        var expected = collectionName == "CommandBindings" ? "CommandBinding" : "KeyBinding";
        foreach (var child in property.Elements())
        {
            if (child.Name != XName.Get(expected, XamlTypes.PresentationNamespace))
            {
                throw _syntax.Error(child, $"{collectionName} requires canonical {expected} objects.");
            }

            ValidateWhitespace(child);
            if (child.HasElements)
            {
                throw _syntax.Error(child, $"{expected} does not support child elements.");
            }

            var value = expected == "CommandBinding" ? EmitCommandBinding(child) : EmitKeyBinding(child);
            _ = _emitter.Statements.AppendLine(CultureInfo.InvariantCulture, $"{owner}.{collectionName}.Add({value});");
        }
    }

    /// <summary>Emits a routed command registration with strongly typed event adapters.</summary>
    /// <param name="element">The command binding declaration.</param>
    /// <returns>The generated binding variable.</returns>
    private string EmitCommandBinding(XElement element)
    {
        var command = ReadCommand(element);
        var variable = _emitter.NextVariable();
        _ = _emitter.Statements.AppendLine(CultureInfo.InvariantCulture, $"var {variable} = new {InputNamespace}CommandBinding({command});");
        foreach (var attribute in element.Attributes())
        {
            if (attribute.IsNamespaceDeclaration || attribute.Name == CommandAttributeName)
            {
                continue;
            }

            var name = attribute.Name.LocalName;
            if (attribute.Name.Namespace != XNamespace.None || name is not ("Executed" or "CanExecute" or "PreviewExecuted" or "PreviewCanExecute"))
            {
                throw _syntax.Error(attribute, $"Unsupported CommandBinding attribute '{name}'.");
            }

            if (!XamlSyntax.IsIdentifier(attribute.Value))
            {
                throw _syntax.Error(attribute, $"{name} requires a method name.");
            }

            _ = _emitter.Statements.AppendLine(
                CultureInfo.InvariantCulture,
                $"{variable}.{name} += (rpfSender, rpfEventArgs) => this.{attribute.Value}(rpfSender ?? {variable}, rpfEventArgs);");
        }

        return variable;
    }

    /// <summary>Constructs a complete key gesture before adding its binding to the owner.</summary>
    /// <param name="element">The key binding declaration.</param>
    /// <returns>The generated binding variable.</returns>
    private string EmitKeyBinding(XElement element)
    {
        var command = ReadCommand(element);
        var keyAttribute = element.Attribute("Key") ?? throw _syntax.Error(element, "KeyBinding requires a Key attribute.");
        var key = KeyBindingLiterals.Key(keyAttribute, _syntax);
        var modifiers = element.Attribute("Modifiers") is { } modifierAttribute
            ? KeyBindingLiterals.Modifiers(modifierAttribute, _syntax)
            : $"{InputNamespace}ModifierKeys.None";
        var variable = _emitter.NextVariable();
        _ = _emitter.Statements.AppendLine(CultureInfo.InvariantCulture, $"var {variable} = new {InputNamespace}KeyBinding({command}, {key}, {modifiers});");
        EmitKeyBindingAttributes(element, variable);
        return variable;
    }

    /// <summary>Emits the attributes assigned after KeyBinding construction.</summary>
    /// <param name="element">The KeyBinding declaration.</param>
    /// <param name="variable">The generated binding variable.</param>
    private void EmitKeyBindingAttributes(XElement element, string variable)
    {
        foreach (var attribute in element.Attributes())
        {
            if (IsKeyBindingConstructorAttribute(attribute))
            {
                continue;
            }

            if (attribute.Name != "CommandParameter")
            {
                throw _syntax.Error(attribute, $"Unsupported KeyBinding attribute '{attribute.Name.LocalName}'.");
            }

            var value = StaticMemberMarkup.TryParse(attribute, _syntax, out var expression)
                ? expression
                : new AttributeValues(_syntax).Parse(attribute);
            _ = _emitter.Statements.AppendLine(CultureInfo.InvariantCulture, $"{variable}.CommandParameter = {value};");
        }
    }

    /// <summary>Requires a statically resolved command instead of accepting an ambiguous string literal.</summary>
    /// <param name="element">The command source declaration.</param>
    /// <returns>The statically qualified command expression.</returns>
    private string ReadCommand(XElement element)
    {
        var command = element.Attribute(CommandAttributeName) ?? throw _syntax.Error(element, $"{element.Name.LocalName} requires a Command attribute.");
        return StaticMemberMarkup.TryParse(command, _syntax, out var expression)
            ? expression
            : throw _syntax.Error(command, $"{element.Name.LocalName}.Command requires an x:Static member reference.");
    }

    /// <summary>Rejects text that cannot populate a strongly typed command collection.</summary>
    /// <param name="element">The collection or binding declaration.</param>
    private void ValidateWhitespace(XElement element)
    {
        foreach (var node in element.Nodes())
        {
            if (node is XText text && !string.IsNullOrWhiteSpace(text.Value))
            {
                throw _syntax.Error(text, "Command collection declarations and bindings cannot contain text.");
            }
        }
    }
}
