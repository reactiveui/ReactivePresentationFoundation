// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks source-derived WPF namespace enumeration lookup order.</summary>
/// <remarks>Native WPF execution was not performed.</remarks>
public sealed class XmlNamespaceMappingEnumerationParityTests
{
    /// <summary>The user namespace prefix.</summary>
    private const string UserPrefix = "user";

    /// <summary>The user namespace URI.</summary>
    private const string UserUri = "urn:user";

    /// <summary>Both enumerator interfaces skip reserved prefixes before virtual lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReservedPrefixesAreNeverLookedUp()
    {
        var mappings = new LookupProbe();
        mappings.AddNamespace(UserPrefix, UserUri);
        mappings.Observe = true;
        var untyped = new List<string>();
        foreach (XmlNamespaceMapping mapping in (IEnumerable)mappings)
        {
            untyped.Add(mapping.Prefix);
        }

        var firstTrace = mappings.Trace;
        mappings.ResetTrace();
        var typed = new List<string>();
        foreach (var mapping in (IEnumerable<XmlNamespaceMapping>)mappings)
        {
            typed.Add(mapping.Prefix);
        }

        var secondTrace = mappings.Trace;
        await Assert.That(string.Join(",", untyped)).IsEqualTo(UserPrefix);
        await Assert.That(string.Join(",", typed)).IsEqualTo(UserPrefix);
        await Assert.That(firstTrace).IsEqualTo("|user");
        await Assert.That(secondTrace).IsEqualTo(firstTrace);
    }

    /// <summary>A reassigned default namespace remains visible through both lookup and enumeration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReassignedDefaultNamespaceIsIncluded()
    {
        var mappings = new LookupProbe();
        mappings.AddNamespace(string.Empty, UserUri);
        mappings.Observe = true;
        var enumerator = ((IEnumerable<XmlNamespaceMapping>)mappings).GetEnumerator();
        var found = enumerator.MoveNext();
        var mapping = found ? enumerator.Current : null;
        var more = enumerator.MoveNext();
        var trace = mappings.Trace;
        enumerator.Dispose();

        await Assert.That(found).IsTrue();
        await Assert.That(mapping?.Prefix).IsEqualTo(string.Empty);
        await Assert.That(mapping?.Uri.OriginalString).IsEqualTo(UserUri);
        await Assert.That(more).IsFalse();
        await Assert.That(trace).IsEqualTo(string.Empty);
    }

    /// <summary>Failures for an ordinary namespace still propagate from virtual lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UserLookupFailurePropagates()
    {
        var mappings = new LookupProbe();
        mappings.AddNamespace(UserPrefix, UserUri);
        var expected = new InvalidOperationException("Lookup failed.");
        mappings.Failure = expected;
        mappings.Observe = true;
        var enumerator = ((IEnumerable<XmlNamespaceMapping>)mappings).GetEnumerator();
        var failure = CaptureFailure(() =>
        {
            while (enumerator.MoveNext())
            {
                _ = enumerator.Current;
            }
        });
        var trace = mappings.Trace;
        enumerator.Dispose();

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(trace).IsEqualTo("|user");
    }

    /// <summary>Captures a synchronous virtual lookup failure.</summary>
    /// <param name="action">The enumeration to invoke.</param>
    /// <returns>The observed failure, or null on success.</returns>
    private static Exception? CaptureFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Records namespace lookups and rejects any reserved-prefix call.</summary>
    private sealed class LookupProbe : XmlNamespaceMappingCollection
    {
        /// <summary>The ordered names passed to the lookup override.</summary>
        private readonly List<string> _lookups = [];

        /// <summary>Gets or sets whether lookups are observed.</summary>
        internal bool Observe { get; set; }

        /// <summary>Gets or sets the failure to throw for the user prefix.</summary>
        internal Exception? Failure { get; set; }

        /// <summary>Gets the ordered lookup trace.</summary>
        internal string Trace => string.Join("|", _lookups);

        /// <inheritdoc/>
        public override string? LookupNamespace(string prefix)
        {
            if (Observe)
            {
                _lookups.Add(prefix);
                if (prefix is "xml" or "xmlns")
                {
                    throw new InvalidOperationException("Reserved prefix was looked up.");
                }

                if (prefix == UserPrefix && Failure is { } failure)
                {
                    throw failure;
                }
            }

            return base.LookupNamespace(prefix);
        }

        /// <summary>Clears previously observed lookups.</summary>
        internal void ResetTrace() => _lookups.Clear();
    }
}
