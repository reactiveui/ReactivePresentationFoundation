// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/AutomationElementCollection.cs.
using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents a collection of automation elements.</summary>
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
public class AutomationElementCollection : ICollection
{
    /// <summary>The elements.</summary>
    private readonly List<AutomationElement> _elements;

    /// <summary>Initializes a new instance of the <see cref="AutomationElementCollection"/> class.</summary>
    /// <param name="elements">The elements.</param>
    internal AutomationElementCollection(List<AutomationElement> elements) => _elements = elements;

    /// <summary>Gets the number of elements.</summary>
    public int Count => _elements.Count;

    /// <summary>Gets a value indicating whether access to the collection is synchronized, which it never is.</summary>
    public virtual bool IsSynchronized => false;

    /// <summary>Gets an object to synchronize access to the collection on.</summary>
    public virtual object SyncRoot => this;

    /// <summary>Gets the element at an index.</summary>
    /// <param name="index">The index.</param>
    public AutomationElement this[int index] => _elements[index];

    /// <summary>Copies the elements to an array.</summary>
    /// <param name="array">The array.</param>
    /// <param name="index">The index in the array to start at.</param>
    public virtual void CopyTo(Array array, int index) => ((ICollection)_elements).CopyTo(array, index);

    /// <summary>Copies the elements to an array.</summary>
    /// <param name="array">The array.</param>
    /// <param name="index">The index in the array to start at.</param>
    public void CopyTo(AutomationElement[] array, int index) => _elements.CopyTo(array, index);

    /// <summary>Gets an enumerator over the elements.</summary>
    /// <returns>The enumerator.</returns>
    public IEnumerator GetEnumerator() => _elements.GetEnumerator();
}
