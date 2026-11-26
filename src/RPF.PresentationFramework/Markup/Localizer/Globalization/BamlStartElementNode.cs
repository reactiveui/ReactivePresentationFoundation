// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlTreeNode.cs.
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>The node of the start of an element, which can also inherit localizability from its ancestors.</summary>
internal sealed class BamlStartElementNode : BamlTreeNode, ILocalizabilityInheritable
{
    /// <summary>Initializes a new instance of the <see cref="BamlStartElementNode"/> class.</summary>
    /// <param name="assemblyName">The full name of the assembly that defines the type of the element.</param>
    /// <param name="typeFullName">The full name of the type of the element.</param>
    /// <param name="isInjected">Whether the element was injected by the compiler.</param>
    /// <param name="useTypeConverter">Whether the element is created with a type converter.</param>
    /// <param name="record">The start record, or null to write an ElementStart record.</param>
    internal BamlStartElementNode(string assemblyName, string typeFullName, bool isInjected, bool useTypeConverter, BamlRecord record = null)
        : base(BamlNodeType.StartElement)
    {
        AssemblyName = assemblyName;
        TypeFullName = typeFullName;
        IsInjected = isInjected;
        UseTypeConverter = useTypeConverter;
        Record = record;
    }

    /// <summary>Gets the ancestor that the element inherits localizability from, which is the nearest ancestor that takes part.</summary>
    public ILocalizabilityInheritable LocalizabilityAncestor
    {
        get
        {
            for (var parentNode = Parent; parentNode is not null; parentNode = parentNode.Parent)
            {
                if (parentNode is ILocalizabilityInheritable ancestor)
                {
                    return ancestor;
                }
            }

            return null;
        }
    }

    /// <summary>Gets or sets the localizability that the element passes on to its descendants.</summary>
    public LocalizabilityAttribute InheritableAttribute { get; set; }

    /// <summary>Gets or sets a value indicating whether the element is ignored for localization.</summary>
    public bool IsIgnored { get; set; }

    /// <summary>Gets the full name of the assembly that defines the type of the element.</summary>
    internal string AssemblyName { get; }

    /// <summary>Gets the full name of the type of the element.</summary>
    internal string TypeFullName { get; }

    /// <summary>Gets the start record.</summary>
    internal BamlRecord Record { get; }

    /// <summary>Gets or sets the content of the element as localizable text.</summary>
    internal string Content { get; set; }

    /// <summary>Gets or sets the x:Uid of the element.</summary>
    internal string Uid { get; set; }

    /// <summary>Gets a value indicating whether the element was injected by the compiler.</summary>
    internal bool IsInjected { get; }

    /// <summary>Gets a value indicating whether the element is created with a type converter.</summary>
    internal bool UseTypeConverter { get; }

    /// <inheritdoc/>
    internal override BamlTreeNode Copy() => new BamlStartElementNode(AssemblyName, TypeFullName, IsInjected, UseTypeConverter, Record)
    {
        Content = Content,
        Uid = Uid,
        InheritableAttribute = InheritableAttribute,
    };

    /// <inheritdoc/>
    internal override void Serialize(BamlTreeWriter writer) =>
        writer.WriteStartElement(Record, AssemblyName, TypeFullName, IsInjected, UseTypeConverter);

    /// <summary>Inserts a property node among the property nodes, which are grouped in front of the child elements.</summary>
    /// <param name="child">The property node.</param>
    internal void InsertProperty(BamlTreeNode child)
    {
        if (Children is null)
        {
            AddChild(child);
            return;
        }

        var lastProperty = 0;
        for (var i = 0; i < Children.Count; i++)
        {
            if (Children[i].NodeType == BamlNodeType.Property)
            {
                lastProperty = i;
            }
        }

        Children.Insert(lastProperty, child);
        child.Parent = this;
    }
}

#nullable restore annotations
