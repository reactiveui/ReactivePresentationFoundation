// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.WindowsBase.Tests;

/// <summary>Supplies application-owned resolver callbacks for reference-extension tests.</summary>
public sealed partial class ReferenceTests
{
    /// <summary>The initial application name.</summary>
    private const string TargetName = "target";

    /// <summary>The name installed by a callback.</summary>
    private const string ReplacementName = "replacement";

    /// <summary>The number of independently evaluated lookups in the cache test.</summary>
    private const int RepeatedLookups = 2;

    /// <summary>Fails a scoped contract assertion.</summary>
    /// <param name="condition">Whether the contract holds.</param>
    /// <param name="message">The contract description.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Captures the original exception from a public operation.</summary>
    /// <param name="action">The operation expected to fail.</param>
    /// <returns>The original exception.</returns>
    private static Exception Capture(Action action)
    {
        try
        {
            action();
        }
        catch (Exception error)
        {
            return error;
        }

        throw new InvalidOperationException("The operation unexpectedly succeeded.");
    }

    /// <summary>Implements only the resolver operations consumed by Reference; other routes fail observably.</summary>
    private sealed class Services : IServiceProvider, IXamlNameResolver
    {
        /// <inheritdoc/>
        public event EventHandler? OnNameScopeInitializationComplete
        {
            add => throw new InvalidOperationException("Reference must not subscribe to completion.");
            remove => throw new InvalidOperationException("Reference must not unsubscribe from completion.");
        }

        /// <summary>Gets or sets whether the provider supplies the canonical resolver.</summary>
        public bool Available { get; set; } = true;

        /// <summary>Gets the requested names in call order.</summary>
        public List<string?> ResolvedNames { get; } = [];

        /// <summary>Gets the name lists received by token requests.</summary>
        public List<IEnumerable<string>> TokenNames { get; } = [];

        /// <summary>Gets the requested assignment policies.</summary>
        public List<bool> AssignmentPolicies { get; } = [];

        /// <summary>Gets or sets the callback run while obtaining a service.</summary>
        public Action? GettingService { get; set; }

        /// <summary>Gets or sets the callback providing a resolved object.</summary>
        public Func<string?, object?>? Resolving { get; set; }

        /// <summary>Gets or sets the callback supplying an opaque token.</summary>
        public Func<object?>? CreatingToken { get; set; }

        /// <summary>Gets the number of provider requests.</summary>
        public int ServiceCalls { get; private set; }

        /// <inheritdoc/>
        public bool IsFixupTokenAvailable => throw new InvalidOperationException("Reference must not consult token availability.");

        /// <inheritdoc/>
        public object? GetService(Type serviceType)
        {
            Require(serviceType == typeof(IXamlNameResolver), "Only the canonical resolver service is requested.");
            ServiceCalls++;
            GettingService?.Invoke();
            return Available ? this : null;
        }

        /// <inheritdoc/>
        public object? Resolve(string? name)
        {
            ResolvedNames.Add(name);
            return Resolving?.Invoke(name);
        }

        /// <inheritdoc/>
        public object Resolve(string name, out bool isFullyInitialized) => throw new InvalidOperationException("Unexpected state-tracking overload.");

        /// <inheritdoc/>
        public object? GetFixupToken(IEnumerable<string> names, bool canAssignDirectly)
        {
            TokenNames.Add(names);
            AssignmentPolicies.Add(canAssignDirectly);
            return CreatingToken?.Invoke();
        }

        /// <inheritdoc/>
        public object GetFixupToken(IEnumerable<string> names) => throw new InvalidOperationException("Unexpected default-policy overload.");

        /// <inheritdoc/>
        public IEnumerable<KeyValuePair<string, object>> GetAllNamesAndValuesInScope() => throw new InvalidOperationException("Unexpected enumeration.");
    }

    /// <summary>Exercises the inherited markup extension override slot.</summary>
    private sealed class DerivedReference : Reference
    {
        /// <inheritdoc/>
        public override object ProvideValue(IServiceProvider serviceProvider) => this;
    }
}
