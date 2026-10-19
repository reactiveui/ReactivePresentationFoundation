// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Xaml.Compiler;

/// <summary>Emits the bounded declarative collection-view and group-presentation grammar.</summary>
/// <param name="syntax">The source diagnostics.</param>
/// <param name="emitter">The shared page emitter.</param>
internal sealed class GroupingElementEmitter(XamlSyntax syntax, XamlEmitter emitter)
{
    /// <summary>The static resource markup prefix.</summary>
    private const string StaticResourcePrefix = "{StaticResource ";

    /// <summary>The escaped markup prefix.</summary>
    private const string EscapedMarkupPrefix = "{}";

    /// <summary>The canonical group-style object name.</summary>
    private const string GroupStyleName = "GroupStyle";

    /// <summary>The canonical collection-view-source object name.</summary>
    private const string CollectionViewSourceName = "CollectionViewSource";

    /// <summary>The canonical property-group-description object name.</summary>
    private const string PropertyGroupDescriptionName = "PropertyGroupDescription";

    /// <summary>The collection-view sort-description collection name.</summary>
    private const string SortDescriptionsName = "SortDescriptions";

    /// <summary>The collection-view group-description collection name.</summary>
    private const string GroupDescriptionsName = "GroupDescriptions";

    /// <summary>The explicit group-name collection name.</summary>
    private const string GroupNamesName = "GroupNames";

    /// <summary>The group header string-format property name.</summary>
    private const string HeaderStringFormatName = "HeaderStringFormat";

    /// <summary>The collection-view source property name.</summary>
    private const string SourceName = "Source";

    /// <summary>The property-description member name.</summary>
    private const string PropertyNameName = "PropertyName";

    /// <summary>The sort-direction member name.</summary>
    private const string DirectionName = "Direction";

    /// <summary>The group-style selector property name.</summary>
    private const string GroupStyleSelectorName = "GroupStyleSelector";

    /// <summary>The resolved group-style CLR type.</summary>
    private const string GroupStyleType = "global::System.Windows.Controls.GroupStyle";

    /// <summary>The resolved collection-view-source CLR type.</summary>
    private const string CollectionViewSourceType = "global::System.Windows.Data.CollectionViewSource";

    /// <summary>The number of components in an owner-qualified property name.</summary>
    private const int QualifiedPropertyPartCount = 2;

    /// <summary>The owner component of an owner-qualified property name.</summary>
    private const int OwnerPartIndex = 0;

    /// <summary>The member component of an owner-qualified property name.</summary>
    private const int MemberPartIndex = 1;

    /// <summary>The attributes accepted by a GroupStyle declaration.</summary>
    private static readonly string[] GroupStyleAttributes =
    [
        "HeaderTemplate", "HeaderTemplateSelector", HeaderStringFormatName,
        "ContainerStyle", "ContainerStyleSelector", "HidesIfEmpty",
    ];

    /// <summary>The attributes accepted by a CollectionViewSource declaration.</summary>
    private static readonly string[] CollectionViewSourceAttributes = ["Source", "Culture", "Filter"];

    /// <summary>The attributes accepted by a PropertyGroupDescription declaration.</summary>
    private static readonly string[] PropertyGroupDescriptionAttributes =
        [PropertyNameName, "Converter", "StringComparison", "CustomSort"];

    /// <summary>The object-valued GroupStyle properties.</summary>
    private static readonly HashSet<string> GroupStyleObjectProperties =
    [
        with(comparer: StringComparer.Ordinal),
        "HeaderTemplate", "HeaderTemplateSelector", "ContainerStyle", "ContainerStyleSelector",
    ];

    /// <summary>The supported resolved ItemsControl owner types.</summary>
    private static readonly HashSet<string> ItemsControlTypes =
    [
        with(comparer: StringComparer.Ordinal),
        "global::System.Windows.Controls.ItemsControl",
        "global::System.Windows.Controls.ListBox",
        "global::System.Windows.Controls.ComboBox",
        "global::System.Windows.Controls.HeaderedItemsControl",
        "global::System.Windows.Controls.Menu",
        "global::System.Windows.Controls.MenuItem",
        "global::System.Windows.Controls.TabControl",
    ];

    /// <summary>The supported source-facing ItemsControl owner names.</summary>
    private static readonly HashSet<string> ItemsControlNames =
    [
        with(comparer: StringComparer.Ordinal),
        "ItemsControl", "ListBox", "ComboBox", "HeaderedItemsControl", "Menu", "MenuItem", "TabControl",
    ];

    /// <summary>The supported StringComparison literal names.</summary>
    private static readonly HashSet<string> StringComparisonNames =
    [
        with(comparer: StringComparer.Ordinal),
        "CurrentCulture", "CurrentCultureIgnoreCase", "InvariantCulture", "InvariantCultureIgnoreCase",
        "Ordinal", "OrdinalIgnoreCase",
    ];

    /// <summary>Recognizes canonical framework grouping object declarations.</summary>
    /// <param name="element">The declaration.</param>
    /// <returns>Whether this emitter owns its grammar.</returns>
    internal static bool IsObject(XElement element)
    {
        var name = element.Name.LocalName;
        if (name is not (GroupStyleName or CollectionViewSourceName or PropertyGroupDescriptionName))
        {
            return false;
        }

        var expectedNamespace = name == GroupStyleName
            ? "clr-namespace:System.Windows.Controls"
            : "clr-namespace:System.Windows.Data";
        var actualNamespace = element.Name.NamespaceName;
        return actualNamespace == XamlTypes.PresentationNamespace ||
            actualNamespace == expectedNamespace ||
            actualNamespace.StartsWith($"{expectedNamespace};", StringComparison.Ordinal);
    }

    /// <summary>Constructs and populates one nonvisual grouping object in source order.</summary>
    /// <param name="element">The declaration.</param>
    /// <param name="dictionary">The lexical resource lookup.</param>
    /// <param name="allowKey">Whether the declaration is a resource dictionary entry.</param>
    /// <param name="useSceneLookup">Whether static resources use lexical scene scopes.</param>
    /// <returns>The generated local variable.</returns>
    internal string EmitObject(
        XElement element,
        string dictionary,
        bool allowKey,
        bool useSceneLookup)
    {
        var resources = new ResourceEmitter(syntax, emitter);
        var resolvedType = XamlTypes.Resolve(element);
        var isStyle = resolvedType == GroupStyleType;
        var isView = resolvedType == CollectionViewSourceType;
        if (!allowKey && element.Attribute(XamlSyntax.Language + "Key") is { } key)
        {
            throw syntax.Error(key, "x:Key is valid only for a resource dictionary entry.");
        }

        resources.ValidateAttributes(element, SupportedAttributes(isStyle, isView));
        ValidateWhitespace(element);

        var lookup = new ResourceContext(element, dictionary, useSceneLookup);
        var variable = emitter.NextVariable();
        Append($"var {variable} = new {resolvedType}();");
        var initialization = emitter.BeginInitialization(variable);
        EmitAttributes(lookup, variable);
        EmitProperties(lookup, variable, resources, isStyle, isView);
        emitter.EndInitialization(initialization);
        return variable;
    }

    /// <summary>Populates the ordered group-style collection on an actual ItemsControl.</summary>
    /// <param name="property">The qualified property.</param>
    /// <param name="variable">The receiving control.</param>
    /// <returns>Whether grouping handled the property.</returns>
    internal bool EmitProperty(XElement property, string variable)
    {
        var parts = property.Name.LocalName.Split('.');
        if (!IsGroupingProperty(parts))
        {
            return false;
        }

        ValidateItemsControlOwner(property, parts);
        ValidateProperty(property);
        if (parts[MemberPartIndex] == GroupStyleSelectorName)
        {
            throw syntax.Error(
                property,
                "GroupStyleSelector is a delegate; use an x:Static member or StaticResource attribute.");
        }

        EmitGroupStyleCollection(property, variable);
        return true;
    }

    /// <summary>Maps grouping resource slots to their actual public CLR types.</summary>
    /// <param name="name">The slot.</param>
    /// <returns>The qualified cast type.</returns>
    private static string ResourceType(string name) => name switch
    {
        "HeaderTemplate" => "global::System.Windows.DataTemplate",
        "HeaderTemplateSelector" => "global::System.Windows.Controls.DataTemplateSelector",
        "ContainerStyle" => "global::System.Windows.Style",
        "ContainerStyleSelector" => "global::System.Windows.Controls.StyleSelector",
        "Converter" => "global::System.Windows.Data.IValueConverter",
        "CustomSort" => "global::System.Collections.IComparer",
        HeaderStringFormatName or PropertyNameName => "string",
        "HidesIfEmpty" => "bool",
        "Culture" => "global::System.Globalization.CultureInfo",
        "StringComparison" => "global::System.StringComparison",
        _ => "object",
    };

    /// <summary>Chooses the supported attribute set for a grouping object.</summary>
    /// <param name="isStyle">Whether the object is a GroupStyle.</param>
    /// <param name="isView">Whether the object is a CollectionViewSource.</param>
    /// <returns>The supported attribute names.</returns>
    private static string[] SupportedAttributes(bool isStyle, bool isView)
    {
        if (isStyle)
        {
            return GroupStyleAttributes;
        }

        return isView ? CollectionViewSourceAttributes : PropertyGroupDescriptionAttributes;
    }

    /// <summary>Determines whether a qualified property belongs to grouping presentation.</summary>
    /// <param name="parts">The qualified property components.</param>
    /// <returns>Whether this emitter owns the property.</returns>
    private static bool IsGroupingProperty(string[] parts) =>
        parts.Length == QualifiedPropertyPartCount &&
        parts[MemberPartIndex] is GroupStyleName or GroupStyleSelectorName;

    /// <summary>Checks whether an element is a custom or known framework ItemsControl.</summary>
    /// <param name="element">The candidate owner.</param>
    /// <returns>Whether the owner can expose grouping properties.</returns>
    private static bool IsItemsControl(XElement element) =>
        XamlTypes.IsCustomClrElement(element) || ItemsControlTypes.Contains(XamlTypes.Resolve(element));

    /// <summary>Checks whether a grouping property is nested beneath an ItemsControl.</summary>
    /// <param name="property">The grouping property.</param>
    /// <returns>Whether the parent is a supported ItemsControl.</returns>
    private static bool HasItemsControlOwner(XElement property) =>
        property.Parent is { } parent && IsItemsControl(parent);

    /// <summary>Checks the accepted ComponentModel CLR namespace spelling.</summary>
    /// <param name="namespaceName">The XAML namespace.</param>
    /// <returns>Whether the namespace declares System.ComponentModel.</returns>
    private static bool IsComponentModelNamespace(string namespaceName) =>
        namespaceName == "clr-namespace:System.ComponentModel" ||
        namespaceName.StartsWith("clr-namespace:System.ComponentModel;", StringComparison.Ordinal);

    /// <summary>Checks one SortDescription attribute name.</summary>
    /// <param name="attribute">The candidate attribute.</param>
    /// <returns>Whether the attribute is supported.</returns>
    private static bool IsSortDescriptionAttribute(XAttribute attribute) =>
        attribute.Name.Namespace == XNamespace.None &&
        attribute.Name.LocalName is PropertyNameName or DirectionName;

    /// <summary>Removes the XAML escaped-markup prefix from a string format.</summary>
    /// <param name="text">The XAML attribute text.</param>
    /// <returns>The quoted generated literal.</returns>
    private static string FormatStringValue(string text)
    {
        var value = text.StartsWith(EscapedMarkupPrefix, StringComparison.Ordinal)
            ? text[EscapedMarkupPrefix.Length..]
            : text;
        return XamlSyntax.Quote(value);
    }

    /// <summary>Emits ordinary grouping-object attributes in source order.</summary>
    /// <param name="lookup">The lexical resource context.</param>
    /// <param name="variable">The generated object variable.</param>
    private void EmitAttributes(ResourceContext lookup, string variable)
    {
        foreach (var attribute in lookup.Element.Attributes())
        {
            if (attribute.IsNamespaceDeclaration || attribute.Name.Namespace == XamlSyntax.Language)
            {
                continue;
            }

            if (attribute.Name.LocalName == "Filter")
            {
                EmitFilter(attribute, variable);
                continue;
            }

            if (attribute.Name.LocalName == SourceName &&
                attribute.Value.StartsWith("{Binding", StringComparison.Ordinal))
            {
                EmitSourceBinding(attribute, lookup, variable);
                continue;
            }

            var value = AttributeValue(attribute, lookup);
            Append($"{variable}.{attribute.Name.LocalName} = {value};");
        }
    }

    /// <summary>Emits the CollectionViewSource filter event handler.</summary>
    /// <param name="attribute">The Filter attribute.</param>
    /// <param name="variable">The generated object variable.</param>
    private void EmitFilter(XAttribute attribute, string variable)
    {
        if (!XamlSyntax.IsIdentifier(attribute.Value))
        {
            throw syntax.Error(attribute, "CollectionViewSource.Filter requires a handler name.");
        }

        Append($"{variable}.Filter += {attribute.Value};");
    }

    /// <summary>Emits a binding to the CollectionViewSource source dependency property.</summary>
    /// <param name="attribute">The Source binding attribute.</param>
    /// <param name="lookup">The lexical resource context.</param>
    /// <param name="variable">The generated CollectionViewSource variable.</param>
    private void EmitSourceBinding(XAttribute attribute, ResourceContext lookup, string variable)
    {
        var resourceLookup = lookup.UseSceneLookup
            ? emitter.SceneLookup(lookup.Element, "{0}") ?? $"{lookup.Dictionary}[{{0}}]"
            : $"{lookup.Dictionary}[{{0}}]";
        var binding = new BindingMarkupParser(syntax).Parse(attribute, resourceLookup);
        Append(
            $"global::System.Windows.Data.BindingOperations.SetBinding({variable}, " +
            $"global::System.Windows.Data.CollectionViewSource.SourceProperty, {binding});");
    }

    /// <summary>Emits supported property-element collections and object values.</summary>
    /// <param name="lookup">The lexical resource context.</param>
    /// <param name="variable">The generated object variable.</param>
    /// <param name="resources">The shared resource emitter.</param>
    /// <param name="isStyle">Whether the object is a GroupStyle.</param>
    /// <param name="isView">Whether the object is a CollectionViewSource.</param>
    private void EmitProperties(
        ResourceContext lookup,
        string variable,
        ResourceEmitter resources,
        bool isStyle,
        bool isView)
    {
        var assigned = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in lookup.Element.Elements())
        {
            var name = ValidateOwnedProperty(lookup.Element, property, assigned);
            ValidateProperty(property);
            EmitPropertyValue(
                property,
                lookup,
                variable,
                resources,
                name,
                isStyle,
                isView);
        }
    }

    /// <summary>Validates ownership and single assignment for one grouping property element.</summary>
    /// <param name="element">The owning grouping object.</param>
    /// <param name="property">The property element.</param>
    /// <param name="assigned">The already assigned property names.</param>
    /// <returns>The property member name.</returns>
    private string ValidateOwnedProperty(XElement element, XElement property, HashSet<string> assigned)
    {
        var parts = property.Name.LocalName.Split('.');
        var isOwned = parts.Length == QualifiedPropertyPartCount &&
            parts[OwnerPartIndex] == element.Name.LocalName &&
            property.Name.Namespace == element.Name.Namespace;
        if (!isOwned)
        {
            throw syntax.Error(property, "Grouping objects require their own qualified property elements.");
        }

        var name = parts[MemberPartIndex];
        if (!assigned.Add(name) || element.Attribute(name) is not null)
        {
            throw syntax.Error(property, $"Property '{name}' can be assigned only once.");
        }

        return name;
    }

    /// <summary>Routes a validated grouping property to its bounded emitter.</summary>
    /// <param name="property">The property element.</param>
    /// <param name="lookup">The lexical resource context.</param>
    /// <param name="variable">The generated object variable.</param>
    /// <param name="resources">The shared resource emitter.</param>
    /// <param name="name">The property member name.</param>
    /// <param name="isStyle">Whether the object is a GroupStyle.</param>
    /// <param name="isView">Whether the object is a CollectionViewSource.</param>
    private void EmitPropertyValue(
        XElement property,
        ResourceContext lookup,
        string variable,
        ResourceEmitter resources,
        string name,
        bool isStyle,
        bool isView)
    {
        if (TryEmitDescriptionCollection(
            property,
            lookup,
            variable,
            resources,
            name,
            isStyle,
            isView))
        {
            return;
        }

        if (TryEmitGroupStyleProperty(property, lookup.Dictionary, variable, resources, name, isStyle))
        {
            return;
        }

        throw syntax.Error(
            property,
            $"Unsupported grouping property '{name}'. GroupStyle.Panel and ItemsPanelTemplate are not implemented.");
    }

    /// <summary>Emits CollectionViewSource and PropertyGroupDescription collection properties.</summary>
    /// <param name="property">The property element.</param>
    /// <param name="lookup">The lexical resource context.</param>
    /// <param name="variable">The generated object variable.</param>
    /// <param name="resources">The shared resource emitter.</param>
    /// <param name="name">The property member name.</param>
    /// <param name="isStyle">Whether the object is a GroupStyle.</param>
    /// <param name="isView">Whether the object is a CollectionViewSource.</param>
    /// <returns>Whether a collection property was emitted.</returns>
    private bool TryEmitDescriptionCollection(
        XElement property,
        ResourceContext lookup,
        string variable,
        ResourceEmitter resources,
        string name,
        bool isStyle,
        bool isView)
    {
        return (isStyle, isView, name) switch
        {
            (false, true, SortDescriptionsName) => EmitSortDescriptions(property, variable),
            (_, true, GroupDescriptionsName) => EmitGroupDescriptions(
                property,
                lookup.Dictionary,
                variable,
                lookup.UseSceneLookup),
            (false, false, GroupNamesName) => EmitGroupNames(property, lookup.Dictionary, variable, resources),
            _ => false,
        };
    }

    /// <summary>Emits object and format properties owned by GroupStyle.</summary>
    /// <param name="property">The property element.</param>
    /// <param name="dictionary">The lexical resource lookup.</param>
    /// <param name="variable">The generated object variable.</param>
    /// <param name="resources">The shared resource emitter.</param>
    /// <param name="name">The property member name.</param>
    /// <param name="isStyle">Whether the object is a GroupStyle.</param>
    /// <returns>Whether a GroupStyle property was emitted.</returns>
    private bool TryEmitGroupStyleProperty(
        XElement property,
        string dictionary,
        string variable,
        ResourceEmitter resources,
        string name,
        bool isStyle)
    {
        if (!isStyle)
        {
            return false;
        }

        if (name == HeaderStringFormatName)
        {
            EmitHeaderStringFormat(property, dictionary, variable, resources);
            return true;
        }

        if (!GroupStyleObjectProperties.Contains(name))
        {
            return false;
        }

        EmitGroupStyleObject(property, dictionary, variable, resources, name);
        return true;
    }

    /// <summary>Emits ordered PropertyGroupDescription children.</summary>
    /// <param name="property">The GroupDescriptions property element.</param>
    /// <param name="dictionary">The lexical resource lookup.</param>
    /// <param name="variable">The generated CollectionViewSource variable.</param>
    /// <param name="useSceneLookup">Whether static resources use lexical scene scopes.</param>
    /// <returns>Always true after successful emission.</returns>
    private bool EmitGroupDescriptions(
        XElement property,
        string dictionary,
        string variable,
        bool useSceneLookup)
    {
        foreach (var child in property.Elements())
        {
            if (!IsObject(child) || child.Name.LocalName != PropertyGroupDescriptionName)
            {
                throw syntax.Error(
                    child,
                    "GroupDescriptions currently requires PropertyGroupDescription objects.");
            }

            Append(
                $"{variable}.GroupDescriptions.Add(" +
                $"{EmitObject(child, dictionary, allowKey: false, useSceneLookup: useSceneLookup)});");
        }

        return true;
    }

    /// <summary>Emits explicit x:String group memberships.</summary>
    /// <param name="property">The GroupNames property element.</param>
    /// <param name="dictionary">The lexical resource lookup.</param>
    /// <param name="variable">The generated PropertyGroupDescription variable.</param>
    /// <param name="resources">The shared resource emitter.</param>
    /// <returns>Always true after successful emission.</returns>
    private bool EmitGroupNames(
        XElement property,
        string dictionary,
        string variable,
        ResourceEmitter resources)
    {
        foreach (var child in property.Elements())
        {
            if (child.Name != XamlSyntax.Language + "String")
            {
                throw syntax.Error(child, "Declarative GroupNames currently supports x:String values.");
            }

            Append($"{variable}.GroupNames.Add({resources.EmitValue(child, dictionary)});");
        }

        return true;
    }

    /// <summary>Emits one object-valued GroupStyle property.</summary>
    /// <param name="property">The GroupStyle property element.</param>
    /// <param name="dictionary">The lexical resource lookup.</param>
    /// <param name="variable">The generated GroupStyle variable.</param>
    /// <param name="resources">The shared resource emitter.</param>
    /// <param name="name">The property member name.</param>
    private void EmitGroupStyleObject(
        XElement property,
        string dictionary,
        string variable,
        ResourceEmitter resources,
        string name)
    {
        var child = syntax.SingleChild(property, $"GroupStyle.{name} requires one object.");
        var expected = ResourceType(name);
        if (!XamlTypes.IsCustomClrElement(child) && XamlTypes.Resolve(child) != expected)
        {
            throw syntax.Error(child, $"GroupStyle.{name} requires {expected}.");
        }

        Append($"{variable}.{name} = {resources.EmitValue(child, dictionary)};");
    }

    /// <summary>Emits the x:String form of GroupStyle.HeaderStringFormat.</summary>
    /// <param name="property">The HeaderStringFormat property element.</param>
    /// <param name="dictionary">The lexical resource lookup.</param>
    /// <param name="variable">The generated GroupStyle variable.</param>
    /// <param name="resources">The shared resource emitter.</param>
    private void EmitHeaderStringFormat(
        XElement property,
        string dictionary,
        string variable,
        ResourceEmitter resources)
    {
        var child = syntax.SingleChild(
            property,
            "GroupStyle.HeaderStringFormat requires one x:String object.");
        if (child.Name != XamlSyntax.Language + "String")
        {
            throw syntax.Error(child, "GroupStyle.HeaderStringFormat requires an x:String object.");
        }

        Append($"{variable}.HeaderStringFormat = {resources.EmitValue(child, dictionary)};");
    }

    /// <summary>Requires the property and its parent to describe a supported ItemsControl.</summary>
    /// <param name="property">The owner-qualified grouping property.</param>
    /// <param name="parts">The qualified property components.</param>
    private void ValidateItemsControlOwner(XElement property, string[] parts)
    {
        ValidateGroupingPropertyName(property, parts);
        ValidateGroupingPropertyParent(property);
    }

    /// <summary>Requires a presentation-namespace property on a known ItemsControl type.</summary>
    /// <param name="property">The owner-qualified grouping property.</param>
    /// <param name="parts">The qualified property components.</param>
    private void ValidateGroupingPropertyName(XElement property, string[] parts)
    {
        if (property.Name.NamespaceName == XamlTypes.PresentationNamespace &&
            ItemsControlNames.Contains(parts[OwnerPartIndex]))
        {
            return;
        }

        throw syntax.Error(property, "Unsupported grouping property owner.");
    }

    /// <summary>Requires the grouping property parent to be an ItemsControl.</summary>
    /// <param name="property">The owner-qualified grouping property.</param>
    private void ValidateGroupingPropertyParent(XElement property)
    {
        if (HasItemsControlOwner(property))
        {
            return;
        }

        throw syntax.Error(property, "Grouping properties require an ItemsControl owner.");
    }

    /// <summary>Emits ordered GroupStyle collection entries.</summary>
    /// <param name="property">The GroupStyle property element.</param>
    /// <param name="variable">The receiving ItemsControl variable.</param>
    private void EmitGroupStyleCollection(XElement property, string variable)
    {
        var resources = new ResourceEmitter(syntax, emitter);
        foreach (var child in property.Elements())
        {
            if (child.Name == XName.Get("StaticResource", XamlTypes.PresentationNamespace))
            {
                EmitGroupStyleResource(child, property, variable, resources);
                continue;
            }

            if (!IsObject(child) || child.Name.LocalName != GroupStyleName)
            {
                throw syntax.Error(child, "ItemsControl.GroupStyle requires GroupStyle objects.");
            }

            var useSceneLookup = emitter.ResourceLookup is null;
            var dictionary = emitter.ResourceLookup ?? emitter.SceneResourceDictionary(property);
            var value = EmitObject(child, dictionary, allowKey: false, useSceneLookup: useSceneLookup);
            Append($"{variable}.GroupStyle.Add({value});");
        }
    }

    /// <summary>Emits one StaticResource GroupStyle collection entry.</summary>
    /// <param name="child">The StaticResource element.</param>
    /// <param name="property">The containing GroupStyle property.</param>
    /// <param name="variable">The receiving ItemsControl variable.</param>
    /// <param name="resources">The shared resource emitter.</param>
    private void EmitGroupStyleResource(
        XElement child,
        XElement property,
        string variable,
        ResourceEmitter resources)
    {
        resources.ValidateAttributes(child, ["ResourceKey"]);
        ValidateWhitespace(child);
        var key = child.Attribute("ResourceKey")?.Value;
        if (string.IsNullOrWhiteSpace(key) || child.HasElements)
        {
            throw syntax.Error(child, "GroupStyle StaticResource requires a string ResourceKey and no children.");
        }

        var quotedKey = XamlSyntax.Quote(key);
        var lookup = emitter.ResourceLookup is { } dictionary
            ? $"{dictionary}[{quotedKey}]"
            : emitter.SceneLookup(property, quotedKey) ?? $"{variable}.FindResource({quotedKey})";
        Append($"{variable}.GroupStyle.Add(({GroupStyleType})({lookup}));");
    }

    /// <summary>Emits ordered SortDescription values using the actual ComponentModel CLR namespace.</summary>
    /// <param name="property">The description collection.</param>
    /// <param name="variable">The containing object.</param>
    /// <returns>Always true after successful emission.</returns>
    private bool EmitSortDescriptions(XElement property, string variable)
    {
        foreach (var child in property.Elements())
        {
            ValidateSortDescription(child);
            EmitSortDescription(child, variable);
        }

        return true;
    }

    /// <summary>Validates one bounded SortDescription declaration.</summary>
    /// <param name="element">The SortDescription element.</param>
    private void ValidateSortDescription(XElement element)
    {
        if (element.Name.LocalName != "SortDescription" || !IsComponentModelNamespace(element.Name.NamespaceName))
        {
            throw syntax.Error(
                element,
                "SortDescriptions requires System.ComponentModel.SortDescription elements.");
        }

        ValidateSortDescriptionAttributes(element);
        ValidateWhitespace(element);
        ValidateSortDescriptionContent(element);
    }

    /// <summary>Rejects unsupported SortDescription attributes.</summary>
    /// <param name="element">The SortDescription element.</param>
    private void ValidateSortDescriptionAttributes(XElement element)
    {
        foreach (var attribute in element.Attributes())
        {
            if (!attribute.IsNamespaceDeclaration && !IsSortDescriptionAttribute(attribute))
            {
                throw syntax.Error(attribute, "Unsupported SortDescription attribute.");
            }
        }
    }

    /// <summary>Rejects nested property elements on SortDescription.</summary>
    /// <param name="element">The SortDescription element.</param>
    private void ValidateSortDescriptionContent(XElement element)
    {
        if (!element.HasElements)
        {
            return;
        }

        throw syntax.Error(element, "SortDescription does not support property elements.");
    }

    /// <summary>Emits one validated SortDescription value.</summary>
    /// <param name="element">The SortDescription element.</param>
    /// <param name="variable">The containing object.</param>
    private void EmitSortDescription(XElement element, string variable)
    {
        var name = element.Attribute(PropertyNameName)?.Value ?? string.Empty;
        var direction = element.Attribute(DirectionName)?.Value ?? "Ascending";
        if (direction is not ("Ascending" or "Descending"))
        {
            throw syntax.Error(
                element.Attribute(DirectionName)!,
                "SortDescription.Direction requires Ascending or Descending.");
        }

        Append(
            $"{variable}.SortDescriptions.Add(new global::System.ComponentModel.SortDescription(" +
            $"{XamlSyntax.Quote(name)}, global::System.ComponentModel.ListSortDirection.{direction}));");
    }

    /// <summary>Compiles a bounded literal, static member, or lexical resource reference.</summary>
    /// <param name="attribute">The original attribute.</param>
    /// <param name="lookup">The lexical resource context.</param>
    /// <returns>The typed value expression.</returns>
    private string AttributeValue(XAttribute attribute, ResourceContext lookup)
    {
        if (StaticMemberMarkup.TryParse(attribute, syntax, out var member))
        {
            return member;
        }

        if (attribute.Value.StartsWith(StaticResourcePrefix, StringComparison.Ordinal) &&
            attribute.Value.EndsWith('}'))
        {
            return StaticResourceValue(attribute, lookup);
        }

        if (attribute.Name.LocalName == HeaderStringFormatName)
        {
            return FormatStringValue(attribute.Value);
        }

        if (attribute.Value.StartsWith('{'))
        {
            throw syntax.Error(attribute, "Grouping attributes support StaticResource and x:Static markup only.");
        }

        return LiteralAttributeValue(attribute);
    }

    /// <summary>Compiles a lexical StaticResource reference.</summary>
    /// <param name="attribute">The grouping attribute.</param>
    /// <param name="lookup">The lexical resource context.</param>
    /// <returns>The typed resource expression.</returns>
    private string StaticResourceValue(XAttribute attribute, ResourceContext lookup)
    {
        var key = attribute.Value[StaticResourcePrefix.Length..^1].Trim();
        if (key.Length == 0 || key.Contains('{', StringComparison.Ordinal) || key.Contains('}', StringComparison.Ordinal))
        {
            throw syntax.Error(attribute, "StaticResource requires a string key.");
        }

        var quotedKey = XamlSyntax.Quote(key);
        var expression = lookup.UseSceneLookup
            ? emitter.SceneLookup(lookup.Element, quotedKey) ?? $"{lookup.Dictionary}[{quotedKey}]"
            : $"{lookup.Dictionary}[{quotedKey}]";
        var type = ResourceType(attribute.Name.LocalName);
        return lookup.UseSceneLookup ? $"({type})({expression})" : $"({type}){expression}";
    }

    /// <summary>Compiles one supported scalar grouping literal.</summary>
    /// <param name="attribute">The grouping attribute.</param>
    /// <returns>The generated scalar expression.</returns>
    private string LiteralAttributeValue(XAttribute attribute)
    {
        var text = attribute.Value;
        return attribute.Name.LocalName switch
        {
            PropertyNameName => XamlSyntax.Quote(text),
            "Culture" => $"global::System.Globalization.CultureInfo.GetCultureInfo({XamlSyntax.Quote(text)})",
            "StringComparison" => StringComparisonValue(attribute),
            "HidesIfEmpty" => BooleanValue(attribute),
            _ => throw syntax.Error(
                attribute,
                $"Unsupported literal for grouping property '{attribute.Name.LocalName}'."),
        };
    }

    /// <summary>Compiles a supported StringComparison literal.</summary>
    /// <param name="attribute">The StringComparison attribute.</param>
    /// <returns>The qualified enum expression.</returns>
    private string StringComparisonValue(XAttribute attribute)
    {
        if (!StringComparisonNames.Contains(attribute.Value))
        {
            throw syntax.Error(
                attribute,
                $"Unsupported literal for grouping property '{attribute.Name.LocalName}'.");
        }

        return $"global::System.StringComparison.{attribute.Value}";
    }

    /// <summary>Compiles a supported Boolean grouping literal.</summary>
    /// <param name="attribute">The Boolean attribute.</param>
    /// <returns>The generated Boolean literal.</returns>
    private string BooleanValue(XAttribute attribute)
    {
        if (!bool.TryParse(attribute.Value, out var value))
        {
            throw syntax.Error(
                attribute,
                $"Unsupported literal for grouping property '{attribute.Name.LocalName}'.");
        }

        return value ? "true" : "false";
    }

    /// <summary>Rejects property metadata and non-whitespace text with original source locations.</summary>
    /// <param name="property">The property declaration.</param>
    private void ValidateProperty(XElement property)
    {
        foreach (var attribute in property.Attributes())
        {
            if (!attribute.IsNamespaceDeclaration)
            {
                throw syntax.Error(attribute, "Property elements do not support attributes.");
            }
        }

        ValidateWhitespace(property);
    }

    /// <summary>Rejects significant text in object and collection declarations.</summary>
    /// <param name="element">The declaration.</param>
    private void ValidateWhitespace(XElement element)
    {
        foreach (var node in element.Nodes())
        {
            if (node is XText text && !string.IsNullOrWhiteSpace(text.Value))
            {
                throw syntax.Error(text, "Grouping declarations do not accept direct text.");
            }
        }
    }

    /// <summary>Appends a generated statement.</summary>
    /// <param name="statement">The statement.</param>
    private void Append(string statement) => _ = emitter.Statements.AppendLine(statement);

    /// <summary>Composes a grouping declaration with its lexical resource semantics.</summary>
    /// <param name="Element">The grouping declaration.</param>
    /// <param name="Dictionary">The direct dictionary expression.</param>
    /// <param name="UseSceneLookup">Whether scene scopes participate in lookup.</param>
    private readonly record struct ResourceContext(
        XElement Element,
        string Dictionary,
        bool UseSceneLookup);
}
