// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/MarkupExtensionParser.cs,
// BamlWriter.cs (WriteProperty) and XamlTypeMapper.cs (GetClrInfo, GetTargetTypeAndMember, GetTypeFromBaseString).
using System.Collections;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Markup;
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>
/// Compiles the text of a markup extension that is the changed value of a property, as WPF's <c>BamlWriter</c> does: a value that
/// names one of the optimized extensions with a single argument becomes one node, and any other extension becomes the nodes of a
/// complex property that holds the element of the extension, its constructor arguments and its properties. The text is checked as WPF
/// checks it, so that a value that WPF refuses is refused here.
/// </summary>
internal sealed class BamlMarkupExtensionCompiler
{
    /// <summary>The suffix that the name of a markup extension may leave out.</summary>
    private const string ExtensionSuffix = "Extension";

    /// <summary>The suffix of the name of the field that holds a dependency property.</summary>
    private const string DependencyPropertySuffix = "Property";

    /// <summary>The text that WPF appends to the message of an exception of the type mapper.</summary>
    private const string MapperMessageSuffix = "  ";

    /// <summary>The number of tokens that a value takes with the delimiter that follows it.</summary>
    private const int TokensPerValue = 2;

    /// <summary>The number of tokens of a named value with the comma that follows it: a name, an equal sign, a value and a comma.</summary>
    private const int TokensPerProperty = 4;

    /// <summary>The number of tokens of a named value without the comma: a name, an equal sign and a value.</summary>
    private const int TokensOfPropertyWithoutComma = 3;

    /// <summary>The tree whose namespace declarations resolve the names of the value.</summary>
    private readonly BamlTree _tree;

    /// <summary>Finds the type converters of the values of properties that have no binary form.</summary>
    private readonly BamlConverterResolver _converters;

    /// <summary>Splits the arguments of an extension into tokens.</summary>
    private readonly BamlMarkupExtensionScanner _scanner = new();

    /// <summary>The properties and attached property accessors that were looked up, by type and name; a name that is not found is kept as null.</summary>
    private readonly Dictionary<(Type Owner, string Name), MemberInfo> _members = [];

    /// <summary>The types and writability of the properties that values were compiled for, by the owner type and the name.</summary>
    private readonly Dictionary<(Type Owner, string Name), (Type PropertyType, bool CanWrite)> _propertyTypes = [];

    /// <summary>Initializes a new instance of the <see cref="BamlMarkupExtensionCompiler"/> class.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="converters">Finds the type converters of the values of properties that have no binary form.</param>
    internal BamlMarkupExtensionCompiler(BamlTree tree, BamlConverterResolver converters)
    {
        _tree = tree;
        _converters = converters;
    }

    /// <summary>Gets the type of the record that starts a property that holds an element.</summary>
    /// <param name="propertyType">The type of the property.</param>
    /// <param name="canWrite">Whether the property can be set.</param>
    /// <returns>The type of the record.</returns>
    internal static BamlRecordType GetPropertyStartRecordType(Type propertyType, bool canWrite)
    {
        if (propertyType.IsArray)
        {
            return BamlRecordType.PropertyArrayStart;
        }

        if (typeof(IDictionary).IsAssignableFrom(propertyType))
        {
            return BamlRecordType.PropertyIDictionaryStart;
        }

        var isList = typeof(IList).IsAssignableFrom(propertyType)
            || typeof(IAddChildInternal).IsAssignableFrom(propertyType)
            || (typeof(IEnumerable).IsAssignableFrom(propertyType) && !canWrite);
        return isList ? BamlRecordType.PropertyIListStart : BamlRecordType.PropertyComplexStart;
    }

    /// <summary>Compiles the value of a property, which starts with a single brace.</summary>
    /// <param name="value">The value.</param>
    /// <param name="assemblyName">The full name of the assembly that defines the owner type of the property.</param>
    /// <param name="ownerTypeFullName">The full name of the owner type of the property.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="nodes">Receives the nodes.</param>
    /// <param name="isSimple">Receives whether the value is one of the optimized forms, which are written at once, in place of the complex property that WPF buffers until the next element.</param>
    /// <returns>Whether the value is a markup extension; false for the escape <c>{}</c>.</returns>
    /// <exception cref="XamlParseException">The text is not a valid markup extension.</exception>
    internal bool TryCompile(
        string value,
        string assemblyName,
        string ownerTypeFullName,
        string propertyName,
        List<BamlExtensionNode> nodes,
        out bool isSimple)
    {
        isSimple = false;
        var ownerType = BamlCustomPropertyWriter.FindOwnerType(assemblyName, ownerTypeFullName);
        if (ownerType is null && assemblyName.Length != 0 && !BamlNamespaceContext.CanLoadAssembly(assemblyName))
        {
            // WPF's writer loads the assembly of the owner type of every property it writes before it looks at the value.
            throw new ArgumentException($"'{assemblyName}' assembly cannot be loaded from current working directory or from the GAC.");
        }

        var (propertyType, canWrite) = GetPropertyType(ownerType, propertyName);
        Owner owner = new(ownerType, assemblyName, ownerTypeFullName);
        var data = IsMarkupExtensionAttribute(owner, propertyName, ref value, new(null, propertyType, canWrite));
        if (data is null)
        {
            return false;
        }

        if (!data.IsSimple)
        {
            CompileAttribute(nodes, data);
            return true;
        }

        isSimple = true;
        nodes.Add(CreateSimpleNode(assemblyName, ownerTypeFullName, propertyName, data));
        return true;
    }

    /// <summary>Finds which optimized extension a type is, and the property that its single argument sets.</summary>
    /// <param name="extensionType">The type of the extension.</param>
    /// <param name="propertyName">Receives the name of the property.</param>
    /// <returns>The extension, or <see cref="BamlExtensionKind.None"/>.</returns>
    private static BamlExtensionKind GetKnownExtension(Type extensionType, out string propertyName)
    {
        if (extensionType == typeof(TypeExtension))
        {
            propertyName = nameof(TypeExtension.TypeName);
            return BamlExtensionKind.Type;
        }

        if (extensionType == typeof(StaticExtension))
        {
            propertyName = nameof(StaticExtension.Member);
            return BamlExtensionKind.Static;
        }

        if (extensionType == typeof(TemplateBindingExtension))
        {
            propertyName = nameof(TemplateBindingExtension.Property);
            return BamlExtensionKind.TemplateBinding;
        }

        if (extensionType == typeof(DynamicResourceExtension))
        {
            propertyName = nameof(DynamicResourceExtension.ResourceKey);
            return BamlExtensionKind.DynamicResource;
        }

        if (extensionType == typeof(StaticResourceExtension))
        {
            propertyName = nameof(StaticResourceExtension.ResourceKey);
            return BamlExtensionKind.StaticResource;
        }

        propertyName = string.Empty;
        return BamlExtensionKind.None;
    }

    /// <summary>Determines whether a text may be a markup extension, which is cheaper than parsing it.</summary>
    /// <param name="value">The text.</param>
    /// <returns>Whether it starts with a brace that does not begin the escape <c>{}</c>.</returns>
    private static bool LooksLikeAMarkupExtension(string value) => value.Length >= 2 && value[0] == '{' && value[1] != '}';

    /// <summary>Creates the exception for a type that WPF's type mapper cannot find.</summary>
    /// <param name="message">The message.</param>
    /// <returns>The exception.</returns>
    private static XamlParseException CreateMapperException(string message) => new(message + MapperMessageSuffix);

    /// <summary>Checks that the tokens at an index are a name, an equal sign and a value.</summary>
    /// <param name="tokens">The tokens of the arguments.</param>
    /// <param name="index">The index of the name.</param>
    /// <param name="data">The data of the extension.</param>
    /// <exception cref="XamlParseException">The tokens do not have that form.</exception>
    private static void ValidateNameValue(List<BamlExtensionToken> tokens, int index, ExtensionData data)
    {
        var isValid = index <= tokens.Count - TokensOfPropertyWithoutComma
            && !tokens[index].IsDelimiter
            && tokens[index + 1].IsDelimiter
            && tokens[index + 1].Delimiter == '='
            && !tokens[index + TokensPerValue].IsDelimiter;
        if (!isValid)
        {
            throw BamlMarkupExtensionScanner.CreateParseException(
                $"Name/value pairs in markup extensions must have the format 'Name = Value' with each pair separated by a comma. '{data.Args}' does not follow this format.");
        }
    }

    /// <summary>Gets the description of a member of an extension, as the type of its value.</summary>
    /// <param name="member">The property or the attached property accessor.</param>
    /// <returns>The description.</returns>
    private static Member CreateMember(MemberInfo member)
    {
        if (member is PropertyInfo property)
        {
            return new(member, property.PropertyType, property.CanWrite);
        }

        if (member is MethodInfo method)
        {
            var parameters = method.GetParameters();
            return parameters.Length == 1 ? new(member, method.ReturnType, false) : new(member, parameters[1].ParameterType, true);
        }

        return new(null, typeof(object), false);
    }

    /// <summary>Splits a name at its prefix.</summary>
    /// <param name="name">The name, such as "x:Type".</param>
    /// <param name="prefix">Receives the prefix, or an empty string.</param>
    /// <returns>The name without the prefix.</returns>
    private static string SplitPrefix(string name, out string prefix)
    {
        var colon = name.IndexOf(':', StringComparison.Ordinal);
        prefix = colon < 0 ? string.Empty : name[..colon];
        return colon < 0 ? name : name[(colon + 1)..];
    }

    /// <summary>Creates the exception for a name or a type that cannot be a markup extension.</summary>
    /// <param name="value">The value of the property.</param>
    /// <param name="name">The name of the type.</param>
    /// <param name="xmlNamespace">The namespace of the type.</param>
    /// <returns>The exception.</returns>
    private static XamlParseException CreateNotMarkupExtension(string value, string name, string xmlNamespace) =>
        BamlMarkupExtensionScanner.CreateParseException(
            $"'{value}' is not a valid markup extension expression. Cannot resolve '{name}' in namespace '{xmlNamespace}'. '{name}' must be subclass of MarkupExtension.");

    /// <summary>Finds the namespace that a prefix declares.</summary>
    /// <param name="prefix">The prefix, which is empty for the default namespace.</param>
    /// <returns>The namespace, or null when the prefix is not declared.</returns>
    private string LookupNamespace(string prefix) => _tree.Namespaces.TryGetNamespace(prefix, out var xmlNamespace) ? xmlNamespace : null;

    /// <summary>Parses a value as the data of a markup extension.</summary>
    /// <param name="declaring">The type that declares the property that is set.</param>
    /// <param name="propertyName">The name of the property; null for a nested optimized extension and empty for a constructor argument.</param>
    /// <param name="value">The value, in which the escape <c>{}</c> is removed.</param>
    /// <param name="member">The property that is set.</param>
    /// <returns>The data, or null when the value is not a markup extension.</returns>
    private ExtensionData IsMarkupExtensionAttribute(Owner declaring, string propertyName, ref string value, Member member) =>
        _scanner.TryGetTypeAndArgs(ref value, out var typeName, out var args)
            ? FillAttributeData(declaring, propertyName, typeName, args, value, member)
            : null;

    /// <summary>Fills the data of an extension with its type and the text of its arguments.</summary>
    /// <param name="declaring">The type that declares the property that is set.</param>
    /// <param name="propertyName">The name of the property, as <see cref="IsMarkupExtensionAttribute"/> takes it.</param>
    /// <param name="typeName">The name of the extension with its prefix.</param>
    /// <param name="args">The text that follows the name.</param>
    /// <param name="value">The whole value, for the message of an error.</param>
    /// <param name="member">The property that is set.</param>
    /// <returns>The data.</returns>
    private ExtensionData FillAttributeData(Owner declaring, string propertyName, string typeName, string args, string value, Member member)
    {
        ExtensionData data = new() { Declaring = declaring, Member = member };
        var resolved = GetExtensionType(typeName, value, data);

        // An empty property name is the argument of a constructor, which is not optimized.
        if (resolved && propertyName?.Length != 0)
        {
            if (propertyName is null)
            {
                // A nested extension is optimized only when it is a type or a static extension.
                if (data.TargetType == typeof(TypeExtension))
                {
                    data.IsSimple = IsSimpleExtensionArgs(nameof(TypeExtension.TypeName), ref args, data.TargetType);
                    data.Kind = BamlExtensionKind.Type;
                }
                else if (data.TargetType == typeof(StaticExtension))
                {
                    data.IsSimple = IsSimpleExtensionArgs(nameof(StaticExtension.Member), ref args, data.TargetType);
                    data.Kind = BamlExtensionKind.Static;
                }

                data.IsValueNested = data.IsSimple;
                data.IsValueType = data.IsSimple && data.Kind == BamlExtensionKind.Type;
            }
            else
            {
                propertyName = propertyName.Trim();
                data.IsSimple = IsSimpleExtension(data.TargetType, out var kind, out var nested, out var nestedType, ref args);
                data.Kind = kind;
                data.IsValueNested = nested;
                data.IsValueType = nestedType;
            }
        }

        data.Args = args;
        data.PropertyName = propertyName;
        return data;
    }

    /// <summary>Finds the type of an extension.</summary>
    /// <param name="typeName">The name of the extension with its prefix.</param>
    /// <param name="value">The whole value, for the message of an error.</param>
    /// <param name="data">The data, which receives the type and the namespace.</param>
    /// <returns>Whether the type was found; when it was not, the data is that of an unknown extension.</returns>
    /// <exception cref="XamlParseException">The type is not a markup extension.</exception>
    private bool GetExtensionType(string typeName, string value, ExtensionData data)
    {
        var localName = SplitPrefix(typeName, out var prefix);
        var xmlNamespace = LookupNamespace(prefix);
        data.TargetNamespaceUri = xmlNamespace;
        var resolved = TryGetElementType(localName, xmlNamespace, out var assemblyName, out var typeFullName, out var type);
        if (!resolved)
        {
            // WPF's writer cannot yet resolve the types of the application, so that it records an unknown element.
            data.IsUnknown = true;
            data.TargetFullName = typeName;
            data.TargetType = typeof(object);
            return false;
        }

        if (!typeof(MarkupExtension).IsAssignableFrom(type))
        {
            throw CreateNotMarkupExtension(value, localName, xmlNamespace);
        }

        data.TargetAssemblyName = assemblyName;
        data.TargetFullName = typeFullName;
        data.TargetType = type;
        return true;
    }

    /// <summary>Finds a type by its name, or by its name with the suffix Extension.</summary>
    /// <param name="localName">The name without prefix.</param>
    /// <param name="xmlNamespace">The namespace.</param>
    /// <param name="assemblyName">Receives the full name of the assembly.</param>
    /// <param name="typeFullName">Receives the full name of the type.</param>
    /// <param name="type">Receives the type.</param>
    /// <returns>Whether the type was found.</returns>
    private bool TryGetElementType(string localName, string xmlNamespace, out string assemblyName, out string typeFullName, out Type type)
    {
        assemblyName = null;
        typeFullName = null;
        type = null;
        return xmlNamespace is not null
            && (_tree.Namespaces.TryResolveTypeInNamespace(xmlNamespace, localName, out assemblyName, out typeFullName, out type)
                || _tree.Namespaces.TryResolveTypeInNamespace(xmlNamespace, localName + ExtensionSuffix, out assemblyName, out typeFullName, out type));
    }

    /// <summary>Determines whether the arguments of an extension are the single value of one of the optimized extensions.</summary>
    /// <param name="extensionType">The type of the extension.</param>
    /// <param name="kind">Receives the optimized extension.</param>
    /// <param name="isValueNested">Receives whether the value is itself a type or a static extension.</param>
    /// <param name="isValueType">Receives whether the nested value is a type extension.</param>
    /// <param name="args">The arguments, which become the single value.</param>
    /// <returns>Whether the extension is optimized.</returns>
    private bool IsSimpleExtension(
        Type extensionType,
        out BamlExtensionKind kind,
        out bool isValueNested,
        out bool isValueType,
        ref string args)
    {
        kind = BamlExtensionKind.None;
        isValueNested = false;
        isValueType = false;
        var known = GetKnownExtension(extensionType, out var propertyName);
        var isSimple = known != BamlExtensionKind.None && IsSimpleExtensionArgs(propertyName, ref args, extensionType);
        if (isSimple && known is BamlExtensionKind.DynamicResource or BamlExtensionKind.StaticResource && LooksLikeAMarkupExtension(args))
        {
            // The value may itself be a simple type or static extension; null as the name of the property asks for that.
            var nested = IsMarkupExtensionAttribute(new(extensionType, null, null), null, ref args, default);
            isValueType = nested.Kind == BamlExtensionKind.Type;
            isSimple = isValueType || nested.Kind == BamlExtensionKind.Static;
            isValueNested = isSimple;
            if (isSimple)
            {
                args = nested.Args;
            }
            else
            {
                // The closing brace was consumed with the argument and is restored for the normal processing.
                args += "}";
            }
        }

        if (isSimple)
        {
            kind = known;
        }

        return isSimple;
    }

    /// <summary>Determines whether the arguments of an extension are a single value, with or without the name of its property.</summary>
    /// <param name="propertyName">The name of the property that the value sets.</param>
    /// <param name="args">The arguments, which become the value.</param>
    /// <param name="targetType">The type of the extension.</param>
    /// <returns>Whether the arguments are a single value.</returns>
    private bool IsSimpleExtensionArgs(string propertyName, ref string args, Type targetType)
    {
        var tokens = _scanner.Tokenize(args, targetType);
        if (tokens is null)
        {
            return false;
        }

        if (tokens.Count == 1 && !tokens[0].IsDelimiter)
        {
            args = tokens[0].Text;
            return true;
        }

        if (tokens.Count == 3 && tokens[0].Text == propertyName && !tokens[2].IsDelimiter)
        {
            args = tokens[2].Text;
            return true;
        }

        return false;
    }

    /// <summary>Compiles an extension that is not optimized, as a complex property that holds its element.</summary>
    /// <param name="nodes">Receives the nodes.</param>
    /// <param name="data">The data of the extension.</param>
    private void CompileAttribute(List<BamlExtensionNode> nodes, ExtensionData data)
    {
        // WPF reads the assembly and the name of the owner type first, which fails when the type was not found in its assembly.
        var declaringAssemblyName = data.Declaring.Type.Assembly.FullName;
        var declaringTypeFullName = data.Declaring.Type.FullName;
        var startType = GetPropertyStartRecordType(data.Member.PropertyType, data.Member.CanWrite);
        nodes.Add(BamlExtensionNode.CreatePropertyStart(startType, declaringAssemblyName, declaringTypeFullName, data.PropertyName));
        CompileAttributeCore(nodes, data);
        nodes.Add(BamlExtensionNode.CreatePropertyEnd(startType));
    }

    /// <summary>Compiles the element of an extension with its constructor arguments and its properties.</summary>
    /// <param name="nodes">Receives the nodes.</param>
    /// <param name="data">The data of the extension.</param>
    private void CompileAttributeCore(List<BamlExtensionNode> nodes, ExtensionData data)
    {
        // The arguments of an extension that cannot be resolved are not read: its constructors and bracket characters are not known.
        var tokens = data.IsUnknown ? null : _scanner.Tokenize(data.Args, data.TargetType);
        nodes.Add(data.IsUnknown
            ? BamlExtensionNode.Create(BamlExtensionNodeKind.Unknown)
            : BamlExtensionNode.CreateElementStart(data.TargetAssemblyName, data.TargetFullName));

        // Without arguments, or when the second token is a comma, the first values are arguments of the constructor.
        var index = 0;
        if (tokens is not null && (tokens.Count == 1 || (tokens.Count > 1 && tokens[1].IsDelimiter && tokens[1].Delimiter == ',')))
        {
            WriteConstructorParams(nodes, tokens, data, ref index);
        }

        WriteProperties(nodes, tokens, index, data);
        nodes.Add(BamlExtensionNode.Create(data.IsUnknown ? BamlExtensionNodeKind.Unknown : BamlExtensionNodeKind.ElementEnd));
    }

    /// <summary>Compiles the arguments of the constructor, until the first named value.</summary>
    /// <param name="nodes">Receives the nodes.</param>
    /// <param name="tokens">The tokens of the arguments.</param>
    /// <param name="data">The data of the extension.</param>
    /// <param name="index">The index of the token to start at, which receives the index of the first named value.</param>
    /// <exception cref="XamlParseException">A constructor argument is not a value.</exception>
    private void WriteConstructorParams(List<BamlExtensionNode> nodes, List<BamlExtensionToken> tokens, ExtensionData data, ref int index)
    {
        if (index >= tokens.Count)
        {
            return;
        }

        nodes.Add(BamlExtensionNode.Create(BamlExtensionNodeKind.ConstructorStart));
        for (; index < tokens.Count; index += TokensPerValue)
        {
            if (tokens[index].IsDelimiter)
            {
                throw BamlMarkupExtensionScanner.CreateParseException(
                    $"Format is not valid for markup extension that specifies constructor arguments in '{data.Args}'.");
            }

            // The first named value ends the constructor arguments.
            if (tokens.Count > index + 1 && tokens[index + 1].IsDelimiter && tokens[index + 1].Delimiter == '=')
            {
                break;
            }

            // A nested markup extension is compiled in place; any other value is the text of the argument.
            var value = tokens[index].Text;
            var nested = IsMarkupExtensionAttribute(data.Declaring, string.Empty, ref value, default);
            if (nested is null)
            {
                nodes.Add(BamlExtensionNode.CreateText(BamlMarkupExtensionScanner.RemoveEscapes(value)));
            }
            else
            {
                CompileAttributeCore(nodes, nested);
            }
        }

        nodes.Add(BamlExtensionNode.Create(BamlExtensionNodeKind.ConstructorEnd));
    }

    /// <summary>Compiles the named values of an extension as properties.</summary>
    /// <param name="nodes">Receives the nodes.</param>
    /// <param name="tokens">The tokens of the arguments.</param>
    /// <param name="start">The index of the first token of a named value.</param>
    /// <param name="data">The data of the extension.</param>
    /// <exception cref="XamlParseException">A value is not named, a name is repeated, or a name is not a property of the extension.</exception>
    private void WriteProperties(List<BamlExtensionNode> nodes, List<BamlExtensionToken> tokens, int start, ExtensionData data)
    {
        if (tokens is null || start >= tokens.Count)
        {
            return;
        }

        List<string> names = [with((tokens.Count / TokensPerProperty) + 1)];
        for (var k = start; k < tokens.Count; k += TokensPerProperty)
        {
            ValidateNameValue(tokens, k, data);
            var propertyName = tokens[k].Text.Trim();
            if (names.Contains(propertyName))
            {
                throw BamlMarkupExtensionScanner.CreateParseException(
                    $"'{propertyName}' property is already set on this markup extension and cannot be duplicated.");
            }

            names.Add(propertyName);
            WriteProperty(nodes, propertyName, tokens[k + TokensPerValue].Text, data);
        }
    }

    /// <summary>Compiles one named value of an extension.</summary>
    /// <param name="nodes">Receives the nodes.</param>
    /// <param name="propertyName">The name of the property, with its prefix.</param>
    /// <param name="text">The value as written.</param>
    /// <param name="data">The data of the extension.</param>
    private void WriteProperty(List<BamlExtensionNode> nodes, string propertyName, string text, ExtensionData data)
    {
        var localName = SplitPrefix(propertyName, out var prefix);
        var attributeNamespace = ResolveAttributeNamespace(prefix, localName, data.TargetNamespaceUri);
        var member = GetClrMember(data.TargetType, attributeNamespace, localName, out _);

        // A nested markup extension is compiled in place; any other value is the text of the property.
        Owner owner = new(data.TargetType, data.TargetAssemblyName, data.TargetFullName);
        var nested = IsMarkupExtensionAttribute(owner, propertyName, ref text, CreateMember(member));
        if (nested is null || nested.IsSimple)
        {
            CompileProperty(nodes, propertyName, nested is { IsSimple: true } ? nested.Args : text, data, nested);
        }
        else
        {
            CompileAttribute(nodes, nested);
        }
    }

    /// <summary>Finds the namespace of the name of a property of an extension.</summary>
    /// <param name="prefix">The prefix of the name.</param>
    /// <param name="name">The name without prefix.</param>
    /// <param name="parentNamespace">The namespace of the extension.</param>
    /// <returns>The namespace; for a name without prefix it is the one of the extension, or the default namespace for an attached property.</returns>
    private string ResolveAttributeNamespace(string prefix, string name, string parentNamespace)
    {
        if (prefix.Length != 0)
        {
            return LookupNamespace(prefix);
        }

        return name.Contains('.', StringComparison.Ordinal) ? LookupNamespace(string.Empty) : parentNamespace;
    }

    /// <summary>Compiles a named value as a property of an extension.</summary>
    /// <param name="nodes">Receives the nodes.</param>
    /// <param name="name">The name of the property, with its prefix.</param>
    /// <param name="value">The value.</param>
    /// <param name="parent">The data of the extension.</param>
    /// <param name="nested">The data of the value when it is one of the optimized extensions; otherwise null.</param>
    /// <exception cref="XamlParseException">The name is not a property of the extension.</exception>
    private void CompileProperty(List<BamlExtensionNode> nodes, string name, string value, ExtensionData parent, ExtensionData nested)
    {
        name = BamlMarkupExtensionScanner.RemoveEscapes(name);
        value = BamlMarkupExtensionScanner.RemoveEscapes(value);
        var localName = SplitPrefix(name, out var prefix);
        var attributeNamespace = ResolveAttributeNamespace(prefix, localName, parent.TargetNamespaceUri);
        if (string.IsNullOrEmpty(attributeNamespace))
        {
            throw BamlMarkupExtensionScanner.CreateParseException(
                $"'{prefix}' XML namespace prefix does not map to a namespace URI, so cannot resolve property '{name}'.");
        }

        var member = GetClrMember(parent.TargetType, attributeNamespace, localName, out var memberName)
            ?? throw BamlMarkupExtensionScanner.CreateParseException(
                $"Unrecognized property '{localName}' for type '{parent.TargetType.FullName}' found while parsing markup extension.");
        var declaringType = member.DeclaringType ?? parent.TargetType;
        var assemblyName = declaringType.Assembly.FullName;
        var typeFullName = declaringType.FullName;
        if (nested is { IsSimple: true })
        {
            nodes.Add(CreateSimpleNode(assemblyName, typeFullName, localName, nested.Kind, value, nested.IsValueNested, nested.IsValueType));
        }
        else
        {
            var propertyType = CreateMember(member).PropertyType;
            nodes.Add(BamlExtensionNode.CreateProperty(assemblyName, typeFullName, memberName, value, propertyType, _converters.Resolve(declaringType, propertyType, member, memberName)));
        }
    }

    /// <summary>Finds the property that an extension names, as WPF finds the members of the elements of an extension.</summary>
    /// <param name="owner">The type of the extension.</param>
    /// <param name="xmlNamespace">The namespace of the name.</param>
    /// <param name="name">The name; an attached property has the type as a prefix, such as "Grid.Row".</param>
    /// <param name="memberName">Receives the name of the property.</param>
    /// <returns>The property, or the method that sets or gets an attached property, or null.</returns>
    /// <exception cref="XamlParseException">The name is a property of a type that the extension does not derive from.</exception>
    private MemberInfo GetClrMember(Type owner, string xmlNamespace, string name, out string memberName)
    {
        memberName = null;
        var lastDot = name.LastIndexOf('.');
        var localName = lastDot < 0 ? name : name[(lastDot + 1)..];
        MemberInfo member = null;
        if (lastDot >= 0)
        {
            member = GetQualifiedMember(owner, xmlNamespace, name[..lastDot], localName);
        }
        else if (owner is not null)
        {
            member = FindMember(owner, localName);
        }

        if (member is not null)
        {
            memberName = localName;
        }

        return member;
    }

    /// <summary>Gets the type and the writability of a property of the owner of the value that is compiled.</summary>
    /// <param name="ownerType">The owner type, or null when it cannot be loaded.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <returns>The type of the property, and whether it can be set.</returns>
    private (Type PropertyType, bool CanWrite) GetPropertyType(Type ownerType, string propertyName)
    {
        if (ownerType is null)
        {
            return (typeof(object), false);
        }

        ref var result = ref CollectionsMarshal.GetValueRefOrAddDefault(_propertyTypes, (ownerType, propertyName), out var exists);
        if (!exists)
        {
            BamlExtensionReflection.GetPropertyType(ownerType, propertyName, out var propertyType, out var canWrite);
            result = (propertyType, canWrite);
        }

        return result;
    }

    /// <summary>Finds the accessor of an attached property or the property that a name stands for on a type.</summary>
    /// <param name="owner">The type of the extension.</param>
    /// <param name="name">The name without a qualifying type.</param>
    /// <returns>The member, or null when there is none.</returns>
    private MemberInfo FindMember(Type owner, string name)
    {
        ref var member = ref CollectionsMarshal.GetValueRefOrAddDefault(_members, (owner, name), out var exists);
        if (!exists)
        {
            member = (MemberInfo)BamlExtensionReflection.FindAttachedAccessor(owner, name) ?? BamlExtensionReflection.FindProperty(owner, name);
        }

        return member;
    }

    /// <summary>Finds a property that a name qualifies with a type, such as "Grid.Row".</summary>
    /// <param name="owner">The type of the extension.</param>
    /// <param name="xmlNamespace">The namespace of the name.</param>
    /// <param name="className">The type that qualifies the name.</param>
    /// <param name="localName">The name of the property.</param>
    /// <returns>The accessor of the attached property, or the property, or null.</returns>
    /// <exception cref="XamlParseException">The property is not defined on the extension or one of its base classes.</exception>
    private MemberInfo GetQualifiedMember(Type owner, string xmlNamespace, string className, string localName)
    {
        if (xmlNamespace is null || !_tree.Namespaces.TryResolveTypeInNamespace(xmlNamespace, className, out _, out _, out var objectType))
        {
            return null;
        }

        MemberInfo member = BamlExtensionReflection.FindAttachedAccessor(objectType, localName);
        if (member is not null)
        {
            return member;
        }

        member = BamlExtensionReflection.FindProperty(objectType, localName);
        if (member is not null && owner is not null && !objectType.IsAssignableFrom(owner))
        {
            throw CreateMapperException($"'{objectType.Name}.{localName}' attached property is not defined on '{owner.Name}' or one of its base classes.");
        }

        return member;
    }

    /// <summary>Creates the node of a value that is one of the optimized extensions.</summary>
    /// <param name="assemblyName">The full name of the assembly of the type that declares the property.</param>
    /// <param name="typeFullName">The full name of the type that declares the property.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="data">The data of the value.</param>
    /// <returns>The node.</returns>
    private BamlExtensionNode CreateSimpleNode(string assemblyName, string typeFullName, string propertyName, ExtensionData data) =>
        CreateSimpleNode(assemblyName, typeFullName, propertyName, data.Kind, data.Args, data.IsValueNested, data.IsValueType);

    /// <summary>Creates the node of a value that is one of the optimized extensions.</summary>
    /// <param name="assemblyName">The full name of the assembly of the type that declares the property.</param>
    /// <param name="typeFullName">The full name of the type that declares the property.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="kind">The extension.</param>
    /// <param name="value">The single value of the extension.</param>
    /// <param name="isValueNested">Whether the value of a resource extension is a type or a static extension.</param>
    /// <param name="isValueType">Whether the nested value is a type extension.</param>
    /// <returns>The node.</returns>
    private BamlExtensionNode CreateSimpleNode(
        string assemblyName,
        string typeFullName,
        string propertyName,
        BamlExtensionKind kind,
        string value,
        bool isValueNested,
        bool isValueType)
    {
        if (kind == BamlExtensionKind.Type)
        {
            GetTypeFromBaseString(value, out var typeAssembly, out var typeName);
            return BamlExtensionNode.CreatePropertyWithType(assemblyName, typeFullName, propertyName, typeAssembly, typeName);
        }

        BamlExtensionValue extensionValue;
        if (kind is BamlExtensionKind.DynamicResource or BamlExtensionKind.StaticResource && !isValueNested)
        {
            extensionValue = BamlExtensionValue.FromText(value);
        }
        else if (kind is BamlExtensionKind.DynamicResource or BamlExtensionKind.StaticResource && isValueType)
        {
            GetTypeFromBaseString(value, out var typeAssembly, out var typeName);
            extensionValue = BamlExtensionValue.FromType(typeAssembly, typeName);
        }
        else
        {
            extensionValue = CreateMemberValue(kind, value);
        }

        return BamlExtensionNode.CreatePropertyWithExtension(assemblyName, typeFullName, propertyName, kind, extensionValue);
    }

    /// <summary>Resolves the member that a static extension or a template binding names.</summary>
    /// <param name="kind">The extension.</param>
    /// <param name="value">The member, with its owner for a static extension.</param>
    /// <returns>The value.</returns>
    private BamlExtensionValue CreateMemberValue(BamlExtensionKind kind, string value)
    {
        string ownerAssembly;
        string ownerName;
        string member;
        if (kind == BamlExtensionKind.TemplateBinding)
        {
            GetDependencyPropertyOwnerAndName(value, out ownerAssembly, out ownerName, out member);
        }
        else
        {
            // A static property that is the key of a system resource, or its value, is stored as the identifier of the resource.
            var systemResourceId = GetStaticMember(value, out ownerAssembly, out ownerName, out member);
            if (systemResourceId != 0)
            {
                return BamlExtensionValue.FromSystemResource(systemResourceId);
            }
        }

        return BamlExtensionValue.FromMember(ownerAssembly, ownerName, member);
    }

    /// <summary>Finds the static member that a static extension names.</summary>
    /// <param name="value">The member with its owner, such as "local:Colors.Accent".</param>
    /// <param name="assemblyName">Receives the full name of the assembly of the owner.</param>
    /// <param name="typeFullName">Receives the full name of the owner.</param>
    /// <param name="memberName">Receives the name of the member.</param>
    /// <returns>The negative identifier of the system resource that the member is the key or the value of, or 0 when it is not one or is not a property.</returns>
    /// <exception cref="XamlParseException">The owner or the member cannot be found.</exception>
    private short GetStaticMember(string value, out string assemblyName, out string typeFullName, out string memberName)
    {
        var targetType = GetTargetTypeAndMember(value, true, out assemblyName, out typeFullName, out memberName);
        var member = BamlExtensionReflection.FindStaticMember(targetType, memberName, false, out var verifiable);
        if (verifiable && member is null)
        {
            throw CreateMapperException($"Cannot find the static member '{memberName}' on the type '{targetType.Name}'.");
        }

        return member is PropertyInfo ? BamlSystemResourceKeys.GetBamlId(targetType, memberName) : (short)0;
    }

    /// <summary>Finds the dependency property that a template binding names.</summary>
    /// <param name="value">The property, with the optional owner, such as "Control.Background" or "Background".</param>
    /// <param name="assemblyName">Receives the full name of the assembly of the type that declares the property.</param>
    /// <param name="typeFullName">Receives the full name of the type that declares the property.</param>
    /// <param name="memberName">Receives the name of the property without the suffix.</param>
    /// <exception cref="XamlParseException">The owner is missing, or the property cannot be found.</exception>
    private void GetDependencyPropertyOwnerAndName(string value, out string assemblyName, out string typeFullName, out string memberName)
    {
        // No default target type is available when a document is written without the type of the template.
        var targetType = GetTargetTypeAndMember(value, false, out assemblyName, out typeFullName, out memberName)
            ?? throw CreateMapperException($"'{value}' member is not valid because it does not have a qualifying type name.");

        var fieldName = memberName + DependencyPropertySuffix;
        var field = BamlExtensionReflection.FindStaticMember(targetType, fieldName, true, out var verifiable);
        if (verifiable && field is null)
        {
            throw CreateMapperException($"Cannot find the static member '{fieldName}' on the type '{targetType.Name}'.");
        }

        // The property is named by the type that declares it, so that a known property is found.
        var declaring = field?.DeclaringType;
        if (declaring is not null && declaring != targetType)
        {
            assemblyName = declaring.Assembly.FullName;
            typeFullName = declaring.FullName;
        }
    }

    /// <summary>Splits a member with its owner into the owner type and the name of the member.</summary>
    /// <param name="value">The text, with the optional prefix and owner.</param>
    /// <param name="isTypeExpected">Whether the owner is required.</param>
    /// <param name="assemblyName">Receives the full name of the assembly of the owner, or null when there is none.</param>
    /// <param name="typeFullName">Receives the full name of the owner, or null when there is none.</param>
    /// <param name="memberName">Receives the name of the member.</param>
    /// <returns>The owner, or null when the text names a member without an owner and none is required.</returns>
    /// <exception cref="XamlParseException">The owner cannot be found, or is missing but required.</exception>
    private Type GetTargetTypeAndMember(string value, bool isTypeExpected, out string assemblyName, out string typeFullName, out string memberName)
    {
        var typeName = SplitPrefix(value, out var prefix);
        assemblyName = null;
        typeFullName = null;
        memberName = null;
        var dot = typeName.LastIndexOf('.');
        if (dot < 0)
        {
            if (isTypeExpected || prefix.Length != 0)
            {
                throw CreateMapperException($"'{value}' member is not valid because it does not have a qualifying type name.");
            }

            // A template binding may name a property without its owner; a prefix would name a namespace, not a type.
            memberName = typeName;
            return null;
        }

        memberName = typeName[(dot + 1)..];
        typeName = typeName[..dot];
        if (!_tree.Namespaces.TryResolveTypeInNamespace(LookupNamespace(prefix), typeName, out assemblyName, out typeFullName, out var targetType))
        {
            throw CreateMapperException($"Cannot find type '{typeName}'. Type names are case sensitive.");
        }

        return targetType;
    }

    /// <summary>Finds the type that a text names, as the value of a type extension or a resource key.</summary>
    /// <param name="typeString">The type with its optional prefix.</param>
    /// <param name="assemblyName">Receives the full name of the assembly of the type.</param>
    /// <param name="typeFullName">Receives the full name of the type.</param>
    /// <exception cref="XamlParseException">The prefix is not declared or the type cannot be found.</exception>
    private void GetTypeFromBaseString(string typeString, out string assemblyName, out string typeFullName)
    {
        typeString = SplitPrefix(typeString, out var prefix);
        var xmlNamespace = LookupNamespace(prefix) ?? throw CreateMapperException($"'{prefix}' is an undeclared namespace.");
        Type type = null;
        assemblyName = null;
        typeFullName = null;

        // These types are looked up first because documents name them so often.
        if (xmlNamespace == BamlNamespaceContext.DefaultNamespace)
        {
            type = typeString switch
            {
                "SystemParameters" => typeof(SystemParameters),
                "SystemColors" => typeof(SystemColors),
                "SystemFonts" => typeof(SystemFonts),
                _ => null,
            };
        }

        if (type is not null)
        {
            assemblyName = type.Assembly.FullName;
            typeFullName = type.FullName;
            return;
        }

        if (!_tree.Namespaces.TryResolveTypeInNamespace(xmlNamespace, typeString, out assemblyName, out typeFullName, out _))
        {
            throw CreateMapperException($"Type reference cannot find public type named '{typeString}'.");
        }
    }

    /// <summary>The type that declares a property, with its names as the stream gives them.</summary>
    /// <param name="Type">The type, or null when it cannot be loaded.</param>
    /// <param name="AssemblyName">The full name of the assembly.</param>
    /// <param name="TypeFullName">The full name of the type.</param>
    private readonly record struct Owner(Type Type, string AssemblyName, string TypeFullName);

    /// <summary>The property that a value sets.</summary>
    /// <param name="Info">The property or the accessor of an attached property, or null.</param>
    /// <param name="PropertyType">The type of the value of the property.</param>
    /// <param name="CanWrite">Whether the property can be set.</param>
    private readonly record struct Member(MemberInfo Info, Type PropertyType, bool CanWrite);

    /// <summary>The data of one markup extension: its type, its arguments and what is known about it.</summary>
    private sealed class ExtensionData
    {
        /// <summary>Gets or sets the type that declares the property that the extension sets.</summary>
        internal Owner Declaring { get; set; }

        /// <summary>Gets or sets the property that the extension sets.</summary>
        internal Member Member { get; set; }

        /// <summary>Gets or sets the name of the property that the extension sets.</summary>
        internal string PropertyName { get; set; }

        /// <summary>Gets or sets the full name of the assembly of the type of the extension.</summary>
        internal string TargetAssemblyName { get; set; }

        /// <summary>Gets or sets the full name of the type of the extension, or its name as written when it is unknown.</summary>
        internal string TargetFullName { get; set; }

        /// <summary>Gets or sets the type of the extension.</summary>
        internal Type TargetType { get; set; }

        /// <summary>Gets or sets the namespace of the extension.</summary>
        internal string TargetNamespaceUri { get; set; }

        /// <summary>Gets or sets the text of the arguments, or the single value of an optimized extension.</summary>
        internal string Args { get; set; }

        /// <summary>Gets or sets the optimized extension that the type is.</summary>
        internal BamlExtensionKind Kind { get; set; }

        /// <summary>Gets or sets a value indicating whether the arguments are the single value of an optimized extension.</summary>
        internal bool IsSimple { get; set; }

        /// <summary>Gets or sets a value indicating whether the value of a resource extension is a type or a static extension.</summary>
        internal bool IsValueNested { get; set; }

        /// <summary>Gets or sets a value indicating whether the nested value is a type extension.</summary>
        internal bool IsValueType { get; set; }

        /// <summary>Gets or sets a value indicating whether the type of the extension could not be found.</summary>
        internal bool IsUnknown { get; set; }
    }
}

#nullable restore annotations
