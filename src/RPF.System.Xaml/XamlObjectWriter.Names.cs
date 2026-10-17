// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.Windows.Markup;

namespace System.Xaml;

/// <summary>Registers object names and completes assignments that require forward references.</summary>
public partial class XamlObjectWriter
{
    /// <summary>Resolves a name and reports whether its object completed initialization.</summary>
    /// <param name="name">The requested name.</param>
    /// <param name="allowUninitialized">Whether an active object can be returned.</param>
    /// <param name="initialized">Receives whether the resolved object finished initialization.</param>
    /// <returns>The resolved object permitted by the requested initialization policy.</returns>
    private object ResolveName(string name, bool allowUninitialized, out bool initialized)
    {
        var value = _nameScope.FindName(name);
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
        foreach (var fixup in _fixups.ToArray())
        {
            if (!final && !AreNamesRegistered(fixup.Names))
            {
                continue;
            }

            var values = new object[fixup.Names.Length];
            var unresolved = false;
            for (var index = 0; index < fixup.Names.Length; index++)
            {
                values[index] = ResolveName(fixup.Names[index], final, out _);
                unresolved |= values[index] is null;
            }

            if (unresolved)
            {
                if (final)
                {
                    throw WriterError($"Unresolved reference '{string.Join(", ", fixup.Names)}'.");
                }

                continue;
            }

            var value = fixup.Direct ? values[0] : fixup.Extension?.ProvideValue(fixup.Provider);
            AssignMember(fixup.Target, fixup.Member, value, fixup.Key);
            _ = _fixups.Remove(fixup);
        }
    }

    /// <summary>Checks registrations in the order requested by a fixup.</summary>
    /// <param name="names">The required names.</param>
    /// <returns>Whether every name is registered locally.</returns>
    private bool AreNamesRegistered(string[] names)
    {
        foreach (var name in names)
        {
            if (!_nameScope.Contains(name))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Combines writer registrations with an optional external name scope.</summary>
    private sealed class WriterNameScope : INameScope
    {
        /// <summary>The caller's optional external name scope.</summary>
        private readonly INameScope _external;

        /// <summary>Whether registrations also update the external scope.</summary>
        private readonly bool _registerExternal;

        /// <summary>The names registered in this writer's current graph.</summary>
        private readonly Dictionary<string, object> _names = [with(comparer: StringComparer.Ordinal)];

        /// <summary>Initializes a new instance of the <see cref="WriterNameScope"/> class.</summary>
        /// <param name="external">The caller's external name scope.</param>
        /// <param name="registerExternal">Whether registrations update the external scope.</param>
        internal WriterNameScope(INameScope external, bool registerExternal)
        {
            _external = external;
            _registerExternal = registerExternal;
        }

        /// <summary>Gets the names registered by this writer.</summary>
        internal IEnumerable<KeyValuePair<string, object>> Entries => _names;

        /// <inheritdoc/>
        public object FindName(string name)
        {
            if (_registerExternal)
            {
                var external = _external?.FindName(name);
                if (external is not null)
                {
                    return external;
                }
            }

            if (_names.TryGetValue(name, out var value))
            {
                return value;
            }

            return _registerExternal ? null : _external?.FindName(name);
        }

        /// <inheritdoc/>
        public void RegisterName(string name, object scopedElement)
        {
            ArgumentNullException.ThrowIfNull(name);
            ArgumentNullException.ThrowIfNull(scopedElement);
            if (_names.TryGetValue(name, out var prior) && !ReferenceEquals(prior, scopedElement))
            {
                throw new ArgumentException($"The name '{name}' is already registered.", nameof(name));
            }

            _names[name] = scopedElement;
            if (!_registerExternal)
            {
                return;
            }

            _external?.RegisterName(name, scopedElement);
        }

        /// <inheritdoc/>
        public void UnregisterName(string name)
        {
            _ = _names.Remove(name);
            if (!_registerExternal)
            {
                return;
            }

            _external?.UnregisterName(name);
        }

        /// <summary>Checks whether this writer registered a name.</summary>
        /// <param name="name">The name to inspect.</param>
        /// <returns>Whether the name has a local registration.</returns>
        internal bool Contains(string name) => _names.ContainsKey(name);

        /// <summary>Removes registrations retained by this writer.</summary>
        internal void Clear() => _names.Clear();
    }
}
