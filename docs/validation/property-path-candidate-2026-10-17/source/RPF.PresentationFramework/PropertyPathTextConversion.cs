// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Conversion semantics adapted from MIT-licensed .NET Foundation WPF source.
// The .NET Foundation licenses its contributions under the MIT license.
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Windows.Markup;

#nullable disable
namespace System.Windows;

/// <summary>Performs bounded static text normalization without source traversal or binding evaluation.</summary>
internal static partial class PropertyPathTextConversion
{
    /// <summary>Resolves static accessors and typed indexer values before committing normalized text.</summary>
    /// <param name="path">The structurally validated input path.</param>
    /// <param name="context">The optional type resolution context.</param>
    /// <returns>The original or normalized path.</returns>
    internal static PropertyPath Normalize(PropertyPath path, ITypeDescriptorContext context)
    {
        var parts = ReadParts(path.Path.Trim());

        // Early binding runs right to left. Allocate parameters later in path order.
        for (var i = parts.Count - 1; i >= 0; i--)
        {
            ResolvePart(parts[i], context);
        }

        var parameters = new List<object>();
        var normalized = new StringBuilder();
        foreach (var part in parts)
        {
            AppendPart(normalized, parameters, part);
        }

        return parameters.Count == 0 ? path : PropertyPath.CreateNormalized(normalized.ToString(), parameters.ToArray());
    }

    /// <summary>Resolves one property's accessor or one indexer's arguments.</summary>
    /// <param name="part">The parsed path part.</param>
    /// <param name="context">The optional resolution context.</param>
    private static void ResolvePart(Part part, ITypeDescriptorContext context)
    {
        if (part.IsIndexer)
        {
            foreach (var argument in part.Arguments)
            {
                ResolveArgument(argument, context);
            }

            return;
        }

        if (part.Text.Length <= 1 || part.Text[0] != '(' || part.Text[^1] != ')')
        {
            return;
        }

        var name = part.Text[1..^1];
        if (int.TryParse(name, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index))
        {
            ValidateMissingReference(index, context);
            return;
        }

        ResolveProperty(part, name, context);
    }

    /// <summary>Resolves an owner-qualified property name.</summary>
    /// <param name="part">The part receiving the accessor.</param>
    /// <param name="name">The parenthesized name without its delimiters.</param>
    /// <param name="context">The optional resolution context.</param>
    private static void ResolveProperty(Part part, string name, ITypeDescriptorContext context)
    {
        var dot = name.LastIndexOf('.');
        if (dot < 0)
        {
            return;
        }

        var ownerName = name[..dot].Trim();
        var propertyName = name[(dot + 1)..].Trim();
        var owner = ResolveType(ownerName, context);
        if (owner is null)
        {
            if (context is not null)
            {
                throw new InvalidOperationException($"Property path is not valid. Cannot resolve type name '{ownerName}'.");
            }

            return;
        }

        part.Accessor = FindAccessor(owner, propertyName);
        if (part.Accessor is not null || context is null)
        {
            return;
        }

        throw new InvalidOperationException($"Property path is not valid. '{owner.Name}' does not have a public property named '{propertyName}'.");
    }

    /// <summary>Rejects an unresolved numeric reference when a context requires resolution.</summary>
    /// <param name="index">The referenced parameter index.</param>
    /// <param name="context">The optional resolution context.</param>
    private static void ValidateMissingReference(int index, ITypeDescriptorContext context)
    {
        if (context is null)
        {
            return;
        }

        throw new InvalidOperationException($"Index {index} is out of range of the PathParameters list, which has length 0.");
    }

    /// <summary>Appends a part and allocates its resolved parameter values in path order.</summary>
    /// <param name="builder">The normalized text builder.</param>
    /// <param name="parameters">The ordered resolved parameters.</param>
    /// <param name="part">The part to append.</param>
    private static void AppendPart(StringBuilder builder, List<object> parameters, Part part)
    {
        _ = builder.Append(part.Separator);
        if (part.IsIndexer)
        {
            AppendIndexer(builder, parameters, part.Arguments);
            return;
        }

        if (part.Accessor is null)
        {
            _ = builder.Append(part.Text);
            return;
        }

        AppendReference(builder, parameters, part.Accessor);
    }

    /// <summary>Appends an indexer with its resolved or textual arguments.</summary>
    /// <param name="builder">The normalized text builder.</param>
    /// <param name="parameters">The ordered resolved parameters.</param>
    /// <param name="arguments">The parsed arguments.</param>
    private static void AppendIndexer(StringBuilder builder, List<object> parameters, List<Argument> arguments)
    {
        _ = builder.Append('[');
        for (var i = 0; i < arguments.Count; i++)
        {
            if (i > 0)
            {
                _ = builder.Append(',');
            }

            var argument = arguments[i];
            if (argument.TypedValue is null)
            {
                _ = builder.Append(argument.Text);
            }
            else
            {
                AppendReference(builder, parameters, argument.TypedValue);
            }
        }

        _ = builder.Append(']');
    }

    /// <summary>Appends a numeric reference and stores its parameter.</summary>
    /// <param name="builder">The normalized text builder.</param>
    /// <param name="parameters">The ordered resolved parameters.</param>
    /// <param name="value">The resolved parameter value.</param>
    private static void AppendReference(StringBuilder builder, List<object> parameters, object value)
    {
        _ = builder.Append('(').Append(parameters.Count.ToString(CultureInfo.InvariantCulture)).Append(')');
        parameters.Add(value);
    }

    /// <summary>Resolves a type through context services or bounded default namespaces.</summary>
    /// <param name="name">The type name.</param>
    /// <param name="context">The optional resolution context.</param>
    /// <returns>The resolved type, or null.</returns>
    private static Type ResolveType(string name, ITypeDescriptorContext context)
    {
        if (context?.GetService(typeof(IXamlTypeResolver)) is IXamlTypeResolver resolver)
        {
            return resolver.Resolve(name);
        }

        if (context is IValueSerializerContext serializerContext && ValueSerializer.GetSerializerFor(typeof(Type), serializerContext) is { } serializer)
        {
            return serializer.ConvertFromString(name, serializerContext) as Type;
        }

        // Bounded default WPF namespaces; arbitrary CLR namespaces require context services.
        var assembly = typeof(PropertyPath).Assembly;
        return assembly.GetType($"System.Windows.{name}") ?? assembly.GetType($"System.Windows.Controls.{name}") ??
            typeof(DependencyObject).Assembly.GetType($"System.Windows.{name}");
    }

    /// <summary>Finds a public dependency property identity or reflection property.</summary>
    /// <param name="owner">The property owner type.</param>
    /// <param name="name">The property name.</param>
    /// <returns>The resolved accessor, or null.</returns>
    private static object FindAccessor(Type owner, string name)
    {
        if (owner.GetField($"{name}Property", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null) is DependencyProperty property)
        {
            return property;
        }

        try
        {
            return owner.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy);
        }
        catch (AmbiguousMatchException)
        {
            return FindDeclaredAccessor(owner, name);
        }
    }

    /// <summary>Finds the nearest declared instance property after ambiguous inherited lookup.</summary>
    /// <param name="owner">The first owner type to inspect.</param>
    /// <param name="name">The property name.</param>
    /// <returns>The resolved property, or null.</returns>
    private static PropertyInfo FindDeclaredAccessor(Type owner, string name)
    {
        for (var current = owner; current is not null; current = current.BaseType)
        {
            var candidate = current.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            if (candidate is not null)
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Resolves a typed indexer argument while retaining unresolved context-free text.</summary>
    /// <param name="argument">The parsed argument.</param>
    /// <param name="context">The optional resolution context.</param>
    private static void ResolveArgument(Argument argument, ITypeDescriptorContext context)
    {
        if (string.IsNullOrEmpty(argument.Prefix))
        {
            return;
        }

        if (argument.Text.Length == 0)
        {
            ResolveEmptyArgument(argument, context);
            return;
        }

        var type = ResolveType(argument.Prefix, context);
        if (type is null)
        {
            argument.Text = $"({argument.Prefix}){argument.Text}";
            return;
        }

        ResolveTypedArgument(argument, type, context);
    }

    /// <summary>Resolves a numeric reference or retains a prefix without a value.</summary>
    /// <param name="argument">The empty argument.</param>
    /// <param name="context">The optional resolution context.</param>
    private static void ResolveEmptyArgument(Argument argument, ITypeDescriptorContext context)
    {
        if (int.TryParse(argument.Prefix.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var index))
        {
            ValidateMissingReference(index, context);
            return;
        }

        argument.Text = $"({argument.Prefix})";
    }

    /// <summary>Converts a typed value and handles bounded unresolved conversion behavior.</summary>
    /// <param name="argument">The parsed argument.</param>
    /// <param name="type">The resolved value type.</param>
    /// <param name="context">The optional resolution context.</param>
    private static void ResolveTypedArgument(Argument argument, Type type, ITypeDescriptorContext context)
    {
        var text = argument.Text.Trim();
        if (type == typeof(string))
        {
            argument.TypedValue = text;
            return;
        }

        argument.TypedValue = ConvertArgumentValue(type, text, context);
        if (argument.TypedValue is null && type.IsAssignableFrom(typeof(string)))
        {
            argument.TypedValue = text;
        }

        if (argument.TypedValue is not null)
        {
            return;
        }

        if (context is not null)
        {
            throw new InvalidOperationException($"Path indexer parameter has value that cannot be resolved to specified type: '{argument.Prefix}'");
        }

        argument.Text = null;
    }

    /// <summary>Converts an indexer value using invariant culture.</summary>
    /// <param name="type">The resolved value type.</param>
    /// <param name="text">The trimmed argument text.</param>
    /// <param name="context">The optional resolution context.</param>
    /// <returns>The converted value, or null for an allowed unresolved value.</returns>
    private static object ConvertArgumentValue(Type type, string text, ITypeDescriptorContext context)
    {
        var converter = TypeDescriptor.GetConverter(type);
        if (!converter.CanConvertFrom(typeof(string)))
        {
            return null;
        }

        try
        {
            return converter.ConvertFromString(null, CultureInfo.InvariantCulture, text);
        }
        catch (Exception error) when (context is null && IsNonCritical(error))
        {
            // Context-free early binding permits conversion failure to remain unresolved.
            return null;
        }
    }

    /// <summary>Identifies conversion failures that context-free early binding may leave unresolved.</summary>
    /// <param name="error">The conversion error.</param>
    /// <returns>Whether the error is not application-critical.</returns>
    private static bool IsNonCritical(Exception error) =>
        error is not (OutOfMemoryException or StackOverflowException or System.Threading.ThreadAbortException or System.Security.SecurityException);
}
