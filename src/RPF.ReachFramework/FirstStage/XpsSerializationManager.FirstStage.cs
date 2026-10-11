// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <content>The first-stage assembly has no writer of document objects: it builds before PresentationFramework, which declares them.</content>
public partial class XpsSerializationManager
{
    /// <summary>Creates no writer.</summary>
    /// <returns>Null.</returns>
    private partial IXpsSerializationEngine CreateEngine() => null;
}
