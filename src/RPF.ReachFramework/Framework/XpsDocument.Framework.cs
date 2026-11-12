// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Adds the members that depend on PresentationFramework and System.Printing types.</summary>
public partial class XpsDocument
{
    /// <summary>Performs the create xps document writer operation.</summary>
    /// <param name="xpsDocument">The xps document.</param>
    /// <returns>The xps document writer.</returns>
    public static XpsDocumentWriter CreateXpsDocumentWriter(XpsDocument xpsDocument) =>
        throw new NotSupportedException("XpsDocument.CreateXpsDocumentWriter is not implemented by RPF yet.");

    /// <summary>Gets the fixed document sequence.</summary>
    /// <returns>The fixed document sequence.</returns>
    public FixedDocumentSequence GetFixedDocumentSequence() => throw new NotSupportedException("XpsDocument.GetFixedDocumentSequence is not implemented by RPF yet.");
}
