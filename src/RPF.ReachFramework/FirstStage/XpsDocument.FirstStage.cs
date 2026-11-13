// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Xps.Serialization;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <content>The first-stage assembly cannot load document objects: it builds before PresentationFramework, which declares them.</content>
public partial class XpsDocument
{
    /// <summary>Refuses to load the fixed document sequence.</summary>
    /// <returns>Nothing; the method always throws.</returns>
    /// <exception cref="NotSupportedException">Always.</exception>
    internal partial object LoadFixedDocumentSequence() => throw new NotSupportedException(XpsSerializationMessages.CompleteAssemblyRequired);
}
