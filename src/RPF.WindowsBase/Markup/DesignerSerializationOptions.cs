// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Markup;

/// <summary>Specifies how a designer serializes a member.</summary>
[Flags]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1135", Justification = "Canonical WPF flags enum has only SerializeAsAttribute and rejects zero.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2329", Justification = "Canonical WPF flags enum has only SerializeAsAttribute and rejects zero.")]
public enum DesignerSerializationOptions
{
    /// <summary>Serializes the member as an attribute.</summary>
    SerializeAsAttribute = 1,
}
