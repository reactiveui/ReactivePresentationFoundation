// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions derived from the .NET Foundation dotnet/wpf repository.
// Copyright (c) .NET Foundation and contributors. Licensed under the MIT License.
#nullable disable annotations
using System.Windows.Markup;

[assembly: XmlnsDefinition("http://schemas.microsoft.com/xps/2005/06/documentstructure", "System.Windows.Documents.DocumentStructures")]

namespace System.Windows.Documents.DocumentStructures;

/// <summary>Represents a block in a document structure.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1436", Justification = "Retains the exact empty public BlockElement base type declared by WPF for document-structure API identity.")]
public class BlockElement;
