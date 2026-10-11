// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <content>Holds the selection that the paginated viewers of the document share.</content>
public partial class FlowDocument
{
    /// <summary>Stores the selection of the paginated viewers.</summary>
    private FlowPageSelection? _pageSelection;

    /// <summary>Gets the selection that every page view of the document shows; it is created when a viewer or a page asks for it.</summary>
    internal FlowPageSelection PageSelection => _pageSelection ??= new(this);
}
