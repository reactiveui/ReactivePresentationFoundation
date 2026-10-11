// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Documents;

/// <summary>Selects inline serialization according to the designer's writing context.</summary>
public partial class Paragraph
{
    /// <summary>Determines whether the designer should serialize the paragraph's inline collection.</summary>
    /// <param name="manager">The designer serialization manager, which may be null.</param>
    /// <returns>Whether the manager requests serialization without an XML writer.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
#nullable disable annotations
    public bool ShouldSerializeInlines(XamlDesignerSerializationManager manager) => manager is not null && manager.XmlWriter is null;
#nullable restore annotations
}
