// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Distinguishes runtime collection dispatch from declared collection dispatch.</summary>
public sealed class XamlGetObjectCompletionParityDerivedCollection : XamlGetObjectCompletionParityCollection
{
    /// <summary>Gets the number of calls dispatched through the runtime Add method.</summary>
    public int RuntimeAddCalls { get; private set; }

    /// <summary>Records a call to the runtime method rather than the declared method.</summary>
    /// <param name="item">The item that would be inserted.</param>
    public new void Add(XamlGetObjectCompletionParityLeaf item)
    {
        ArgumentNullException.ThrowIfNull(item);
        RuntimeAddCalls++;
    }
}
