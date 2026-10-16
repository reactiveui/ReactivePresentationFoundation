// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks finite public callbacks without inventing a new authority or recursion policy.</summary>
public sealed partial class TypeExtensionPolicyTests
{
    /// <summary>The service callback's current name is consumed and an outer success installs its returned type.</summary>
    /// <param name="inService">Whether mutation occurs while acquiring the service.</param>
    /// <param name="setName">Whether mutation selects a new name rather than type.</param>
    private static void SuccessfulMutation(bool inService, bool setName)
    {
        var extension = new TypeExtension(OriginalName);
        var provider = new Resolver(typeof(string));
        void Change()
        {
            if (setName)
            {
                extension.TypeName = ChangedName;
            }
            else
            {
                extension.Type = typeof(double);
            }
        }

        provider.Service = _ =>
        {
            if (inService)
            {
                Change();
            }

            return provider;
        };
        provider.Resolution = _ =>
        {
            if (!inService)
            {
                Change();
            }

            return typeof(string);
        };
        Require(ReferenceEquals(extension.ProvideValue(provider), typeof(string)), "The outer call returns its resolver's result after mutation.");
        State(extension, typeof(string), setName ? ChangedName : null);
        var mutationName = setName ? ChangedName : null;
        var requestedName = inService ? mutationName : OriginalName;
        Require(provider.Names.SequenceEqual([requestedName]), "Resolve observes the name at its actual invocation after service acquisition.");
        var later = new Resolver(typeof(int));
        Require(ReferenceEquals(extension.ProvideValue(later), typeof(string)) && later.Services == 0, "The outer result becomes the next call's cache.");
    }

    /// <summary>A nested successful result is replaced by the resumed outer result, with no duplicate callbacks.</summary>
    /// <param name="inService">Whether nesting happens inside service acquisition.</param>
    private static void NestedSuccess(bool inService)
    {
        var extension = new TypeExtension(OriginalName);
        var trace = new List<string>();
        var nested = new Resolver(typeof(int));
        nested.Service = _ =>
        {
            trace.Add(NestedService);
            return nested;
        };
        nested.Resolution = _ =>
        {
            trace.Add(NestedResolve);
            return typeof(int);
        };
        var outer = new Resolver(typeof(string));
        void EnterNested()
        {
            Require(ReferenceEquals(extension.ProvideValue(nested), typeof(int)), "The finite nested call succeeds independently.");
            State(extension, typeof(int), OriginalName);
        }

        outer.Service = _ =>
        {
            trace.Add(OuterService);
            if (inService)
            {
                EnterNested();
            }

            return outer;
        };
        outer.Resolution = _ =>
        {
            trace.Add(OuterResolve);
            if (!inService)
            {
                EnterNested();
            }

            return typeof(string);
        };
        Require(ReferenceEquals(extension.ProvideValue(outer), typeof(string)), "The resumed outer call returns its own successful result.");
        State(extension, typeof(string), OriginalName);
        string[] expected = inService ? [OuterService, NestedService, NestedResolve, OuterResolve] : [OuterService, OuterResolve, NestedService, NestedResolve];
        Require(
            trace.SequenceEqual(expected) && outer.Services == 1 && outer.Resolutions == 1 && nested.Services == 1 && nested.Resolutions == 1,
            "The exact public service/resolve order is retained at each callback stage.");
        Require(ReferenceEquals(extension.ProvideValue(serviceProvider: null), typeof(string)), "The outer result remains cached after nesting.");
    }

    /// <summary>Throwing callbacks preserve their writes; returning null publishes null before failure.</summary>
    /// <param name="inService">Whether the failure originates while acquiring the resolver.</param>
    /// <param name="throws">Whether the callback throws an original exception.</param>
    /// <param name="setName">Whether a resolver changes the name before returning null.</param>
    private static void FailedMutation(bool inService, bool throws, bool setName)
    {
        var extension = new TypeExtension(OriginalName);
        var original = new InvalidOperationException("user callback failure");
        var provider = new Resolver();
        void Change()
        {
            if (setName)
            {
                extension.TypeName = ChangedName;
            }
            else
            {
                extension.Type = typeof(double);
            }
        }

        provider.Service = _ =>
        {
            if (!inService)
            {
                return provider;
            }

            Change();
            return throws ? throw original : null;
        };
        provider.Resolution = _ =>
        {
            Change();
            return throws ? throw original : null;
        };
        var actual = Expect<InvalidOperationException>(() => extension.ProvideValue(provider));
        if (inService || throws)
        {
            Require(!throws || ReferenceEquals(actual, original), "Throwing service/resolver failures keep their original identity.");
            State(extension, typeof(double), null);
            Require(ReferenceEquals(extension.ProvideValue(serviceProvider: null), typeof(double)), "A callback type survives when no resolver result was returned.");
            return;
        }

        State(extension, null, setName ? ChangedName : null);
        if (setName)
        {
            Require(actual.Message.Contains(ChangedName, StringComparison.Ordinal), "Null-result failure refers to the current callback-assigned name.");
            Require(ReferenceEquals(extension.ProvideValue(new Resolver(typeof(int))), typeof(int)), "The surviving changed name resolves on a later call.");
            return;
        }

        _ = Expect<InvalidOperationException>(() => extension.ProvideValue(serviceProvider: null));
        State(extension, null, null);
    }

    /// <summary>An outer null return clears a successful nested cache and allows a later independent retry.</summary>
    private static void NestedThenNull()
    {
        var extension = new TypeExtension(OriginalName);
        var nested = new Resolver(typeof(int));
        var outer = new Resolver
        {
            Resolution = _ =>
            {
                Require(ReferenceEquals(extension.ProvideValue(nested), typeof(int)), "The nested result is genuinely committed before the outer null.");
                State(extension, typeof(int), OriginalName);
                return null;
            },
        };
        _ = Expect<InvalidOperationException>(() => extension.ProvideValue(outer));
        State(extension, null, OriginalName);
        var later = new Resolver(typeof(double));
        Require(
            ReferenceEquals(extension.ProvideValue(later), typeof(double)) && later.Services == 1 && later.Resolutions == 1,
            "The outer null retires the nested cache rather than retaining a successful inner result.");
    }
}
