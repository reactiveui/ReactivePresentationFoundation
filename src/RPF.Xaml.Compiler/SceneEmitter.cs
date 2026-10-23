// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Xaml.Compiler;

/// <summary>Emits typed scene properties and collections without treating three-dimensional nodes as UIElement children.</summary>
/// <param name="syntax">The source diagnostics.</param>
/// <param name="emitter">The containing object emitter.</param>
internal sealed class SceneEmitter(XamlSyntax syntax, XamlEmitter emitter)
{
    /// <summary>The supported scene resource extension.</summary>
    private const string StaticPrefix = "{StaticResource ";

    /// <summary>The actual typed children collection member.</summary>
    private const string ChildrenMember = "Children";

    /// <summary>Emits an ordinary keyed scene object with the dictionary's actual ambient lookup.</summary>
    /// <param name="element">The scene declaration.</param>
    /// <param name="dictionary">The ambient resource dictionary.</param>
    /// <returns>The generated scene variable.</returns>
    internal string EmitResource(XElement element, string dictionary)
    {
        var previous = emitter.ResourceLookup;
        emitter.ResourceLookup = dictionary;
        try
        {
            return emitter.Emit(element, null, false);
        }
        finally
        {
            emitter.ResourceLookup = previous;
        }
    }

    /// <summary>Emits scene attributes and leaves ordinary viewport layout/event attributes to their existing emitter.</summary>
    /// <param name="element">The owning object.</param>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="variable">The generated object variable.</param>
    /// <param name="template">Whether it belongs to a framework template.</param>
    /// <returns>Whether the scene emitter handled this attribute.</returns>
    internal bool EmitAttribute(XElement element, XAttribute attribute, string variable, bool template)
    {
        if (!SceneTypes.IsScene(element) || (element.Name.LocalName == SceneTypes.ViewportType && attribute.Name.LocalName != "Camera"))
        {
            return false;
        }

        if (attribute.Name.Namespace == XamlSyntax.Language)
        {
            EmitLanguage(element, attribute, variable, template);
            return true;
        }

        if (attribute.Name.Namespace != XNamespace.None)
        {
            throw syntax.Error(attribute, "Namespaced scene attributes are not supported.");
        }

        var property = attribute.Name.LocalName;
        var type = SceneTypes.PropertyType(element.Name.LocalName, property)
            ?? throw syntax.Error(attribute, $"Unsupported scene property '{property}'.");
        var value = attribute.Value.StartsWith('{')
            ? Resource(element, attribute, type)
            : new SceneValues(syntax).Literal(type, attribute.Value, attribute);
        Append($"{variable}.{property} = {value};");
        return true;
    }

    /// <summary>Emits strongly typed explicit properties, including actual read-only visual children collections.</summary>
    /// <param name="element">The property declaration.</param>
    /// <param name="variable">The owning variable.</param>
    /// <param name="template">Whether it belongs to a template.</param>
    /// <returns>Whether it is a scene property.</returns>
    internal bool EmitProperty(XElement element, string variable, bool template)
    {
        if (element.Parent is not { } parent || !SceneTypes.IsScene(parent))
        {
            return false;
        }

        var parts = element.Name.LocalName.Split('.');
        if (parts[1] == "Resources" && parent.Name.LocalName == SceneTypes.ViewportType)
        {
            return false;
        }

        if (element.Name.Namespace != parent.Name.Namespace || !SceneTypes.IsAssignable(parent.Name.LocalName, parts[0]))
        {
            throw syntax.Error(element, "The scene property owner does not match its containing object.");
        }

        ValidateProperty(element);
        var type = SceneTypes.PropertyType(parent.Name.LocalName, parts[1]);
        if (EmitVisualChildren(element, parent.Name.LocalName, variable, parts[1], template))
        {
            return true;
        }

        if (type is null)
        {
            throw syntax.Error(element, $"Unsupported scene property '{parts[1]}'.");
        }

        EmitPropertyValue(element, variable, parts[1], type, template);
        return true;
    }

    /// <summary>Emits supported default scene content using its actual typed collection.</summary>
    /// <param name="element">The scene owner.</param>
    /// <param name="variable">The generated owner.</param>
    /// <param name="template">Whether it belongs to a template.</param>
    /// <returns>Whether the owner is a scene object.</returns>
    internal bool EmitChildren(XElement element, string variable, bool template)
    {
        if (!SceneTypes.IsScene(element))
        {
            return false;
        }

        var name = element.Name.LocalName;
        ValidateValueContent(element);
        if (SceneTypes.AllowsText(name) && !element.HasElements && !string.IsNullOrWhiteSpace(element.Value))
        {
            Append($"{variable} = {new SceneValues(syntax).Literal(name, element.Value, element)};");
            return true;
        }

        foreach (var child in element.Elements())
        {
            if (child.Name.LocalName.EndsWith(".Resources", StringComparison.Ordinal))
            {
                continue;
            }

            if (child.Name.LocalName.Contains('.', StringComparison.Ordinal))
            {
                emitter.EmitProperty(child, variable, template);
                continue;
            }

            var (member, expected) = ChildCollection(element);
            Attach(child, variable, member, expected, template);
        }

        return true;
    }

    /// <summary>Checks direct XML text without allocating a filtered LINQ iterator.</summary>
    /// <param name="element">The source declaration.</param>
    /// <returns>Whether it contains non-whitespace direct text.</returns>
    private static bool HasValueText(XElement element)
    {
        foreach (var node in element.Nodes())
        {
            if (node is not XText text || string.IsNullOrWhiteSpace(text.Value))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    /// <summary>Populates an actual read-only visual children collection and rejects ignored text.</summary>
    /// <param name="element">The property declaration.</param>
    /// <param name="owner">The actual containing scene type.</param>
    /// <param name="variable">The generated owner variable.</param>
    /// <param name="property">The collection member.</param>
    /// <param name="template">Whether it belongs to a template.</param>
    /// <returns>Whether it is a visual children property.</returns>
    private bool EmitVisualChildren(XElement element, string owner, string variable, string property, bool template)
    {
        if (property != ChildrenMember || owner is not (SceneTypes.ViewportType or "ModelVisual3D"))
        {
            return false;
        }

        if (!element.HasElements && !string.IsNullOrWhiteSpace(element.Value))
        {
            throw syntax.Error(element, "Visual children require typed object declarations.");
        }

        EmitItems(element, variable, property, "Visual3D", template);
        return true;
    }

    /// <summary>Validates scene x:Name fields without emitting nonexistent Name properties on Freezable objects.</summary>
    /// <param name="element">The named scene object.</param>
    /// <param name="attribute">The language attribute.</param>
    /// <param name="variable">The generated object.</param>
    /// <param name="template">Whether it is inside a template.</param>
    private void EmitLanguage(XElement element, XAttribute attribute, string variable, bool template)
    {
        if (attribute.Name.LocalName is "Key" or "Class" or "DataType")
        {
            return;
        }

        if (attribute.Name.LocalName != "Name" || !XamlSyntax.IsIdentifier(attribute.Value))
        {
            throw syntax.Error(attribute, "A scene x:Name must be a valid identifier.");
        }

        if (template || (SceneTypes.AllowsText(element.Name.LocalName) && !SceneTypes.IsCollection(element.Name.LocalName)))
        {
            throw syntax.Error(attribute, "Named scene objects in templates and named 3D value types are not supported.");
        }

        EmitNamedObject(element, attribute, variable);
    }

    /// <summary>Assigns an instance-owned scene field and its existing page alias after name validation.</summary>
    /// <param name="element">The named scene declaration.</param>
    /// <param name="attribute">The validated name.</param>
    /// <param name="variable">The constructed scene object.</param>
    private void EmitNamedObject(XElement element, XAttribute attribute, string variable)
    {
        if (!emitter.GeneratesClassFields)
        {
            return;
        }

        var scope = emitter.PageNameScope ?? emitter.SceneScope(element, root: true)
            ?? throw syntax.Error(attribute, "Named scene objects require a FrameworkElement page root.");
        var access = emitter.PageNameScope is null ? "." : "?.";
        _ = emitter.Fields.AppendLine(CultureInfo.InvariantCulture, $"internal {XamlTypes.Resolve(element)} {attribute.Value} = null!;");
        _ = emitter.Statements.AppendLine(CultureInfo.InvariantCulture, $"this.{attribute.Value} = {variable}; {scope}{access}RegisterName({XamlSyntax.Quote(attribute.Value)}, {variable});");
    }

    /// <summary>Emits a typed static reference and diagnoses other markup extensions on scene nodes.</summary>
    /// <param name="element">The object declaration.</param>
    /// <param name="attribute">The source property.</param>
    /// <param name="type">The actual property type.</param>
    /// <returns>The typed dictionary lookup.</returns>
    private string Resource(XElement element, XAttribute attribute, string type)
    {
        if (!attribute.Value.StartsWith(StaticPrefix, StringComparison.Ordinal) || !attribute.Value.EndsWith('}'))
        {
            throw syntax.Error(attribute, "Scene markup supports StaticResource; binding and dynamic scene resources are not supported.");
        }

        var key = attribute.Value[StaticPrefix.Length..^1].Trim();
        if (key.Length == 0 || key.Contains('{', StringComparison.Ordinal))
        {
            throw syntax.Error(attribute, "Scene StaticResource requires a string key.");
        }

        var quoted = XamlSyntax.Quote(key);
        var lookup = emitter.SceneLookup(element, quoted);
        if (emitter.ResourceLookup is { } dictionary)
        {
            var value = emitter.NextVariable();
            lookup = lookup is null
                ? $"{dictionary}[{quoted}]"
                : $"{dictionary}.TryGetValue({quoted}, out var {value}) ? {value} : ({lookup})";
        }

        if (lookup is null)
        {
            throw syntax.Error(attribute, "Scene StaticResource requires an ambient resource scope.");
        }

        return $"({SceneTypes.Qualify(type)})({lookup})";
    }

    /// <summary>Emits collection population or one typed value assignment.</summary>
    /// <param name="element">The property node.</param>
    /// <param name="variable">The owning object.</param>
    /// <param name="property">The member name.</param>
    /// <param name="type">The declared CLR type.</param>
    /// <param name="template">Whether it belongs to a template.</param>
    private void EmitPropertyValue(XElement element, string variable, string property, string type, bool template)
    {
        if (!element.HasElements)
        {
            Append($"{variable}.{property} = {new SceneValues(syntax).Literal(type, element.Value.Trim(), element)};");
            return;
        }

        if (SceneTypes.TryCollectionItem(type, out var item))
        {
            using var candidates = element.Elements().GetEnumerator();
            if (candidates.MoveNext() && candidates.Current.Name.LocalName != type)
            {
                EmitItems(element, variable, property, item, template);
                return;
            }
        }

        var child = syntax.SingleChild(element, "A scene property requires one typed object.");
        var nested = Value(child, type, template);
        Append($"{variable}.{property} = {nested};");
    }

    /// <summary>Resolves and constructs an assignable scene property value.</summary>
    /// <param name="element">The value declaration.</param>
    /// <param name="expected">The declared target type.</param>
    /// <param name="template">Whether it belongs to a template.</param>
    /// <returns>The generated typed value variable.</returns>
    private string Value(XElement element, string expected, bool template)
    {
        if (expected == "Brush" && element.Name == XName.Get("SolidColorBrush", SceneTypes.PresentationNamespace))
        {
            return new ResourceEmitter(syntax, emitter).EmitValue(element, emitter.ResourceLookup ?? "this.Resources");
        }

        if (!SceneTypes.IsScene(element) || !SceneTypes.IsAssignable(element.Name.LocalName, expected))
        {
            throw syntax.Error(element, $"The scene member requires a {expected} object.");
        }

        return emitter.Emit(element, null, template);
    }

    /// <summary>Populates a strongly typed member with matching scene children.</summary>
    /// <param name="element">The collection property.</param>
    /// <param name="variable">The owning object.</param>
    /// <param name="member">The collection member.</param>
    /// <param name="expected">The required item type.</param>
    /// <param name="template">Whether it belongs to a template.</param>
    private void EmitItems(XElement element, string variable, string member, string expected, bool template)
    {
        foreach (var child in element.Elements())
        {
            Attach(child, variable, member, expected, template);
        }
    }

    /// <summary>Attaches one real scene child to its declared collection.</summary>
    /// <param name="element">The child declaration.</param>
    /// <param name="variable">The collection owner.</param>
    /// <param name="member">The collection member or an empty string for collection objects.</param>
    /// <param name="expected">The required item type.</param>
    /// <param name="template">Whether it belongs to a template.</param>
    private void Attach(XElement element, string variable, string member, string expected, bool template)
    {
        var nested = Value(element, expected, template);
        var target = member.Length == 0 ? variable : $"{variable}.{member}";
        Append($"{target}.Add({nested});");
    }

    /// <summary>Selects actual typed default collections rather than the framework UIElement child list.</summary>
    /// <param name="element">The owning declaration.</param>
    /// <returns>The collection member and required item type.</returns>
    private (string Member, string Item) ChildCollection(XElement element)
    {
        var name = element.Name.LocalName;
        if (name is SceneTypes.ViewportType or "ModelVisual3D")
        {
            return (ChildrenMember, "Visual3D");
        }

        if (SceneTypes.TryCollectionItem(name, out var item))
        {
            return (string.Empty, item);
        }

        if (SceneTypes.PropertyType(name, ChildrenMember) is { } collection && SceneTypes.TryCollectionItem(collection, out item))
        {
            return (ChildrenMember, item);
        }

        throw syntax.Error(element, "This scene type requires explicit property elements and cannot contain children.");
    }

    /// <summary>Rejects attributes and stray text on explicit scene property nodes.</summary>
    /// <param name="element">The property declaration.</param>
    private void ValidateProperty(XElement element)
    {
        foreach (var attribute in element.Attributes())
        {
            if (attribute.IsNamespaceDeclaration)
            {
                continue;
            }

            throw syntax.Error(element, "Scene property elements do not accept attributes.");
        }

        if (!element.HasElements || !HasValueText(element))
        {
            return;
        }

        throw syntax.Error(element, "A scene property cannot mix object declarations and text values.");
    }

    /// <summary>Rejects ambiguous numeric text instead of ignoring object children or overwriting scalar attributes.</summary>
    /// <param name="element">The value or collection declaration.</param>
    private void ValidateValueContent(XElement element)
    {
        if (!SceneTypes.AllowsText(element.Name.LocalName) || !HasValueText(element))
        {
            return;
        }

        if (element.HasElements)
        {
            throw syntax.Error(element, "Scene numeric text cannot be mixed with object children or scalar attributes.");
        }

        ValidateTextAttributes(element);
    }

    /// <summary>Rejects scalar attributes on a text-valued declaration while retaining language metadata.</summary>
    /// <param name="element">The value or collection declaration.</param>
    private void ValidateTextAttributes(XElement element)
    {
        foreach (var attribute in element.Attributes())
        {
            if (attribute.IsNamespaceDeclaration || attribute.Name.Namespace == XamlSyntax.Language)
            {
                continue;
            }

            throw syntax.Error(element, "Scene numeric text cannot be mixed with object children or scalar attributes.");
        }
    }

    /// <summary>Appends one scene initialization statement.</summary>
    /// <param name="statement">The typed statement.</param>
    private void Append(string statement) => _ = emitter.Statements.AppendLine(statement);
}
