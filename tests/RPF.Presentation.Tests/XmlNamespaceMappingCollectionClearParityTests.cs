// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF source-derived snapshot sequence for clearing XML namespace mappings.</summary>
/// <remarks>Native WPF execution was not performed.</remarks>
public sealed class XmlNamespaceMappingCollectionClearParityTests
{
    /// <summary>The first mapping prefix.</summary>
    private const string First = "first";

    /// <summary>The second mapping prefix.</summary>
    private const string Second = "second";

    /// <summary>The first namespace URI.</summary>
    private const string FirstUri = "urn:first";

    /// <summary>The second namespace URI.</summary>
    private const string SecondUri = "urn:second";

    /// <summary>The first traversal ordinal.</summary>
    private const int FirstPass = 1;

    /// <summary>The trace ending when the second traversal starts.</summary>
    private const string CopyStarted = "begin:1|end:1|begin:2";

    /// <summary>The trace ending after both traversals finish.</summary>
    private const string CopyCompleted = "begin:1|end:1|begin:2|end:2";

    /// <summary>The trace for removing the first entry.</summary>
    private const string FirstRemoved = "|remove:first:urn:first";

    /// <summary>Ordinary mappings are removed and built-in namespace bindings remain.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearRemovesMappingsAndRetainsBuiltIns()
    {
        var mappings = new XmlNamespaceMappingCollection();
        mappings.AddNamespace(First, FirstUri);
        mappings.AddNamespace(Second, SecondUri);
        var xml = mappings.LookupNamespace("xml");
        var xmlns = mappings.LookupNamespace("xmlns");
        mappings.Clear();
        var remainingFirst = mappings.LookupNamespace(First);
        var remainingSecond = mappings.LookupNamespace(Second);
        var remainingXml = mappings.LookupNamespace("xml");
        var remainingXmlns = mappings.LookupNamespace("xmlns");

        await Assert.That(remainingFirst).IsNull();
        await Assert.That(remainingSecond).IsNull();
        await Assert.That(remainingXml).IsEqualTo(xml);
        await Assert.That(remainingXmlns).IsEqualTo(xmlns);
    }

    /// <summary>Count and copy finish before the first removal observes a namespace binding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearCompletesBothEnumerationPassesBeforeRemoving()
    {
        var mappings = new RecordingMappings();
        mappings.Clear();
        var events = mappings.Trace;
        var first = mappings.LookupNamespace(First);
        var second = mappings.LookupNamespace(Second);

        await Assert.That(events).IsEqualTo($"{CopyCompleted}{FirstRemoved}|remove:second:urn:second");
        await Assert.That(first).IsNull();
        await Assert.That(second).IsNull();
    }

    /// <summary>A failed snapshot enumeration leaves all mappings untouched.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyEnumerationFailureLeavesMappingsUntouched()
    {
        var mappings = new RecordingMappings { ThrowOnCopy = true };
        var failure = CaptureFailure(mappings.Clear);
        var events = mappings.Trace;
        var first = mappings.LookupNamespace(First);
        var second = mappings.LookupNamespace(Second);

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(events).IsEqualTo(CopyStarted);
        await Assert.That(first).IsEqualTo(FirstUri);
        await Assert.That(second).IsEqualTo(SecondUri);
    }

    /// <summary>More entries during copy fail before any removal; fewer leave a null slot after earlier removals.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingEnumerationCountPreservesSnapshotFailureOrder()
    {
        var tooMany = new RecordingMappings { CountPassLimit = FirstPass };
        var tooManyFailure = CaptureFailure(tooMany.Clear);
        var tooManyEvents = tooMany.Trace;
        var tooManyFirst = tooMany.LookupNamespace(First);
        var tooManySecond = tooMany.LookupNamespace(Second);
        var tooFew = new RecordingMappings { CopyPassLimit = FirstPass };
        var tooFewFailure = CaptureFailure(tooFew.Clear);
        var tooFewEvents = tooFew.Trace;
        var tooFewFirst = tooFew.LookupNamespace(First);
        var tooFewSecond = tooFew.LookupNamespace(Second);

        await Assert.That(tooManyFailure).IsTypeOf<ArgumentException>();
        await Assert.That(tooManyEvents).IsEqualTo(CopyStarted);
        await Assert.That(tooManyFirst).IsEqualTo(FirstUri);
        await Assert.That(tooManySecond).IsEqualTo(SecondUri);
        await Assert.That(tooFewFailure).IsTypeOf<ArgumentNullException>();
        await Assert.That(tooFewEvents).IsEqualTo($"{CopyCompleted}{FirstRemoved}");
        await Assert.That(tooFewFirst).IsNull();
        await Assert.That(tooFewSecond).IsEqualTo(SecondUri);
    }

    /// <summary>Captures a synchronous clear failure without altering its timing.</summary>
    /// <param name="action">The action to invoke.</param>
    /// <returns>The observed exception, or null on success.</returns>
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

    /// <summary>Controls the two virtual enumeration passes and records observed removals.</summary>
    private sealed class RecordingMappings : XmlNamespaceMappingCollection
    {
        /// <summary>The second traversal ordinal and normal number of entries.</summary>
        private const int SecondPass = 2;

        /// <summary>The ordered enumeration and removal events.</summary>
        private readonly List<string> _events = [];

        /// <summary>The current enumeration number.</summary>
        private int _pass;

        /// <summary>Initializes a new instance of the <see cref="RecordingMappings"/> class with two live mappings.</summary>
        internal RecordingMappings()
        {
            AddNamespace(First, FirstUri);
            AddNamespace(Second, SecondUri);
        }

        /// <summary>Gets the ordered enumeration and removal trace.</summary>
        internal string Trace => string.Join("|", _events);

        /// <summary>Gets or sets the first-pass limit.</summary>
        internal int CountPassLimit { get; set; } = SecondPass;

        /// <summary>Gets or sets the second-pass limit.</summary>
        internal int CopyPassLimit { get; set; } = SecondPass;

        /// <summary>Gets or sets whether the copy pass fails.</summary>
        internal bool ThrowOnCopy { get; set; }

        /// <inheritdoc/>
        public override IEnumerator GetEnumerator() => Enumerate();

        /// <inheritdoc/>
        public override void RemoveNamespace(string prefix, string uri)
        {
            _events.Add($"remove:{prefix}:{LookupNamespace(prefix)}");
            base.RemoveNamespace(prefix, uri);
        }

        /// <summary>Enumerates a controlled snapshot for the current pass.</summary>
        /// <returns>The controlled mapping enumerator.</returns>
        private IEnumerator Enumerate()
        {
            var pass = ++_pass;
            _events.Add($"begin:{pass}");
            if (pass == SecondPass && ThrowOnCopy)
            {
                throw new InvalidOperationException("Enumeration failed.");
            }

            var limit = pass == FirstPass ? CountPassLimit : CopyPassLimit;
            if (limit > 0)
            {
                yield return new XmlNamespaceMapping(First, new Uri(FirstUri));
            }

            if (limit > FirstPass)
            {
                yield return new XmlNamespaceMapping(Second, new Uri(SecondUri));
            }

            _events.Add($"end:{pass}");
        }
    }
}
