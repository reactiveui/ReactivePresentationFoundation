// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
#nullable disable annotations

namespace System.Windows.Markup;

/// <summary>Provides attached XML attributes for dependency objects.</summary>
[SuppressMessage("Style", "SST1432", Justification = "Canonical WPF defines a sealed non-static class with a private constructor.")]
[SuppressMessage("Style", "SST2451", Justification = "Canonical WPF intentionally prevents construction of this sealed non-static attached-property owner.")]
public sealed class XmlAttributeProperties
{
    /// <summary>Identifies the XML whitespace attribute.</summary>
    [Browsable(false)]
    [Localizability(LocalizationCategory.NeverLocalize)]
    public static readonly DependencyProperty XmlSpaceProperty;

    /// <summary>Identifies the inherited XML prefix dictionary.</summary>
    [Browsable(false)]
    public static readonly DependencyProperty XmlnsDictionaryProperty;

    /// <summary>Identifies the inherited XAML definition namespace.</summary>
    [Browsable(false)]
    public static readonly DependencyProperty XmlnsDefinitionProperty;

    /// <summary>Identifies the inherited XML-to-CLR namespace maps.</summary>
    [Browsable(false)]
    public static readonly DependencyProperty XmlNamespaceMapsProperty;

    /// <summary>Initializes the attached XML attribute identities and metadata.</summary>
    static XmlAttributeProperties()
    {
        XmlSpaceProperty = DependencyProperty.RegisterAttached(
            "XmlSpace",
            typeof(string),
            typeof(XmlAttributeProperties),
            new FrameworkPropertyMetadata("default"));
        XmlnsDictionaryProperty = DependencyProperty.RegisterAttached(
            nameof(XmlnsDictionary),
            typeof(XmlnsDictionary),
            typeof(XmlAttributeProperties),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));
        XmlnsDefinitionProperty = DependencyProperty.RegisterAttached(
            "XmlnsDefinition",
            typeof(string),
            typeof(XmlAttributeProperties),
            new FrameworkPropertyMetadata("http://schemas.microsoft.com/winfx/2006/xaml", FrameworkPropertyMetadataOptions.Inherits));
        XmlNamespaceMapsProperty = DependencyProperty.RegisterAttached(
            "XmlNamespaceMaps",
            typeof(Hashtable),
            typeof(XmlAttributeProperties),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));
    }

    /// <summary>Initializes a new instance of the <see cref="XmlAttributeProperties"/> class.</summary>
    private XmlAttributeProperties()
    {
    }

    /// <summary>Gets the XML whitespace value.</summary>
    /// <param name="dependencyObject">The object to read.</param>
    /// <returns>The effective whitespace value.</returns>
    [DesignerSerializationOptions(DesignerSerializationOptions.SerializeAsAttribute)]
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static string GetXmlSpace(DependencyObject dependencyObject)
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);
        return (string)dependencyObject.GetValue(XmlSpaceProperty);
    }

    /// <summary>Sets the XML whitespace value.</summary>
    /// <param name="dependencyObject">The object to update.</param>
    /// <param name="value">The whitespace value, including null.</param>
    public static void SetXmlSpace(DependencyObject dependencyObject, string value)
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);
        dependencyObject.SetValue(XmlSpaceProperty, value);
    }

    /// <summary>Gets the inherited XML prefix dictionary.</summary>
    /// <param name="dependencyObject">The object to read.</param>
    /// <returns>The effective dictionary, or null.</returns>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static XmlnsDictionary GetXmlnsDictionary(DependencyObject dependencyObject)
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);
        return (XmlnsDictionary)dependencyObject.GetValue(XmlnsDictionaryProperty);
    }

    /// <summary>Sets the XML prefix dictionary unless the object is sealed.</summary>
    /// <param name="dependencyObject">The object to update.</param>
    /// <param name="value">The dictionary, including null.</param>
    public static void SetXmlnsDictionary(DependencyObject dependencyObject, XmlnsDictionary value)
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);
        if (dependencyObject.IsSealed)
        {
            return;
        }

        dependencyObject.SetValue(XmlnsDictionaryProperty, value);
    }

    /// <summary>Gets the inherited XAML definition namespace.</summary>
    /// <param name="dependencyObject">The object to read.</param>
    /// <returns>The effective namespace value.</returns>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [DesignerSerializationOptions(DesignerSerializationOptions.SerializeAsAttribute)]
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static string GetXmlnsDefinition(DependencyObject dependencyObject)
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);
        return (string)dependencyObject.GetValue(XmlnsDefinitionProperty);
    }

    /// <summary>Sets the XAML definition namespace.</summary>
    /// <param name="dependencyObject">The object to update.</param>
    /// <param name="value">The namespace value, including null.</param>
    public static void SetXmlnsDefinition(DependencyObject dependencyObject, string value)
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);
        dependencyObject.SetValue(XmlnsDefinitionProperty, value);
    }

    /// <summary>Gets the inherited XML-to-CLR namespace maps.</summary>
    /// <param name="dependencyObject">The object to read.</param>
    /// <returns>The effective maps, or null.</returns>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static Hashtable GetXmlNamespaceMaps(DependencyObject dependencyObject)
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);
        return (Hashtable)dependencyObject.GetValue(XmlNamespaceMapsProperty);
    }

    /// <summary>Sets the XML-to-CLR namespace maps.</summary>
    /// <param name="dependencyObject">The object to update.</param>
    /// <param name="value">The maps, including null.</param>
    public static void SetXmlNamespaceMaps(DependencyObject dependencyObject, Hashtable value)
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);
        dependencyObject.SetValue(XmlNamespaceMapsProperty, value);
    }
}
