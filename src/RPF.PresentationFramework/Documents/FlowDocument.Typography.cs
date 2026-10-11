// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Provides the typography values of flow documents.</summary>
public partial class FlowDocument
{
    /// <summary>Gets the typography values of this document, which its content inherits.</summary>
    public new Typography Typography => new(this);
}
