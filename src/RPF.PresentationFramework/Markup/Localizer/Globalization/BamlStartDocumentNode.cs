// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlTreeNode.cs.
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>The node of the start of the document, which is the root of the tree and of the localizability inheritance.</summary>
internal sealed class BamlStartDocumentNode : BamlTreeNode, ILocalizabilityInheritable
{
    /// <summary>Initializes a new instance of the <see cref="BamlStartDocumentNode"/> class.</summary>
    /// <param name="record">The DocumentStart record, or null to write a default one.</param>
    internal BamlStartDocumentNode(BamlRecord record)
        : base(BamlNodeType.StartDocument) => Record = record;

    /// <summary>Gets the DocumentStart record.</summary>
    internal BamlRecord Record { get; }

    /// <inheritdoc/>
    ILocalizabilityInheritable ILocalizabilityInheritable.LocalizabilityAncestor => null;

    /// <summary>Gets or sets the localizability at the root of the inheritance, which is always the default and ignores a change.</summary>
    LocalizabilityAttribute ILocalizabilityInheritable.InheritableAttribute
    {
        get => new(LocalizationCategory.None)
        {
            Readability = Readability.Readable,
            Modifiability = Modifiability.Modifiable,
        };
        set
        {
        }
    }

    /// <inheritdoc/>
    bool ILocalizabilityInheritable.IsIgnored
    {
        get => false;
        set
        {
        }
    }

    /// <inheritdoc/>
    internal override BamlTreeNode Copy() => new BamlStartDocumentNode(Record);

    /// <inheritdoc/>
    internal override void Serialize(BamlTreeWriter writer) => writer.WriteStartDocument(Record);
}

#nullable restore annotations
