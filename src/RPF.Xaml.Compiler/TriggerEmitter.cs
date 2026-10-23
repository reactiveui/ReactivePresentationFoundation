// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Compiles property and binding triggers in styles and templates.</summary>
internal sealed class TriggerEmitter
{
    /// <summary>The binding attribute name.</summary>
    private const string BindingAttribute = "Binding";

    /// <summary>The value attribute name.</summary>
    private const string ValueAttribute = "Value";

    /// <summary>The property attribute name.</summary>
    private const string PropertyAttribute = "Property";

    /// <summary>The named property source attribute.</summary>
    private const string SourceNameAttribute = "SourceName";

    /// <summary>The canonical DataTrigger binding property element.</summary>
    private static readonly XamlName DataTriggerBindingName = XamlName.Get("DataTrigger.Binding", XamlTypes.PresentationNamespace);

    /// <summary>The canonical Binding object element.</summary>
    private static readonly XamlName BindingName = XamlName.Get("Binding", XamlTypes.PresentationNamespace);

    /// <summary>The canonical MultiBinding object element.</summary>
    private static readonly XamlName MultiBindingName = XamlName.Get("MultiBinding", XamlTypes.PresentationNamespace);

    /// <summary>The source diagnostics.</summary>
    private readonly XamlSyntax _syntax;

    /// <summary>The shared output.</summary>
    private readonly XamlEmitter _emitter;

    /// <summary>The shared setter compiler.</summary>
    private readonly ResourceEmitter _resources;

    /// <summary>Initializes a new instance of the <see cref="TriggerEmitter"/> class.</summary>
    /// <param name="syntax">The source diagnostics.</param>
    /// <param name="emitter">The shared output.</param>
    /// <param name="resources">The setter compiler.</param>
    internal TriggerEmitter(XamlSyntax syntax, XamlEmitter emitter, ResourceEmitter resources)
    {
        _syntax = syntax;
        _emitter = emitter;
        _resources = resources;
    }

    /// <summary>Emits a trigger collection.</summary>
    /// <param name="element">The collection property.</param>
    /// <param name="dictionary">The resource lookup.</param>
    /// <param name="owner">The owning style or template.</param>
    /// <param name="target">The target type.</param>
    /// <param name="names">The optional template name map.</param>
    internal void Emit(XamlElement element, string dictionary, string owner, string target, Dictionary<string, string>? names)
    {
        _resources.ValidateAttributes(element, []);
        foreach (var trigger in element.Elements())
        {
            EmitTrigger(trigger, dictionary, owner, target, names);
        }
    }

    /// <summary>Compiles one validated trigger declaration.</summary>
    /// <param name="trigger">The trigger declaration.</param>
    /// <param name="dictionary">The resource lookup.</param>
    /// <param name="owner">The collection owner.</param>
    /// <param name="target">The target type.</param>
    /// <param name="names">The optional template name map.</param>
    private void EmitTrigger(XamlElement trigger, string dictionary, string owner, string target, Dictionary<string, string>? names)
    {
        var kind = trigger.Name.LocalName;
        if (kind is not ("Trigger" or "DataTrigger" or "MultiTrigger" or "MultiDataTrigger"))
        {
            throw _syntax.Error(trigger, $"Unsupported trigger '{kind}'.");
        }

        var multi = kind.StartsWith("Multi", StringComparison.Ordinal);
        var data = kind.Contains("Data", StringComparison.Ordinal);
        var allowed = data ? new[] { BindingAttribute, ValueAttribute } : [PropertyAttribute, ValueAttribute, SourceNameAttribute];
        _resources.ValidateAttributes(trigger, multi ? [] : allowed);
        var variable = _emitter.NextVariable();
        Append($"var {variable} = new global::System.Windows.{kind}();");
        if (!multi)
        {
            var sourceTarget = ResolveSourceTarget(trigger, variable, target, names);
            var comparison = Comparison(trigger, dictionary, sourceTarget, data, names is not null).Replace("; ", $"; {variable}.", StringComparison.Ordinal);
            Append($"{variable}.{comparison};");
        }

        EmitChildren(trigger, dictionary, variable, target, names, data, multi);

        Append($"{owner}.Triggers.Add({variable});");
    }

    /// <summary>Resolves and emits an optional named template property source.</summary>
    /// <param name="trigger">The single trigger declaration.</param>
    /// <param name="variable">The trigger variable.</param>
    /// <param name="target">The default property owner.</param>
    /// <param name="names">The optional template element name map.</param>
    /// <returns>The source element's declared type or the default owner.</returns>
    private string ResolveSourceTarget(XamlElement trigger, string variable, string target, Dictionary<string, string>? names)
    {
        var sourceName = trigger.Attribute(SourceNameAttribute);
        if (sourceName is null)
        {
            return target;
        }

        var namedType = NamedSourceTarget(sourceName, names);
        Append($"{variable}.SourceName = {XamlSyntax.Quote(sourceName.Value)};");
        return namedType;
    }

    /// <summary>Resolves an exact name within the owning template's visual scope.</summary>
    /// <param name="sourceName">The explicit source name.</param>
    /// <param name="names">The optional template element name map.</param>
    /// <returns>The source element's declared type.</returns>
    private string NamedSourceTarget(XamlAttribute sourceName, Dictionary<string, string>? names)
    {
        if (names is null || !names.TryGetValue(sourceName.Value, out var namedType))
        {
            throw _syntax.Error(sourceName, "Trigger SourceName requires a named template element.");
        }

        return namedType;
    }

    /// <summary>Compiles trigger conditions and setters.</summary>
    /// <param name="trigger">The declaration.</param>
    /// <param name="dictionary">The resource lookup.</param>
    /// <param name="variable">The trigger variable.</param>
    /// <param name="target">The target type.</param>
    /// <param name="names">The optional template name map.</param>
    /// <param name="data">Whether conditions use bindings.</param>
    /// <param name="multi">Whether this trigger permits conditions.</param>
    private void EmitChildren(XamlElement trigger, string dictionary, string variable, string target, Dictionary<string, string>? names, bool data, bool multi)
    {
        var kind = trigger.Name.LocalName;
        foreach (var child in trigger.Elements())
        {
            if (!multi && data && child.Name == DataTriggerBindingName)
            {
                continue;
            }

            if (multi && child.Name.LocalName == $"{kind}.Conditions")
            {
                EmitConditions(child, dictionary, variable, target, names, data);
                continue;
            }

            if (child.Name.LocalName == $"{kind}.Setters")
            {
                _resources.ValidateAttributes(child, []);
                foreach (var setter in child.Elements())
                {
                    _resources.EmitSetter(setter, dictionary, variable, target, names);
                }
            }
            else
            {
                _resources.EmitSetter(child, dictionary, variable, target, names);
            }
        }
    }

    /// <summary>Compiles a condition property block.</summary>
    /// <param name="element">The property block.</param>
    /// <param name="dictionary">The resource lookup.</param>
    /// <param name="variable">The trigger variable.</param>
    /// <param name="target">The target type.</param>
    /// <param name="names">The optional template name map.</param>
    /// <param name="data">Whether conditions use bindings.</param>
    private void EmitConditions(XamlElement element, string dictionary, string variable, string target, Dictionary<string, string>? names, bool data)
    {
        _resources.ValidateAttributes(element, []);
        foreach (var condition in element.Elements())
        {
            if (condition.Name.LocalName != "Condition" || (!data && condition.HasElements))
            {
                throw _syntax.Error(condition, "Conditions requires scalar Condition declarations.");
            }

            ValidateConditionContent(condition, data);
            _resources.ValidateAttributes(condition, data ? [BindingAttribute, ValueAttribute, SourceNameAttribute] : [PropertyAttribute, ValueAttribute, SourceNameAttribute]);
            var comparison = ConditionComparison(condition, dictionary, target, names, data).Replace("; ", ", ", StringComparison.Ordinal);
            Append($"{variable}.Conditions.Add(new global::System.Windows.Condition {{ {comparison} }});");
        }
    }

    /// <summary>Validates the supported binding property and whitespace within a data condition.</summary>
    /// <param name="condition">The condition declaration.</param>
    /// <param name="data">Whether the condition uses a binding.</param>
    private void ValidateConditionContent(XamlElement condition, bool data)
    {
        if (!data)
        {
            return;
        }

        foreach (var node in condition.Nodes())
        {
            if (node is XamlElement child && child.Name.LocalName != "Condition.Binding")
            {
                throw _syntax.Error(child, "Data conditions support only Condition.Binding child declarations.");
            }

            if (node is XamlText text && !string.IsNullOrWhiteSpace(text.Value))
            {
                throw _syntax.Error(text, "Data conditions cannot contain text.");
            }
        }
    }

    /// <summary>Compiles one condition and preserves its explicit source metadata.</summary>
    /// <param name="condition">The condition declaration.</param>
    /// <param name="dictionary">The resource lookup.</param>
    /// <param name="target">The default dependency property owner.</param>
    /// <param name="names">The optional template element name map.</param>
    /// <param name="data">Whether the condition uses a binding.</param>
    /// <returns>The assignment expressions.</returns>
    private string ConditionComparison(XamlElement condition, string dictionary, string target, Dictionary<string, string>? names, bool data)
    {
        var sourceName = condition.Attribute(SourceNameAttribute);
        if (sourceName is null)
        {
            return Comparison(condition, dictionary, target, data, names is not null);
        }

        if (data && sourceName.Value.Length != 0)
        {
            throw _syntax.Error(sourceName, "MultiDataTrigger Condition SourceName must be empty or omitted.");
        }

        var sourceTarget = data ? target : NamedSourceTarget(sourceName, names);
        return $"{Comparison(condition, dictionary, sourceTarget, data, names is not null)}; SourceName = {XamlSyntax.Quote(sourceName.Value)}";
    }

    /// <summary>Compiles the observed property or binding and comparison value.</summary>
    /// <param name="element">The comparison declaration.</param>
    /// <param name="dictionary">The resource lookup.</param>
    /// <param name="target">The default dependency property owner.</param>
    /// <param name="data">Whether this is a binding comparison.</param>
    /// <param name="template">Whether binding rule objects belong to template content.</param>
    /// <returns>The assignment expressions.</returns>
    private string Comparison(XamlElement element, string dictionary, string target, bool data, bool template = false)
    {
        var value = Required(element, ValueAttribute);
        if (data)
        {
            var binding = ComparisonBinding(element, dictionary, template);
            if (value.Value.StartsWith('{'))
            {
                throw _syntax.Error(value, "Data trigger values require a scalar literal.");
            }

            return $"Binding = {binding}; Value = {XamlSyntax.Quote(value.Value)}";
        }

        var property = Required(element, PropertyAttribute);
        var separator = property.Value.LastIndexOf('.');
        var owner = separator < 0 ? target : XamlTypes.ResolveType(element, property.Value[..separator]);
        var name = separator < 0 ? property.Value : property.Value[(separator + 1)..];
        if (!XamlSyntax.IsIdentifier(name))
        {
            throw _syntax.Error(property, "Trigger Property requires a dependency property name.");
        }

        string literal;
        try
        {
            literal = new AttributeValues(_syntax).Parse(new XamlAttribute { Name = name, Value = value.Value });
        }
        catch (InvalidDataException)
        {
            throw _syntax.Error(value, $"Unsupported trigger comparison value for '{name}'.");
        }

        return $"Property = {owner}.{name}Property; Value = {literal}";
    }

    /// <summary>Compiles the single attribute or object assignment to a comparison binding.</summary>
    /// <param name="trigger">The data comparison declaration.</param>
    /// <param name="dictionary">The resource lookup dictionary.</param>
    /// <param name="template">Whether binding rule objects belong to template content.</param>
    /// <returns>The binding expression or emitted object variable.</returns>
    private string ComparisonBinding(XamlElement trigger, string dictionary, bool template)
    {
        if (_emitter.SceneLookup(trigger, "resourceKey") is not { } lookup)
        {
            return EmitComparisonBinding(trigger, $"{dictionary}[{{0}}]", template);
        }

        var function = _emitter.NextVariable();

        // XML cannot supply a NUL, and quoted user values escape control characters.
        // Track actual lookup emission without interpreting user text or generated C# tokens.
        var marker = $"\0{function}\0";
        var start = _emitter.Statements.Length;
        var binding = EmitComparisonBinding(trigger, $"{marker}({{0}})", template);
        var length = _emitter.Statements.Length - start;
        var statements = _emitter.Statements.ToString(start, length);
        if (binding.Contains(marker, StringComparison.Ordinal) || statements.Contains(marker, StringComparison.Ordinal))
        {
            _ = _emitter.Statements.Replace(marker, function, start, length);
            binding = binding.Replace(marker, function, StringComparison.Ordinal);
            Append($"object {function}(object resourceKey) => ({lookup})!;");
        }

        return binding;
    }

    /// <summary>Emits a validated binding using the supplied resource lookup expression.</summary>
    /// <param name="trigger">The data comparison declaration.</param>
    /// <param name="lookup">The lookup expression containing a quoted-key placeholder.</param>
    /// <param name="template">Whether binding rule objects belong to template content.</param>
    /// <returns>The binding expression or emitted object variable.</returns>
    private string EmitComparisonBinding(XamlElement trigger, string lookup, bool template)
    {
        var propertyName = XamlName.Get($"{trigger.Name.LocalName}.Binding", XamlTypes.PresentationNamespace);
        var property = FindBindingProperty(trigger, propertyName);
        if (property is null)
        {
            return new BindingMarkupParser(_syntax).Parse(Required(trigger, BindingAttribute), lookup);
        }

        _syntax.RejectAttributes(property, $"{propertyName.LocalName} cannot contain attributes.");
        foreach (var node in property.Nodes())
        {
            if (node is XamlText text && !string.IsNullOrWhiteSpace(text.Value))
            {
                throw _syntax.Error(text, $"{propertyName.LocalName} cannot contain text.");
            }
        }

        var binding = _syntax.SingleChild(property, $"{propertyName.LocalName} requires exactly one Binding or MultiBinding object.");
        if (binding.Name == BindingName)
        {
            return new BindingElementEmitter(_syntax, _emitter).EmitObject(binding, lookup, allowKey: false, template);
        }

        return binding.Name == MultiBindingName
            ? new MultiBindingElementEmitter(_syntax, _emitter).EmitObject(binding, lookup, allowKey: false, template)
            : throw _syntax.Error(binding, $"{propertyName.LocalName} requires a presentation Binding or MultiBinding object.");
    }

    /// <summary>Finds a single canonical property assignment and rejects duplicates.</summary>
    /// <param name="trigger">The comparison declaration.</param>
    /// <param name="propertyName">The canonical binding property name.</param>
    /// <returns>The property assignment, or null for attribute syntax.</returns>
    private XamlElement? FindBindingProperty(XamlElement trigger, XamlName propertyName)
    {
        XamlElement? property = null;
        foreach (var child in trigger.Elements())
        {
            if (child.Name.LocalName != propertyName.LocalName)
            {
                continue;
            }

            if (child.Name != propertyName)
            {
                throw _syntax.Error(child, $"{propertyName.LocalName} requires the presentation namespace.");
            }

            if (property is not null || trigger.Attribute(BindingAttribute) is not null)
            {
                throw _syntax.Error(child, $"{propertyName.LocalName} can be assigned only once.");
            }

            property = child;
        }

        return property;
    }

    /// <summary>Requires an attribute with source diagnostics.</summary>
    /// <param name="element">The declaration.</param>
    /// <param name="name">The required attribute name.</param>
    /// <returns>The source attribute.</returns>
    private XamlAttribute Required(XamlElement element, string name) => element.Attribute(name) ?? throw _syntax.Error(element, $"{element.Name.LocalName} requires {name}.");

    /// <summary>Appends a generated statement.</summary>
    /// <param name="statement">The generated statement.</param>
    private void Append(string statement) => _ = _emitter.Statements.AppendLine(statement);
}
