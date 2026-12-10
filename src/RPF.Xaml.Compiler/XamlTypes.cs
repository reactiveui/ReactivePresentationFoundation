// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis.CSharp;

namespace RPF.Xaml.Compiler;

/// <summary>Resolves presentation and CLR namespace type names.</summary>
internal static class XamlTypes
{
    /// <summary>The canonical framework presentation namespace.</summary>
    internal const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The language attribute that names the type arguments of a generic element.</summary>
    internal const string TypeArgumentsAttribute = "TypeArguments";

    /// <summary>The framework type of a navigation function, which is generic over its return value.</summary>
    private const string PageFunctionType = "global::System.Windows.Navigation.PageFunction";

    /// <summary>The prefix declaring a statically referenced CLR namespace.</summary>
    private const string ClrPrefix = "clr-namespace:";

    /// <summary>The controls and selectors declared in the controls namespace.</summary>
    private static readonly HashSet<string> ContentTypes =
    [
        with(comparer: StringComparer.Ordinal),
        "Control", "Button", "ContentPresenter", "ItemsPresenter", "Page", "UserControl", "ContentControl", "Label", "CheckBox", "TextBox", "ProgressBar", "Slider", "Validation",
        "AdornedElementPlaceholder",
        "DataErrorValidationRule", "ExceptionValidationRule", "GroupStyle", "GroupItem", "StyleSelector",
        "Menu", "MenuItem",
        "HeaderedContentControl", "HeaderedItemsControl", "GroupBox", "Expander", "RadioButton", "DataTemplateSelector", "RichTextBox", "Image", "RowDefinition", "ColumnDefinition",
        "PasswordBox", "MediaElement", "Viewport3D", "GridSplitter", "ToolTip", "ComboBox", "ComboBoxItem", "WrapPanel", "ScrollViewer", "Separator", "ListBox", "ListBoxItem", "TabControl", "TabItem",
    ];

    /// <summary>The nonvisual elements in a flow document.</summary>
    private static readonly HashSet<string> DocumentTypes =
    [
        with(comparer: StringComparer.Ordinal),
        "FlowDocument", "Paragraph", "Run", "Span", "Bold", "Italic", "Underline", "Hyperlink", "LineBreak", "EditingCommands",
        "Section", "List", "ListItem", "BlockUIContainer", "InlineUIContainer", "Table", "TableRowGroup", "TableRow", "TableCell",
    ];

    /// <summary>The controls declared in the primitives namespace.</summary>
    private static readonly HashSet<string> PrimitiveTypes =
    [
        with(comparer: StringComparer.Ordinal),
        "UniformGrid", "RepeatButton", "Thumb", "Popup", "ScrollBar",
    ];

    /// <summary>Presentation types declared in the input namespace.</summary>
    private static readonly HashSet<string> InputTypes =
    [
        with(comparer: StringComparer.Ordinal),
        "FocusManager", "KeyboardNavigation", "ApplicationCommands", "NavigationCommands", "ComponentCommands", "MediaCommands",
    ];

    /// <summary>Presentation types declared in the data namespace.</summary>
    private static readonly HashSet<string> DataTypes =
    [
        with(comparer: StringComparer.Ordinal),
        "BindingGroup", "MultiBinding", "PriorityBinding", "CollectionViewSource", "PropertyGroupDescription", "CollectionViewGroup",
    ];

    /// <summary>Resolves an element type.</summary>
    /// <param name="element">The source element.</param>
    /// <returns>The qualified C# name.</returns>
    internal static string Resolve(XamlElement element)
    {
        var resolved = ResolveNamespace(element.Name.NamespaceName, element.Name.LocalName);
        if (element.Attribute(XamlSyntax.Language + TypeArgumentsAttribute) is { } arguments)
        {
            return $"{resolved}<{ResolveTypeArguments(element, arguments.Value)}>";
        }

        return resolved == PageFunctionType ? throw new InvalidDataException("PageFunction requires x:TypeArguments.") : resolved;
    }

    /// <summary>Resolves an element type from its namespace and local name; the designer host calls this by reflection.</summary>
    /// <param name="namespaceName">The XML namespace of the element.</param>
    /// <param name="localName">The element's local name.</param>
    /// <returns>The qualified C# name.</returns>
    internal static string Resolve(string namespaceName, string localName) => ResolveNamespace(namespaceName, localName);

    /// <summary>Resolves the owner of an application-defined attached member.</summary>
    /// <param name="attribute">The attached-member attribute.</param>
    /// <param name="owner">The unqualified owner name.</param>
    /// <returns>The qualified C# owner type.</returns>
    internal static string ResolveAttachedOwner(XamlAttribute attribute, string owner) => ResolveNamespace(attribute.Name.NamespaceName, owner);

    /// <summary>Distinguishes application types from existing framework aliases without loading assemblies.</summary>
    /// <param name="element">The source object declaration.</param>
    /// <returns>Whether content must use the application's declared IAddChild contract.</returns>
    internal static bool IsCustomClrElement(XamlElement element)
    {
        if (!element.Name.NamespaceName.StartsWith(ClrPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        return Resolve(element) != KnownFrameworkType(element.Name.LocalName);
    }

    /// <summary>Resolves a prefixed type reference.</summary>
    /// <param name="element">The namespace context.</param>
    /// <param name="value">The type reference.</param>
    /// <returns>The qualified C# name.</returns>
    internal static string ResolveType(XamlElement element, string value)
    {
        const string TypePrefix = "{x:Type ";
        if (value.StartsWith(TypePrefix, StringComparison.Ordinal) && value.EndsWith('}'))
        {
            value = value[TypePrefix.Length..^1].Trim();
        }

        var parts = value.Split(':');
        var ns = parts.Length == 1 ? element.GetDefaultNamespace() : element.GetNamespaceOfPrefix(parts[0]);
        return parts[^1] == "Key" && ns?.NamespaceName == "http://schemas.microsoft.com/winfx/2006/xaml/presentation"
            ? "global::System.Windows.Input.Key"
            : ResolveNamespace(ns?.NamespaceName ?? string.Empty, parts[^1]);
    }

    /// <summary>Resolves existing framework aliases using only the compiler's fixed supported taxonomy.</summary>
    /// <param name="name">The source local type name.</param>
    /// <returns>The existing framework type or null for an application-defined name.</returns>
    private static string? KnownFrameworkType(string name)
    {
        if (SceneTypes.Contains(name))
        {
            return SceneTypes.Qualify(name);
        }

        if (name == "PageFunction")
        {
            return PageFunctionType;
        }

        if (DocumentTypes.Contains(name))
        {
            return $"global::System.Windows.Documents.{name}";
        }

        if (PrimitiveTypes.Contains(name))
        {
            return $"global::System.Windows.Controls.Primitives.{name}";
        }

        if (InputTypes.Contains(name))
        {
            return $"global::System.Windows.Input.{name}";
        }

        if (DataTypes.Contains(name))
        {
            return $"global::System.Windows.Data.{name}";
        }

        return IsCore(name) ? $"global::System.Windows.{name}" : KnownRenderingType(name);
    }

    /// <summary>Resolves the value of <c>x:TypeArguments</c>: a comma separated list of types, each of which may have type arguments of its own in parentheses.</summary>
    /// <param name="element">The element that declares the arguments, which supplies the namespace prefixes.</param>
    /// <param name="text">The attribute value.</param>
    /// <returns>The qualified C# type arguments separated by commas.</returns>
    private static string ResolveTypeArguments(XamlElement element, string text)
    {
        var builder = new StringBuilder(text.Length);
        var start = 0;
        var depth = 0;
        for (var index = 0; index <= text.Length; index++)
        {
            var current = index < text.Length ? text[index] : ',';
            if (current == '(')
            {
                depth++;
            }
            else if (current == ')')
            {
                depth--;
            }
            else if (current == ',' && depth == 0)
            {
                if (builder.Length > 0)
                {
                    _ = builder.Append(", ");
                }

                AppendTypeArgument(builder, element, text.AsSpan(start, index - start).Trim());
                start = index + 1;
            }
        }

        return builder.ToString();
    }

    /// <summary>Appends one type of <c>x:TypeArguments</c> with its own arguments.</summary>
    /// <param name="builder">The destination.</param>
    /// <param name="element">The element that supplies the namespace prefixes.</param>
    /// <param name="type">The type text, such as <c>sys:String</c> or <c>coll:List(sys:String)</c>.</param>
    private static void AppendTypeArgument(StringBuilder builder, XamlElement element, ReadOnlySpan<char> type)
    {
        var open = type.IndexOf('(');
        var name = open < 0 ? type : type[..open];
        if (name.IsEmpty || (open >= 0 && type[^1] != ')'))
        {
            throw new InvalidDataException($"Invalid x:TypeArguments value '{type}'.");
        }

        var colon = name.IndexOf(':');
        var prefix = colon < 0 ? string.Empty : name[..colon].Trim().ToString();
        var local = (colon < 0 ? name : name[(colon + 1)..]).Trim().ToString();
        var ns = element.GetNamespaceOfPrefix(prefix) ?? throw new InvalidDataException($"The prefix '{prefix}' of x:TypeArguments is not declared.");
        _ = builder.Append(ResolveNamespace(ns.NamespaceName, local));
        if (open >= 0)
        {
            _ = builder.Append('<').Append(ResolveTypeArguments(element, type[(open + 1)..^1].ToString())).Append('>');
        }
    }

    /// <summary>Resolves the remaining media and control aliases.</summary>
    /// <param name="name">The source element name.</param>
    /// <returns>The qualified framework type or null.</returns>
    private static string? KnownRenderingType(string name)
    {
        if (name is "SolidColorBrush" or "LinearGradientBrush" or "GradientStop")
        {
            return $"global::System.Windows.Media.{name}";
        }

        return IsControl(name) ? $"global::System.Windows.Controls.{name}" : null;
    }

    /// <summary>Resolves a namespace and local name.</summary>
    /// <param name="ns">The XML namespace.</param>
    /// <param name="name">The local type name.</param>
    /// <returns>The qualified C# type.</returns>
    private static string ResolveNamespace(string ns, string name)
    {
        if (ns.StartsWith(ClrPrefix, StringComparison.Ordinal))
        {
            return ResolveClrNamespace(ns, name);
        }

        if (ns == "http://schemas.microsoft.com/winfx/2006/xaml")
        {
            return CreateTypeName("System", name, ns);
        }

        if (ns != PresentationNamespace)
        {
            throw new InvalidDataException($"Unsupported XML namespace '{ns}'.");
        }

        return KnownFrameworkType(name) ?? throw new InvalidDataException($"Unsupported element '{name}'.");
    }

    /// <summary>Parses a CLR namespace URI and constructs its validated C# type name.</summary>
    /// <param name="ns">The CLR namespace URI.</param>
    /// <param name="name">The local type name.</param>
    /// <returns>The qualified C# type.</returns>
    private static string ResolveClrNamespace(string ns, string name)
    {
        var mapping = ns.AsSpan(ClrPrefix.Length);
        var separator = mapping.IndexOf(';');
        var clrNamespace = separator < 0 ? mapping : mapping[..separator];
        if (separator >= 0 && !IsAssemblyClause(mapping[(separator + 1)..]))
        {
            throw InvalidTypeMapping(ns);
        }

        return CreateTypeName(clrNamespace, name, ns);
    }

    /// <summary>Constructs a generated C# type from validated namespace and local-name identifiers.</summary>
    /// <param name="clrNamespace">The dot-separated CLR namespace.</param>
    /// <param name="name">The local type name.</param>
    /// <param name="source">The source namespace URI used in diagnostics.</param>
    /// <returns>The qualified C# type.</returns>
    private static string CreateTypeName(ReadOnlySpan<char> clrNamespace, string name, string source)
    {
        var result = new StringBuilder(clrNamespace.Length + name.Length + "global::.".Length);
        _ = result.Append("global::");
        AppendQualifiedIdentifier(result, clrNamespace, source);
        _ = result.Append('.');
        AppendIdentifier(result, name.AsSpan(), source);
        return result.ToString();
    }

    /// <summary>Checks the optional assembly clause without interpreting it as generated source.</summary>
    /// <param name="clause">The text after the CLR namespace separator.</param>
    /// <returns>Whether the clause has the supported XAML form.</returns>
    private static bool IsAssemblyClause(ReadOnlySpan<char> clause)
    {
        const string AssemblyPrefix = "assembly=";
        if (!clause.StartsWith(AssemblyPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var character in clause[AssemblyPrefix.Length..])
        {
            if (character == ';' || char.IsControl(character))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Appends a dot-separated CLR namespace after validating each C# identifier.</summary>
    /// <param name="result">The generated type name.</param>
    /// <param name="value">The CLR namespace.</param>
    /// <param name="source">The original namespace URI used in diagnostics.</param>
    private static void AppendQualifiedIdentifier(StringBuilder result, ReadOnlySpan<char> value, string source)
    {
        while (true)
        {
            var separator = value.IndexOf('.');
            AppendIdentifier(result, separator < 0 ? value : value[..separator], source);
            if (separator < 0)
            {
                return;
            }

            _ = result.Append('.');
            value = value[(separator + 1)..];
        }
    }

    /// <summary>Appends one validated C# identifier, escaping keywords without changing their CLR names.</summary>
    /// <param name="result">The generated type name.</param>
    /// <param name="value">The identifier.</param>
    /// <param name="source">The original namespace URI used in diagnostics.</param>
    private static void AppendIdentifier(StringBuilder result, ReadOnlySpan<char> value, string source)
    {
        if (value.IsEmpty || !SyntaxFacts.IsIdentifierStartCharacter(value[0]))
        {
            throw InvalidTypeMapping(source);
        }

        foreach (var character in value[1..])
        {
            if (!SyntaxFacts.IsIdentifierPartCharacter(character))
            {
                throw InvalidTypeMapping(source);
            }
        }

        var identifier = value.ToString();
        if (SyntaxFacts.GetKeywordKind(identifier) != SyntaxKind.None ||
            SyntaxFacts.GetContextualKeywordKind(identifier) != SyntaxKind.None)
        {
            _ = result.Append('@');
        }

        _ = result.Append(identifier);
    }

    /// <summary>Creates the diagnostic for a namespace mapping that cannot safely become generated source.</summary>
    /// <param name="source">The invalid namespace URI.</param>
    /// <returns>The compiler failure.</returns>
    private static InvalidDataException InvalidTypeMapping(string source) =>
        new($"Namespace URI '{source}' cannot form a valid generated C# type.");

    /// <summary>Checks supported presentation controls.</summary>
    /// <param name="name">The control type name.</param>
    /// <returns>Whether the control is supported.</returns>
    private static bool IsControl(string name) => IsContainer(name) || IsContent(name) || name == "WebBrowser";

    /// <summary>Checks supported panel and rendering controls.</summary>
    /// <param name="name">The control type name.</param>
    /// <returns>Whether the control is supported.</returns>
    private static bool IsContainer(string name) => name is "Grid" or "StackPanel" or "Canvas" or "DockPanel" or "Border" or "Decorator" or "TextBlock" or "ItemsControl" or "ControlTemplate";

    /// <summary>Checks supported content controls.</summary>
    /// <param name="name">The control type name.</param>
    /// <returns>Whether the control is supported.</returns>
    private static bool IsContent(string name) => ContentTypes.Contains(name);

    /// <summary>Checks types declared in the core presentation namespace.</summary>
    /// <param name="name">The name value.</param>
    /// <returns>The computed result.</returns>
    private static bool IsCore(string name) => name is "Application" or "Window" or "FrameworkElement" or "ResourceDictionary" or "Style" or "Setter" or "DataTemplate";
}
