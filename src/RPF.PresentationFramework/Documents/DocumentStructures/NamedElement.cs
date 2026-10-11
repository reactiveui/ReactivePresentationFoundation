// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions derived from the .NET Foundation dotnet/wpf repository.
// Copyright (c) .NET Foundation and contributors. Licensed under the MIT License.
#nullable disable annotations

namespace System.Windows.Documents.DocumentStructures;

/// <summary>Identifies a named element in a document structure.</summary>
public class NamedElement : BlockElement
{
    /// <summary>Gets or sets the referenced element name.</summary>
    public string NameReference { get; set; }
}
