// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf NameScope.cs and RuntimeIdentifierPropertyAttribute.cs
// at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace System.Windows;

/// <summary>Stores unique XAML name mappings and exposes an attached namescope service.</summary>
[TypeForwardedFrom("PresentationFramework, Version=3.5.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35")]
public class NameScope : INameScopeDictionary
{
    // Match WPF's oblivious public annotations; implementation bodies retain nullable analysis.
#nullable disable annotations
    /// <summary>Identifies the attached namescope property.</summary>
    public static readonly DependencyProperty NameScopeProperty = DependencyProperty.RegisterAttached(
        nameof(NameScope),
        typeof(INameScope),
        typeof(NameScope),
        new(null));
#nullable restore annotations

    /// <summary>The validation error for an incomplete name mapping.</summary>
    private const string NullKeyMessage = "Value cannot be null. Object reference: 'item.Key'.";

    /// <summary>The validation error for an incomplete mapping value.</summary>
    private const string NullValueMessage = "Value cannot be null. Object reference: 'item.Value'.";

    /// <summary>The validation error for an empty registered name.</summary>
    private const string EmptyNameMessage = "Name cannot be an empty string.";

    /// <summary>The lazily allocated name mappings.</summary>
    private HybridDictionary? _names;

    /// <summary>The optional weak framework observers.</summary>
    private Listener? _listeners;

    /// <inheritdoc/>
    public int Count => _names?.Count ?? 0;

    /// <inheritdoc/>
    public bool IsReadOnly => false;

#nullable disable annotations
    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2306", Justification = "WPF NameScope.Keys returns null before storage allocation and after Clear.")]
    public ICollection<string> Keys => _names is null ? null : GetKeySnapshot();

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2306", Justification = "WPF NameScope.Values returns null before storage allocation and after Clear.")]
    public ICollection<object> Values => _names is null ? null : GetValueSnapshot();
#nullable restore annotations

    /// <inheritdoc/>
#nullable disable annotations
    public object this[string key]
#nullable restore annotations
    {
        get
        {
            ArgumentNullException.ThrowIfNull(key);
            return FindName(key)!;
        }

        set
        {
            ArgumentNullException.ThrowIfNull(key);
            ArgumentNullException.ThrowIfNull(value);
            RegisterName(key, value);
        }
    }

    /// <summary>Gets the namescope attached directly to an object.</summary>
    /// <param name="dependencyObject">The namescope owner.</param>
    /// <returns>The attached namescope, or null when none is attached.</returns>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
#nullable disable annotations
    public static INameScope GetNameScope(DependencyObject dependencyObject)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);
        return (INameScope?)dependencyObject.GetValue(NameScopeProperty);
    }

    /// <summary>Attaches a namescope to an object.</summary>
    /// <param name="dependencyObject">The namescope owner.</param>
    /// <param name="value">The scope, or null to remove the attached scope.</param>
#nullable disable annotations
    public static void SetNameScope(DependencyObject dependencyObject, INameScope value)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);
        dependencyObject.SetValue(NameScopeProperty, value);
    }

    /// <inheritdoc/>
#nullable disable annotations
    public object FindName(string name)
#nullable restore annotations
        => string.IsNullOrEmpty(name) || _names is null ? null : _names[name];

    /// <inheritdoc/>
#nullable disable annotations
    public void RegisterName(string name, object scopedElement)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(scopedElement);
        if (name.Length == 0)
        {
            throw new ArgumentException(EmptyNameMessage);
        }

        if (!IsValidIdentifier(name))
        {
            throw new ArgumentException($"'{name}' name is not valid for identifier.");
        }

        if (_names is null || _names[name] is not { } existing)
        {
            _names ??= new();
            _names[name] = scopedElement;
            NotifyChanged();
            return;
        }

        if (ReferenceEquals(existing, scopedElement))
        {
            return;
        }

        throw new ArgumentException($"Cannot register duplicate Name '{name}' in this scope.");
    }

    /// <inheritdoc/>
#nullable disable annotations
    public void UnregisterName(string name)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(name);
        if (name.Length == 0)
        {
            throw new ArgumentException(EmptyNameMessage);
        }

        if (Remove(name))
        {
            return;
        }

        throw new ArgumentException($"'{name}' Name is not found.");
    }

    /// <inheritdoc/>
#nullable disable annotations
    public void Add(string key, object value)
    {
        ArgumentNullException.ThrowIfNull(key);
        RegisterName(key, value);
    }
#nullable restore annotations

    /// <inheritdoc/>
#nullable disable annotations
    public void Add(KeyValuePair<string, object> item)
#nullable restore annotations
    {
        if (item.Key is null)
        {
            throw new ArgumentException(NullKeyMessage, nameof(item));
        }

        if (item.Value is null)
        {
            throw new ArgumentException(NullValueMessage, nameof(item));
        }

        RegisterName(item.Key, item.Value);
    }

    /// <inheritdoc/>
#nullable disable annotations
    public bool ContainsKey(string key)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(key);
        return FindName(key) is not null;
    }

    /// <inheritdoc/>
#nullable disable annotations
    public bool TryGetValue(string key, out object value)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(key);
        if (_names?[key] is { } found)
        {
            value = found;
            return true;
        }

        value = null!;
        return false;
    }

    /// <inheritdoc/>
#nullable disable annotations
    public bool Contains(KeyValuePair<string, object> item)
#nullable restore annotations
    {
        if (item.Key is null)
        {
            throw new ArgumentException(NullKeyMessage, nameof(item));
        }

        return ContainsKey(item.Key);
    }

    /// <inheritdoc/>
#nullable disable annotations
    public bool Remove(string key)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(key);
        if (!ContainsKey(key))
        {
            return false;
        }

        _names!.Remove(key);
        NotifyChanged();
        return true;
    }

    /// <inheritdoc/>
#nullable disable annotations
    public bool Remove(KeyValuePair<string, object> item)
#nullable restore annotations
    {
        if (!Contains(item))
        {
            return false;
        }

        if (!ReferenceEquals(item.Value, this[item.Key]))
        {
            return false;
        }

        return Remove(item.Key);
    }

    /// <inheritdoc/>
    public void Clear()
    {
        if (_names is null)
        {
            return;
        }

        if (_names.Count == 0)
        {
            _names = null;
            return;
        }

        _names = null;
        NotifyChanged();
    }

    /// <inheritdoc/>
#nullable disable annotations
    public void CopyTo(KeyValuePair<string, object>[] array, int arrayIndex)
#nullable restore annotations
    {
        if (_names is null)
        {
            return;
        }

        foreach (DictionaryEntry entry in _names)
        {
            array[arrayIndex] = new((string)entry.Key, entry.Value!);
            arrayIndex++;
        }
    }

    /// <inheritdoc/>
    IEnumerator<KeyValuePair<string, object>> IEnumerable<KeyValuePair<string, object>>.GetEnumerator() => GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<KeyValuePair<string, object>>)this).GetEnumerator();

    /// <summary>Observes changes without retaining the listener's owner.</summary>
    /// <param name="handler">The listener held alive by its owner.</param>
    internal void AddChangedListener(EventHandler handler)
    {
        PruneListeners();
        _listeners = new(handler, _listeners);
    }

    /// <summary>Detaches a framework observer.</summary>
    /// <param name="handler">The listener to detach.</param>
    internal void RemoveChangedListener(EventHandler handler)
    {
        for (var current = _listeners; current is not null; current = current.Next)
        {
            if (current.Handler.TryGetTarget(out var target) && target == handler)
            {
                current.Handler.SetTarget(null!);
            }
        }

        PruneListeners();
    }

    /// <summary>Checks the XAML identifier grammar used by WPF name scopes.</summary>
    /// <param name="name">The nonempty identifier.</param>
    /// <returns>Whether every character belongs to the permitted Unicode categories.</returns>
    private static bool IsValidIdentifier(string name)
    {
        if (!IsIdentifierStart(name[0]))
        {
            return false;
        }

        foreach (var character in name.AsSpan(1))
        {
            if (!IsIdentifierPart(character))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks the allowed initial character categories.</summary>
    /// <param name="character">The character to check.</param>
    /// <returns>Whether the character is an underscore or a permitted Unicode letter category.</returns>
    private static bool IsIdentifierStart(char character)
    {
        if (character == '_')
        {
            return true;
        }

        return char.GetUnicodeCategory(character) is UnicodeCategory.UppercaseLetter
            or UnicodeCategory.LowercaseLetter
            or UnicodeCategory.TitlecaseLetter
            or UnicodeCategory.OtherLetter
            or UnicodeCategory.LetterNumber;
    }

    /// <summary>Checks allowed subsequent character categories.</summary>
    /// <param name="character">The character to check.</param>
    /// <returns>Whether the character is an underscore or a permitted Unicode mark, letter, or digit.</returns>
    private static bool IsIdentifierPart(char character)
    {
        if (character == '_')
        {
            return true;
        }

        return char.GetUnicodeCategory(character) is UnicodeCategory.UppercaseLetter
            or UnicodeCategory.LowercaseLetter
            or UnicodeCategory.TitlecaseLetter
            or UnicodeCategory.OtherLetter
            or UnicodeCategory.LetterNumber
            or UnicodeCategory.NonSpacingMark
            or UnicodeCategory.SpacingCombiningMark
            or UnicodeCategory.ModifierLetter
            or UnicodeCategory.DecimalDigitNumber;
    }

    /// <summary>Creates a mapping enumerator over the current namescope storage.</summary>
    /// <returns>The namescope mapping enumerator.</returns>
    private NameScopeEnumerator GetEnumerator() => new(_names);

    /// <summary>Copies keys into a snapshot in the underlying namescope enumeration order.</summary>
    /// <returns>A mutable key snapshot.</returns>
    private List<string> GetKeySnapshot()
    {
        var keys = new List<string>();
        foreach (DictionaryEntry entry in _names!)
        {
            keys.Add((string)entry.Key);
        }

        return keys;
    }

    /// <summary>Copies values into a snapshot in the underlying namescope enumeration order.</summary>
    /// <returns>A mutable value snapshot.</returns>
    private List<object> GetValueSnapshot()
    {
        var values = new List<object>();
        foreach (DictionaryEntry entry in _names!)
        {
            values.Add(entry.Value!);
        }

        return values;
    }

    /// <summary>Publishes a committed mapping change without allocating a listener snapshot.</summary>
    private void NotifyChanged()
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        for (var current = _listeners; current is not null;)
        {
            var next = current.Next;
            if (current.Handler.TryGetTarget(out var handler))
            {
                try
                {
                    handler(this, EventArgs.Empty);
                }
                catch (Exception error)
                {
                    failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error);
                }
            }

            current = next;
        }

        PruneListeners();
        failure?.Throw();
    }

    /// <summary>Removes dead weak listener nodes.</summary>
    private void PruneListeners()
    {
        Listener? previous = null;
        for (var current = _listeners; current is not null; current = current.Next)
        {
            if (current.Handler.TryGetTarget(out _))
            {
                previous = current;
            }
            else if (previous is null)
            {
                _listeners = current.Next;
            }
            else
            {
                previous.Next = current.Next;
            }
        }
    }

    /// <summary>Adapts the non-generic namescope storage enumerator to key-value pairs.</summary>
    private sealed class NameScopeEnumerator : IEnumerator<KeyValuePair<string, object>>
    {
        /// <summary>The underlying dictionary enumerator, or null for an unallocated scope.</summary>
        private readonly IDictionaryEnumerator? _enumerator;

        /// <summary>Initializes a new instance of the <see cref="NameScopeEnumerator"/> class.</summary>
        /// <param name="names">The map to enumerate, if allocated.</param>
        internal NameScopeEnumerator(HybridDictionary? names)
        {
            _enumerator = names?.GetEnumerator();
        }

        /// <inheritdoc/>
        public KeyValuePair<string, object> Current => _enumerator is null
            ? default
            : new((string)_enumerator.Key, _enumerator.Value!);

        /// <inheritdoc/>
        object IEnumerator.Current => Current;

        /// <inheritdoc/>
        public bool MoveNext() => _enumerator?.MoveNext() ?? false;

        /// <inheritdoc/>
        public void Reset() => _enumerator?.Reset();

        /// <inheritdoc/>
        public void Dispose()
        {
        }
    }

    /// <summary>Links a weak observer without retaining its owning framework element.</summary>
    /// <param name="handler">The observer delegate.</param>
    /// <param name="next">The previous head.</param>
    private sealed class Listener(EventHandler handler, Listener? next)
    {
        /// <summary>Gets the weak observer delegate.</summary>
        internal WeakReference<EventHandler> Handler { get; } = new(handler);

        /// <summary>Gets or sets the next observer node.</summary>
        internal Listener? Next { get; set; } = next;
    }
}
