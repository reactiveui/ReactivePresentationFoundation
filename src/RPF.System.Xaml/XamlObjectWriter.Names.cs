// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Name scope completion and adapter behavior adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
#nullable disable
using System.Windows.Markup;

namespace System.Xaml;

/// <summary>Registers object names and completes assignments that require forward references.</summary>
public partial class XamlObjectWriter
{
    /// <summary>Gets the scope visible to services after the live root is popped.</summary>
    private WriterNameScope ServiceNameScope => _scopeDepth == 0 ? _externalNameScope : _nameScope;

    /// <summary>Resolves a name and reports whether its object completed initialization.</summary>
    /// <param name="name">The requested name.</param>
    /// <param name="allowUninitialized">Whether an active object can be returned.</param>
    /// <param name="initialized">Receives whether the resolved object finished initialization.</param>
    /// <param name="scope">The service scope, or null for the current graph.</param>
    /// <returns>The resolved object permitted by the requested initialization policy.</returns>
    private object ResolveName(string name, bool allowUninitialized, out bool initialized, WriterNameScope scope = null)
    {
        var value = (scope ?? _nameScope).Resolve(name);
        initialized = value is not null;
        if (initialized)
        {
            foreach (var frame in _frames)
            {
                if (ReferenceEquals(frame.Instance, value) && !frame.Initialized)
                {
                    initialized = false;
                    break;
                }
            }
        }

        return initialized || allowUninitialized ? value : null;
    }

    /// <summary>Completes available name assignments and rejects final unresolved references.</summary>
    /// <param name="final">Whether graph completion requires every reference to resolve.</param>
    private void ResolveFixups(bool final)
    {
        if (final)
        {
            CompleteDirectFixups();
        }

        foreach (var fixup in _fixups.ToArray())
        {
            if (!final && !AreFixupNamesInitialized(fixup))
            {
                continue;
            }

            if (final)
            {
                _ = _fixups.Remove(fixup);
                if (fixup.Provider is WriterServiceProvider provider)
                {
                    provider.CompleteNameResolution();
                }
            }

            var value = fixup.Direct ? fixup.Scope.Resolve(fixup.Names[0]) : fixup.Extension?.ProvideValue(fixup.Provider);
            AssignResolvedFixup(fixup, value);
            _ = _fixups.Remove(fixup);
        }

        FlushPendingCollectionAdds(final);
    }

    /// <summary>Drains simple references before reporting unresolved names at graph completion.</summary>
    private void CompleteDirectFixups()
    {
        List<string> unresolved = new();
        foreach (var fixup in _fixups.ToArray())
        {
            if (!fixup.Direct)
            {
                continue;
            }

            // Native graph enumeration removes each simple dependency before yielding it.
            _ = _fixups.Remove(fixup);
            var value = fixup.Scope.Resolve(fixup.Names[0]);
            if (value is null)
            {
                unresolved.AddRange(fixup.Names);
                continue;
            }

            if (unresolved.Count != 0)
            {
                continue;
            }

            AssignResolvedFixup(fixup, value);
        }

        if (unresolved.Count == 0)
        {
            return;
        }

        throw WriterError($"Unresolved reference '{string.Join(", ", unresolved)}'.");
    }

    /// <summary>Updates a queued slot or applies a resolved ordinary member.</summary>
    /// <param name="fixup">The assignment token.</param>
    /// <param name="value">The resolved value.</param>
    private void AssignResolvedFixup(NameFixup fixup, object value)
    {
        if (fixup.PendingAdd is not { } pending)
        {
            AssignMember(fixup.Target, fixup.Member, value, fixup.Key);
            return;
        }

        if (fixup.Member == XamlLanguage.Key)
        {
            pending.ResolveKey(value);
        }
        else
        {
            pending.ResolveValue(value);
        }
    }

    /// <summary>Checks whether the names captured by a token can resolve before completion.</summary>
    /// <param name="fixup">The token retaining its original scope identities.</param>
    /// <returns>Whether all requested names have initialized values.</returns>
    private bool AreFixupNamesInitialized(NameFixup fixup)
    {
        foreach (var name in fixup.Names)
        {
            if (ResolveName(name, false, out _, fixup.Scope) is null)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Creates a graph scope while preserving the provided scope's adapter identity.</summary>
    /// <returns>The private graph scope or the shared registration scope.</returns>
    private WriterNameScope CreateGraphNameScope() => _settings.RegisterNamesOnExternalNamescope
        ? _externalNameScope
        : new(_externalNameScope, false);

    /// <summary>Captures the current scope references for one event registration.</summary>
    /// <param name="handler">The subscribed callback.</param>
    /// <param name="scope">The live or saved scope visible to the subscribing provider.</param>
    private void AddNameScopeCompletionSubscriber(EventHandler handler, WriterNameScope scope) =>
        (_scopeCompleteSubscribers ??= new()).Add(new(handler, scope));

    /// <summary>Removes the first matching registration independently of its service provider.</summary>
    /// <param name="handler">The callback to remove.</param>
    private void RemoveNameScopeCompletionSubscriber(EventHandler handler)
    {
        var subscriber = _scopeCompleteSubscribers.Find(candidate => candidate.Handler == handler);
        if (subscriber is null)
        {
            return;
        }

        _ = _scopeCompleteSubscribers.Remove(subscriber);
    }

    /// <summary>Notifies the retained registrations after successful graph completion.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1022", Justification = "WPF allocates fresh EventArgs for each completion wave and shares that instance only within the wave.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1204", Justification = "WPF allocates fresh EventArgs for each completion wave and shares that instance only within the wave.")]
    private void RaiseNameScopeCompletion()
    {
        if (_scopeCompleteSubscribers is null)
        {
            return;
        }

        var args = new EventArgs();
        foreach (var subscriber in _scopeCompleteSubscribers)
        {
            subscriber.Handler(new CompletedNameResolver(subscriber.Scope), args);
        }
    }

    /// <summary>Resolves completed names through captured scopes independently of writer progress.</summary>
    private sealed class CompletedNameResolver : IXamlNameResolver
    {
        /// <summary>The live scope references captured by a single registration.</summary>
        private readonly WriterNameScope _scope;

        /// <summary>Initializes a new instance of the <see cref="CompletedNameResolver"/> class.</summary>
        /// <param name="scope">The captured completed scope.</param>
        internal CompletedNameResolver(WriterNameScope scope) => _scope = scope;

        /// <inheritdoc/>
        public event EventHandler OnNameScopeInitializationComplete
        {
            add
            {
            }

            remove
            {
            }
        }

        /// <inheritdoc/>
        public bool IsFixupTokenAvailable => false;

        /// <inheritdoc/>
        public object GetFixupToken(IEnumerable<string> names) => null;

        /// <inheritdoc/>
        public object GetFixupToken(IEnumerable<string> names, bool canAssignDirectly) => null;

        /// <inheritdoc/>
        public object Resolve(string name) => _scope.Resolve(name);

        /// <inheritdoc/>
        public object Resolve(string name, out bool isFullyInitialized)
        {
            var value = Resolve(name);
            isFullyInitialized = value is not null;
            return value;
        }

        /// <inheritdoc/>
        public IEnumerable<KeyValuePair<string, object>> GetAllNamesAndValuesInScope() => _scope.Entries;
    }

    /// <summary>Combines graph registrations with a persistent external scope adapter.</summary>
    private sealed class WriterNameScope : INameScope
    {
        /// <summary>The enclosing graph scope or the caller's provided scope.</summary>
        private readonly INameScope _external;

        /// <summary>Whether this scope delegates its registrations to the provided scope.</summary>
        private readonly bool _registerExternal;

        /// <summary>The names belonging to a private graph scope.</summary>
        private readonly Dictionary<string, object> _names = [with(comparer: StringComparer.Ordinal)];

        /// <summary>The registrations tracked by an adapter for a plain name scope.</summary>
        private readonly List<string> _registeredNames = new();

        /// <summary>Initializes a new instance of the <see cref="WriterNameScope"/> class.</summary>
        /// <param name="external">The enclosing graph scope or provided external scope.</param>
        /// <param name="registerExternal">Whether registrations delegate to the provided scope.</param>
        internal WriterNameScope(INameScope external, bool registerExternal)
        {
            _external = external;
            _registerExternal = registerExternal;
        }

        /// <summary>Gets the native dictionary identity when the provided scope already implements it.</summary>
        internal INameScope RootScope => _registerExternal && _external is INameScopeDictionary ? _external : this;

        /// <summary>Gets a nearest-first snapshot of the currently visible names.</summary>
        internal IEnumerable<KeyValuePair<string, object>> Entries
        {
            get
            {
                List<KeyValuePair<string, object>> entries = new();
                HashSet<string> names = [with(comparer: StringComparer.Ordinal)];
                foreach (var pair in EnumerateEntries())
                {
                    if (names.Add(pair.Key))
                    {
                        entries.Add(pair);
                    }
                }

                return entries;
            }
        }

        /// <inheritdoc/>
        public object FindName(string name)
        {
            if (_registerExternal)
            {
                if (_external is not INameScopeDictionary)
                {
                    ValidateAdapterName(name);
                }

                return _external.FindName(name);
            }

            return !string.IsNullOrEmpty(name) && _names.TryGetValue(name, out var value) ? value : null;
        }

        /// <inheritdoc/>
        public void RegisterName(string name, object scopedElement)
        {
            if (_registerExternal)
            {
                if (_external is not INameScopeDictionary)
                {
                    ArgumentNullException.ThrowIfNull(name);
                    ArgumentNullException.ThrowIfNull(scopedElement);
                    ValidateAdapterName(name);
                    if (!IsValidRegistrationName(name))
                    {
                        throw new ArgumentException($"'{name}' name is not valid for identifier.");
                    }

                    _registeredNames.Add(name);
                }

                _external.RegisterName(name, scopedElement);
                return;
            }

            ArgumentNullException.ThrowIfNull(name);
            ArgumentNullException.ThrowIfNull(scopedElement);
            if (_names.TryGetValue(name, out var prior) && !ReferenceEquals(prior, scopedElement))
            {
                throw new ArgumentException($"The name '{name}' is already registered.", nameof(name));
            }

            _names[name] = scopedElement;
        }

        /// <inheritdoc/>
        public void UnregisterName(string name)
        {
            if (_registerExternal)
            {
                if (_external is not INameScopeDictionary)
                {
                    ValidateAdapterName(name);
                }

                _external.UnregisterName(name);
                _ = _registeredNames.Remove(name);
                return;
            }

            _ = _names.Remove(name);
        }

        /// <summary>Resolves a name through this scope and its enclosing scope.</summary>
        /// <param name="name">The requested name.</param>
        /// <returns>The nearest available named value.</returns>
        internal object Resolve(string name) => FindName(name) ?? (_external is WriterNameScope scope ? scope.Resolve(name) : null);

        /// <summary>Checks registrations before attempting an early fixup.</summary>
        /// <param name="name">The required name.</param>
        /// <returns>Whether this graph registered the name.</returns>
        internal bool Contains(string name) => _registerExternal ? _external.FindName(name) is not null : _names.ContainsKey(name);

        /// <summary>Validates lookup and removal names before consulting a plain external scope.</summary>
        /// <param name="name">The requested name.</param>
        private static void ValidateAdapterName(string name)
        {
            ArgumentNullException.ThrowIfNull(name);
            if (name.Length != 0)
            {
                return;
            }

            throw new ArgumentException("Name cannot be an empty string.");
        }

        /// <summary>Checks the canonical UTF-16 identifier grammar used for scope registrations.</summary>
        /// <param name="name">The nonempty candidate name.</param>
        /// <returns>Whether every character is permitted at its position.</returns>
        private static bool IsValidRegistrationName(string name)
        {
            for (var index = 0; index < name.Length; index++)
            {
                var category = char.GetUnicodeCategory(name[index]);
                var startsIdentifier = IsIdentifierStart(name[index], category);
                var extendsIdentifier = IsIdentifierExtension(category);
                if (!startsIdentifier && (index == 0 || !extendsIdentifier))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Checks the categories permitted at the beginning of an identifier.</summary>
        /// <param name="character">The UTF-16 character.</param>
        /// <param name="category">The character's Unicode category.</param>
        /// <returns>Whether the character starts a name.</returns>
        private static bool IsIdentifierStart(char character, System.Globalization.UnicodeCategory category) => character == '_' || category is
            System.Globalization.UnicodeCategory.UppercaseLetter or
            System.Globalization.UnicodeCategory.LowercaseLetter or
            System.Globalization.UnicodeCategory.TitlecaseLetter or
            System.Globalization.UnicodeCategory.OtherLetter or
            System.Globalization.UnicodeCategory.LetterNumber;

        /// <summary>Checks the additional categories permitted after the first character.</summary>
        /// <param name="category">The character's Unicode category.</param>
        /// <returns>Whether the character extends a name.</returns>
        private static bool IsIdentifierExtension(System.Globalization.UnicodeCategory category) => category is
            System.Globalization.UnicodeCategory.NonSpacingMark or
            System.Globalization.UnicodeCategory.SpacingCombiningMark or
            System.Globalization.UnicodeCategory.ModifierLetter or
            System.Globalization.UnicodeCategory.DecimalDigitNumber;

        /// <summary>Enumerates dictionaries in scope order without flattening their identities.</summary>
        /// <returns>The live values visible in each dictionary.</returns>
        private IEnumerable<KeyValuePair<string, object>> EnumerateEntries()
        {
            if (_registerExternal)
            {
                if (_external is INameScopeDictionary dictionary)
                {
                    foreach (var pair in dictionary)
                    {
                        yield return pair;
                    }
                }
                else
                {
                    foreach (var name in _registeredNames)
                    {
                        yield return new(name, _external.FindName(name));
                    }
                }

                yield break;
            }

            foreach (var pair in _names)
            {
                yield return pair;
            }

            if (_external is WriterNameScope scope)
            {
                foreach (var pair in scope.Entries)
                {
                    yield return pair;
                }
            }
        }
    }

    /// <summary>Retains a registration's callback and live scope references.</summary>
    /// <param name="Handler">The callback subscribed through a writer service.</param>
    /// <param name="Scope">The graph scope visible when the callback was registered.</param>
    private sealed record NameScopeCompletionSubscriber(EventHandler Handler, WriterNameScope Scope);
}
