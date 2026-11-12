// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the cache request.</summary>
public sealed class CacheRequest
{
    /// <summary>Gets the current.</summary>
    public static CacheRequest Current { get; } = new();

    /// <summary>Gets or sets the automation element mode.</summary>
    public AutomationElementMode AutomationElementMode { get; set; }

    /// <summary>Gets or sets the tree filter.</summary>
    public Condition TreeFilter { get; set; }

    /// <summary>Gets or sets the tree scope.</summary>
    public TreeScope TreeScope { get; set; }

    /// <summary>Performs the activate operation.</summary>
    /// <returns>The i disposable.</returns>
    public IDisposable Activate() => throw new NotSupportedException("CacheRequest.Activate is not implemented by RPF yet.");

    /// <summary>Performs the add operation.</summary>
    /// <param name="pattern">The pattern.</param>
    public void Add(AutomationPattern pattern) => throw new NotSupportedException("CacheRequest.Add is not implemented by RPF yet.");

    /// <summary>Performs the add operation.</summary>
    /// <param name="property">The property.</param>
    public void Add(AutomationProperty property) => throw new NotSupportedException("CacheRequest.Add is not implemented by RPF yet.");

    /// <summary>Performs the clone operation.</summary>
    /// <returns>The cache request.</returns>
    public CacheRequest Clone() => throw new NotSupportedException("CacheRequest.Clone is not implemented by RPF yet.");

    /// <summary>Performs the pop operation.</summary>
    public void Pop() => throw new NotSupportedException("CacheRequest.Pop is not implemented by RPF yet.");

    /// <summary>Performs the push operation.</summary>
    public void Push() => throw new NotSupportedException("CacheRequest.Push is not implemented by RPF yet.");
}
