// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.WindowsBase.Tests;

/// <summary>Supplies application-owned name-resolution fixtures.</summary>
public sealed partial class XamlNameResolverTests
{
    /// <summary>Application-specific token, with no framework token semantics implied.</summary>
    /// <param name="names">The unresolved names.</param>
    /// <param name="canAssignDirectly">The requesting consumer's assignment policy.</param>
    private sealed class FixupToken(IEnumerable<string> names, bool canAssignDirectly)
    {
        /// <summary>Gets the names captured by the application provider.</summary>
        public string[] Names { get; } = [.. names];

        /// <summary>Gets the requesting consumer's assignment policy.</summary>
        public bool CanAssignDirectly { get; } = canAssignDirectly;
    }

    /// <summary>An application supplies all scope, initialization and token behavior in this fixture.</summary>
    private sealed class ResolverService : IXamlNameResolver, IServiceProvider
    {
        /// <summary>The application-owned visible objects and their initialization state.</summary>
        private readonly Dictionary<string, (object Value, bool Initialized)> _names = [];

        /// <inheritdoc/>
        public event EventHandler? OnNameScopeInitializationComplete;

        /// <inheritdoc/>
        public bool IsFixupTokenAvailable { get; private set; } = true;

        /// <inheritdoc/>
        public IEnumerable<KeyValuePair<string, object>> GetAllNamesAndValuesInScope()
        {
            foreach (var entry in _names)
            {
                yield return KeyValuePair.Create(entry.Key, entry.Value.Value);
            }
        }

        /// <inheritdoc/>
        public object GetFixupToken(IEnumerable<string> names) => GetFixupToken(names, canAssignDirectly: false);

        /// <inheritdoc/>
        public object GetFixupToken(IEnumerable<string> names, bool canAssignDirectly) => new FixupToken(names, canAssignDirectly);

        /// <inheritdoc/>
        public object? Resolve(string? name) => Resolve(name, out _);

        /// <inheritdoc/>
        public object? Resolve(string? name, out bool isFullyInitialized)
        {
            if (name is not null && _names.TryGetValue(name, out var entry))
            {
                isFullyInitialized = entry.Initialized;
                return entry.Value;
            }

            isFullyInitialized = false;
            return null;
        }

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IXamlNameResolver) ? this : null;

        /// <summary>Publishes or replaces an application-owned name.</summary>
        /// <param name="name">The visible name.</param>
        /// <param name="value">The object to expose.</param>
        /// <param name="initialized">Whether application initialization has completed.</param>
        internal void Register(string name, object value, bool initialized) => _names[name] = (value, initialized);

        /// <summary>Ends this application's token phase and publishes its completion event.</summary>
        internal void Complete()
        {
            IsFixupTokenAvailable = false;
            OnNameScopeInitializationComplete?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Consumes the canonical service supplied by its application context.</summary>
    /// <param name="name">The name to resolve.</param>
    private sealed class ResolveExtension(string name) : MarkupExtension
    {
        /// <inheritdoc/>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            var resolver = serviceProvider.GetService(typeof(IXamlNameResolver)) as IXamlNameResolver
                ?? throw new InvalidOperationException("The application did not provide a name resolver.");
            return resolver.Resolve(name) ?? resolver.GetFixupToken([name], canAssignDirectly: true);
        }
    }
}
