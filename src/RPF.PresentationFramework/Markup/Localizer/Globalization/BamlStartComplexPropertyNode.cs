// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlTreeNode.cs.
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>The node of the start of a complex property, which can also inherit localizability from the same property of its ancestors.</summary>
internal class BamlStartComplexPropertyNode : BamlTreeNode, ILocalizabilityInheritable
{
    /// <summary>Initializes a new instance of the <see cref="BamlStartComplexPropertyNode"/> class.</summary>
    /// <param name="assemblyName">The full name of the assembly that defines the owner type.</param>
    /// <param name="ownerTypeFullName">The full name of the type that owns the property.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="record">The start record, or null to write a PropertyComplexStart record.</param>
    internal BamlStartComplexPropertyNode(string assemblyName, string ownerTypeFullName, string propertyName, BamlRecord record = null)
        : base(BamlNodeType.StartComplexProperty)
    {
        AssemblyName = assemblyName;
        OwnerTypeFullName = ownerTypeFullName;
        PropertyName = propertyName;
        Record = record;
    }

    /// <summary>Gets or sets the ancestor that the property inherits localizability from.</summary>
    public ILocalizabilityInheritable LocalizabilityAncestor { get; set; }

    /// <summary>Gets or sets the localizability that the property passes on to its descendants.</summary>
    public LocalizabilityAttribute InheritableAttribute { get; set; }

    /// <summary>Gets or sets a value indicating whether the property is ignored for localization.</summary>
    public bool IsIgnored { get; set; }

    /// <summary>Gets the full name of the assembly that defines the owner type.</summary>
    internal string AssemblyName { get; }

    /// <summary>Gets the name of the property.</summary>
    internal string PropertyName { get; }

    /// <summary>Gets the full name of the type that owns the property.</summary>
    internal string OwnerTypeFullName { get; }

    /// <summary>Gets the record that the node was read from, or null for a node that was created.</summary>
    internal BamlRecord Record { get; }

    /// <inheritdoc/>
    internal override BamlTreeNode Copy() => new BamlStartComplexPropertyNode(AssemblyName, OwnerTypeFullName, PropertyName, Record);

    /// <inheritdoc/>
    internal override void Serialize(BamlTreeWriter writer) =>
        writer.WriteStartComplexProperty(Record, AssemblyName, OwnerTypeFullName, PropertyName);
}

#nullable restore annotations
