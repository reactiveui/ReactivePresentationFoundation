// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Resolves presentation and CLR namespace type names.</summary>
internal static class XamlTypes
{
    /// <summary>The canonical framework presentation namespace.</summary>
    internal const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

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
    internal static string Resolve(XamlElement element) => ResolveNamespace(element.Name.NamespaceName, element.Name.LocalName);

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
            var clr = ns[ClrPrefix.Length..].Split(';')[0];
            return $"global::{clr}.{name}";
        }

        if (ns == "http://schemas.microsoft.com/winfx/2006/xaml")
        {
            return $"global::System.{name}";
        }

        if (ns != PresentationNamespace)
        {
            throw new InvalidDataException($"Unsupported XML namespace '{ns}'.");
        }

        return KnownFrameworkType(name) ?? throw new InvalidDataException($"Unsupported element '{name}'.");
    }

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
