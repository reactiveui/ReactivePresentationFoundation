// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;

namespace RPF.Themes.Tests;

/// <summary>Writes the structure of a theme style as text, so that two dictionaries can be compared: setters, template trees and triggers, but not object identity.</summary>
internal static class ThemeDictionaryDescriber
{
    /// <summary>The indentation of one level.</summary>
    private const string Step = "  ";

    /// <summary>The prefix of the identifiers the framework gives to elements of a template that have no name.</summary>
    private const string GeneratedPrefix = "~ChildID";

    /// <summary>The marker of a value that is not written in detail.</summary>
    private const string Elided = "...";

    /// <summary>The private list of the property values of a factory.</summary>
    private const string ValuesField = "_values";

    /// <summary>The name of the value of a stored factory value.</summary>
    private const string ValueMember = "Value";

    /// <summary>The name of the flag of a stored factory value that marks a resource reference.</summary>
    private const string IsResourceMember = "IsResource";

    /// <summary>The path of a binding to one dependency property.</summary>
    private const string SingleParameter = "(0)";

    /// <summary>The label of the name of the element a trigger watches.</summary>
    private const string SourceLabel = " source=";

    /// <summary>The depth of the lines below a value of a factory.</summary>
    private const int ChildDepth = 2;

    /// <summary>The line break of the description.</summary>
    private const char Break = '\n';

    /// <summary>The binding flags for the private members that the description reads.</summary>
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Describes the entry of a dictionary.</summary>
    /// <param name="value">The entry.</param>
    /// <returns>The description.</returns>
    internal static string Describe(object? value)
    {
        var sb = new StringBuilder();
        Write(sb, value, 0);
        return sb.ToString();
    }

    /// <summary>Describes a key of a dictionary.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The description of the key.</returns>
    internal static string DescribeKey(object key) => key switch
    {
        Type type => $"type:{type.Name}",
        ComponentResourceKey component => $"component:{component.TypeInTargetAssembly?.Name}.{component.ResourceId}",
        ResourceKey other => $"{other.GetType().Name}:{other}",
        _ => key.ToString() ?? string.Empty,
    };

    /// <summary>Writes the description of a value.</summary>
    /// <param name="sb">The text being written.</param>
    /// <param name="value">The value.</param>
    /// <param name="depth">The depth of the value.</param>
    private static void Write(StringBuilder sb, object? value, int depth)
    {
        var indent = string.Concat(Enumerable.Repeat(Step, depth));
        if (value is Style style)
        {
            WriteStyle(sb, style, depth);
        }
        else if (value is FrameworkTemplate template)
        {
            WriteTemplate(sb, template, depth);
        }
        else if (value is FrameworkElementFactory factory)
        {
            WriteFactory(sb, factory, depth);
        }
        else if (value is TriggerBase trigger)
        {
            WriteTrigger(sb, trigger, depth);
        }
        else if (value is Setter setter)
        {
            WriteSetter(sb, setter, depth);
        }
        else
        {
            _ = sb.Append(indent).Append(Scalar(value)).Append(Break);
        }
    }

    /// <summary>Writes a style.</summary>
    /// <param name="sb">The text being written.</param>
    /// <param name="style">The style.</param>
    /// <param name="depth">The depth.</param>
    private static void WriteStyle(StringBuilder sb, Style style, int depth)
    {
        var indent = string.Concat(Enumerable.Repeat(Step, depth));
        _ = sb.Append(indent).Append("Style target=").Append(style.TargetType?.Name).Append(" basedOn=").Append(style.BasedOn?.TargetType?.Name).Append(Break);
        foreach (var line in Sorted(style.Setters, depth + 1))
        {
            _ = sb.Append(line);
        }

        foreach (var line in Sorted(style.Triggers, depth + 1))
        {
            _ = sb.Append(line);
        }

        if (style.BasedOn is null)
        {
            return;
        }

        Write(sb, style.BasedOn, depth + 1);
    }

    /// <summary>Writes the descriptions of the items of a collection in sorted order, because the order of setters and triggers does not matter to a style.</summary>
    /// <param name="items">The items.</param>
    /// <param name="depth">The depth of the items.</param>
    /// <returns>The sorted descriptions.</returns>
    private static List<string> Sorted(IEnumerable items, int depth)
    {
        var lines = new List<string>();
        foreach (var item in items)
        {
            var sb = new StringBuilder();
            Write(sb, item, depth);
            lines.Add(sb.ToString());
        }

        lines.Sort(StringComparer.Ordinal);
        return lines;
    }

    /// <summary>Writes a template.</summary>
    /// <param name="sb">The text being written.</param>
    /// <param name="template">The template.</param>
    /// <param name="depth">The depth.</param>
    private static void WriteTemplate(StringBuilder sb, FrameworkTemplate template, int depth)
    {
        var indent = string.Concat(Enumerable.Repeat(Step, depth));
        var target = template is ControlTemplate control ? control.TargetType?.Name : (template as DataTemplate)?.DataType?.ToString();
        _ = sb.Append(indent).Append(template.GetType().Name).Append(" target=").Append(target).Append(Break);
        if (template.VisualTree is not null)
        {
            WriteFactory(sb, template.VisualTree, depth + 1);
        }

        var triggers = template switch
        {
            ControlTemplate c => (IEnumerable)c.Triggers,
            DataTemplate d => d.Triggers,
            _ => Array.Empty<object>(),
        };
        foreach (var line in Sorted(triggers, depth + 1))
        {
            _ = sb.Append(line);
        }
    }

    /// <summary>Writes a factory with its values and children.</summary>
    /// <param name="sb">The text being written.</param>
    /// <param name="factory">The factory.</param>
    /// <param name="depth">The depth.</param>
    private static void WriteFactory(StringBuilder sb, FrameworkElementFactory factory, int depth)
    {
        var indent = string.Concat(Enumerable.Repeat(Step, depth));
        _ = sb.Append(indent).Append("element ").Append(factory.Type?.Name).Append(" name=").Append(GeneratedName(factory.Name) ? string.Empty : factory.Name).Append(Break);
        var values = (IEnumerable)typeof(FrameworkElementFactory).GetField(ValuesField, Private)!.GetValue(factory)!;
        var lines = new List<string>();
        foreach (var pair in values)
        {
            var pairType = pair.GetType();
            var property = (DependencyProperty)pairType.GetProperty("Key")!.GetValue(pair)!;
            var stored = pairType.GetProperty(ValueMember)!.GetValue(pair)!;
            var storedType = stored.GetType();
            var inner = storedType.GetProperty(ValueMember)!.GetValue(stored);
            var isResource = (bool)storedType.GetProperty(IsResourceMember)!.GetValue(stored)!;
            var line = $"{indent}{Step}{property.OwnerType.Name}.{property.Name}{(isResource ? " resource " : " = ")}{ScalarOrTree(inner, depth + ChildDepth)}{Break}";
            if (!IsDefaultCell(property, inner))
            {
                lines.Add(line);
            }
        }

        lines.Sort(StringComparer.Ordinal);
        foreach (var line in lines)
        {
            _ = sb.Append(line);
        }

        for (var child = factory.FirstChild; child is not null; child = child.NextSibling)
        {
            WriteFactory(sb, child, depth + 1);
        }
    }

    /// <summary>Describes a stored factory value on one line, except for objects that have structure.</summary>
    /// <param name="value">The value.</param>
    /// <param name="depth">The depth.</param>
    /// <returns>The description.</returns>
    private static string ScalarOrTree(object? value, int depth)
    {
        if (value is Style or FrameworkTemplate)
        {
            var sb = new StringBuilder();
            _ = sb.Append(Break);
            Write(sb, value, depth);
            return sb.ToString().TrimEnd(Break);
        }

        return Scalar(value);
    }

    /// <summary>Writes a trigger with its conditions and setters.</summary>
    /// <param name="sb">The text being written.</param>
    /// <param name="trigger">The trigger.</param>
    /// <param name="depth">The depth.</param>
    private static void WriteTrigger(StringBuilder sb, TriggerBase trigger, int depth)
    {
        var indent = string.Concat(Enumerable.Repeat(Step, depth));
        if (trigger is Trigger single)
        {
            _ = sb.Append(CultureInfo.InvariantCulture, $"{indent}trigger {single.Property?.Name} = {Scalar(single.Value)}{SourceLabel}{single.SourceName}{Break}");
            AppendSetters(sb, single.Setters, depth + 1);
            return;
        }

        if (trigger is MultiTrigger multi)
        {
            _ = sb.Append(CultureInfo.InvariantCulture, $"{indent}multitrigger{Break}");
            AppendConditions(sb, multi.Conditions, depth + 1);
            AppendSetters(sb, multi.Setters, depth + 1);
            return;
        }

        if (trigger is DataTrigger data)
        {
            _ = sb.Append(CultureInfo.InvariantCulture, $"{indent}datatrigger {Scalar(data.Binding)} = {Scalar(data.Value)}{Break}");
            AppendSetters(sb, data.Setters, depth + 1);
            return;
        }

        if (trigger is MultiDataTrigger multiData)
        {
            _ = sb.Append(CultureInfo.InvariantCulture, $"{indent}multidatatrigger{Break}");
            AppendConditions(sb, multiData.Conditions, depth + 1);
            AppendSetters(sb, multiData.Setters, depth + 1);
            return;
        }

        _ = sb.Append(CultureInfo.InvariantCulture, $"{indent}{trigger.GetType().Name}{Break}");
    }

    /// <summary>Writes the conditions of a multiple trigger in their order.</summary>
    /// <param name="sb">The text being written.</param>
    /// <param name="conditions">The conditions.</param>
    /// <param name="depth">The depth.</param>
    private static void AppendConditions(StringBuilder sb, IEnumerable<Condition> conditions, int depth)
    {
        var indent = string.Concat(Enumerable.Repeat(Step, depth));
        List<string> lines = [];
        foreach (var condition in conditions)
        {
            lines.Add($"{indent}when {condition.Property?.Name}{Scalar(condition.Binding)} = {Scalar(condition.Value)}{SourceLabel}{condition.SourceName}{Break}");
        }

        lines.Sort(StringComparer.Ordinal);
        foreach (var line in lines)
        {
            _ = sb.Append(line);
        }
    }

    /// <summary>Writes setters in sorted order.</summary>
    /// <param name="sb">The text being written.</param>
    /// <param name="setters">The setters.</param>
    /// <param name="depth">The depth.</param>
    private static void AppendSetters(StringBuilder sb, IEnumerable setters, int depth)
    {
        foreach (var line in Sorted(setters, depth))
        {
            _ = sb.Append(line);
        }
    }

    /// <summary>Writes a setter.</summary>
    /// <param name="sb">The text being written.</param>
    /// <param name="setter">The setter.</param>
    /// <param name="depth">The depth.</param>
    private static void WriteSetter(StringBuilder sb, Setter setter, int depth)
    {
        var indent = string.Concat(Enumerable.Repeat(Step, depth));
        _ = sb.Append(CultureInfo.InvariantCulture, $"{indent}setter {setter.Property?.OwnerType.Name}.{setter.Property?.Name} target={setter.TargetName} = {Break}");
        if (setter.Value is Style or FrameworkTemplate)
        {
            Write(sb, setter.Value, depth + 1);
        }
        else
        {
            _ = sb.Append(indent).Append(Step).Append(Scalar(setter.Value)).Append(Break);
        }
    }

    /// <summary>Describes a value on one line.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The description.</returns>
    private static string Scalar(object? value) => value switch
    {
        null => "null",
        SolidColorBrush solid => $"solid {solid.Color}",
        LinearGradientBrush linear => DescribeGradient(linear),
        DynamicResourceExtension dynamic => $"dynamic {DescribeKey(dynamic.ResourceKey!)}",
        TemplateBindingExtension binding => $"templatebinding {binding.Property?.Name}",
        Binding binding => DescribeBinding(binding),
        ResourceKey key => $"key {DescribeKey(key)}",
        MarkupExtension extension => $"markup {Provided(extension)}",
        VisualStateGroup group => DescribeGroup(group),
        Geometry geometry => $"geometry {geometry.ToString(CultureInfo.InvariantCulture)}",
        Freezable freezable => freezable.GetType().Name,
        Type type => $"typeof {type.Name}",
        double number => number.ToString("R", CultureInfo.InvariantCulture),
        _ => value.ToString() ?? Elided,
    };

    /// <summary>Gets whether a value places an element in the first row or column of its grid, which every element is in without a value.</summary>
    /// <param name="property">The property.</param>
    /// <param name="value">The value.</param>
    /// <returns>True for a row or column of zero.</returns>
    private static bool IsDefaultCell(DependencyProperty property, object? value) =>
        property.OwnerType == typeof(Grid) && property.Name is "Row" or "Column" && value is 0;

    /// <summary>Gets whether a factory name was made up for an element that the XAML did not name.</summary>
    /// <param name="name">The name.</param>
    /// <returns>True for the identifiers the framework gives to unnamed elements.</returns>
    private static bool GeneratedName(string? name) => name?.StartsWith(GeneratedPrefix, StringComparison.Ordinal) == true;

    /// <summary>Describes a gradient brush by its points and stops.</summary>
    /// <param name="linear">The brush.</param>
    /// <returns>The description.</returns>
    private static string DescribeGradient(LinearGradientBrush linear)
    {
        var sb = new StringBuilder();
        _ = sb.Append(CultureInfo.InvariantCulture, $"linear {linear.StartPoint}-{linear.EndPoint} ");
        foreach (var stop in linear.GradientStops)
        {
            _ = sb.Append(CultureInfo.InvariantCulture, $"{stop.Color}@{stop.Offset.ToString("R", CultureInfo.InvariantCulture)};");
        }

        return sb.ToString();
    }

    /// <summary>Describes a binding by its path and source.</summary>
    /// <param name="binding">The binding.</param>
    /// <returns>The description.</returns>
    private static string DescribeBinding(Binding binding)
    {
        var relative = binding.RelativeSource;
        var path = binding.Path?.Path;
        if (path == SingleParameter && binding.Path!.PathParameters is [DependencyProperty property])
        {
            path = property.Name;
        }

        return $"binding path={path} element={binding.ElementName} relative={relative?.Mode} ancestor={relative?.AncestorType?.Name} source={binding.Source?.GetType().Name}";
    }

    /// <summary>Describes a visual state group by the names of its states and the number of their animations.</summary>
    /// <param name="group">The group.</param>
    /// <returns>The description.</returns>
    private static string DescribeGroup(VisualStateGroup group)
    {
        var sb = new StringBuilder();
        _ = sb.Append(CultureInfo.InvariantCulture, $"group {group.Name}[");
        foreach (VisualState state in group.States)
        {
            _ = sb.Append(CultureInfo.InvariantCulture, $"{state.Name}/{state.Storyboard?.Children.Count ?? 0},");
        }

        return sb.Append(']').ToString();
    }

    /// <summary>Describes the object a markup extension creates for an instance of a template.</summary>
    /// <param name="extension">The extension.</param>
    /// <returns>The description.</returns>
    private static string Provided(MarkupExtension extension)
    {
        var provided = extension.ProvideValue(null!);
        if (provided is MarkupExtension)
        {
            return provided.GetType().Name;
        }

        if (provided is not IEnumerable groups || provided is string)
        {
            return Scalar(provided);
        }

        var sb = new StringBuilder();
        foreach (var item in groups)
        {
            _ = sb.Append(Scalar(item)).Append(';');
        }

        return sb.ToString();
    }
}
