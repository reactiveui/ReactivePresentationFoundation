// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Checks explicit owner refresh publication during nested public item callbacks.</summary>
public sealed class ItemCollectionCallbackRefreshTests
{
    /// <summary>The native nested-clear and explicit-refresh notification sequence.</summary>
    private const string RefreshTrace = "first:Add:2|first:Reset:0|second:Reset:0|second:Add:0|first:Reset:0|second:Reset:0";

    /// <summary>The number of callbacks including a subsequent successful recovery insertion.</summary>
    private const int RecoveredCallbackCount = 8;

    /// <summary>A clean explicit refresh is observable during raw publication and restores state after listener failure.</summary>
    /// <param name="throwFromReset">Whether the explicit reset listener throws.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExplicitCallbackRefreshPublishesAndRecovers(bool throwFromReset)
    {
        var probe = new CallbackProbe(throwFromReset);
        Exception? observed = null;
        try
        {
            _ = probe.Owner.Items.Add(nameof(ExplicitCallbackRefreshPublishesAndRecovers));
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        var firstTrace = string.Join('|', probe.Trace);
        var firstPresence = probe.Owner.HasItems;
        var firstCount = probe.Owner.Items.Count;
        _ = probe.Owner.Items.Add(nameof(RecoveredCallbackCount));
        await Assert.That(firstTrace).IsEqualTo(RefreshTrace);
        await Assert.That(firstCount).IsEqualTo(0);
        await Assert.That(firstPresence).IsEqualTo(!throwFromReset);
        await Assert.That(ReferenceEquals(observed, probe.Failure)).IsEqualTo(throwFromReset);
        await Assert.That(probe.Owner.Items.Count).IsEqualTo(1);
        await Assert.That(probe.Owner.HasItems).IsTrue();
        await Assert.That(probe.Trace.Count).IsEqualTo(RecoveredCallbackCount);
    }

    /// <summary>Composes a control with bounded nested mutation and explicit refresh observers.</summary>
    private sealed class CallbackProbe
    {
        /// <summary>Controls the deterministic explicit reset failure.</summary>
        private readonly bool _throwFromReset;

        /// <summary>Bounds the first subscriber's nested clear.</summary>
        private bool _nested;

        /// <summary>Bounds the second subscriber's explicit refresh.</summary>
        private bool _refreshed;

        /// <summary>Initializes a new instance of the <see cref="CallbackProbe"/> class.</summary>
        /// <param name="throwFromReset">Whether the explicit reset listener throws.</param>
        internal CallbackProbe(bool throwFromReset)
        {
            _throwFromReset = throwFromReset;
            _ = Owner.Items.Add(nameof(CallbackProbe));
            Owner.Items.Filter = static _ => true;
            ((INotifyCollectionChanged)Owner.Items).CollectionChanged += FirstChanged;
            ((INotifyCollectionChanged)Owner.Items).CollectionChanged += SecondChanged;
        }

        /// <summary>Gets the composed control.</summary>
        internal ItemsControl Owner { get; } = new();

        /// <summary>Gets the ordered callback record.</summary>
        internal List<string> Trace { get; } = [];

        /// <summary>Gets the exact exception a listener propagates.</summary>
        internal InvalidOperationException Failure { get; } = new("reset");

        /// <summary>Clears membership once during the outer Add callback.</summary>
        /// <param name="sender">The publisher.</param>
        /// <param name="args">The accepted change.</param>
        private void FirstChanged(object? sender, NotifyCollectionChangedEventArgs args)
        {
            Trace.Add($"first:{args.Action}:{Owner.Items.Count}");
            if (args.Action != NotifyCollectionChangedAction.Add || _nested)
            {
                return;
            }

            _nested = true;
            Owner.Items.Clear();
        }

        /// <summary>Requests one explicit owner refresh and optionally fails its Reset.</summary>
        /// <param name="sender">The publisher.</param>
        /// <param name="args">The accepted change.</param>
        private void SecondChanged(object? sender, NotifyCollectionChangedEventArgs args)
        {
            Trace.Add($"second:{args.Action}:{Owner.Items.Count}");
            if (args.Action == NotifyCollectionChangedAction.Add && !_refreshed)
            {
                _refreshed = true;
                Owner.Items.Refresh();
                return;
            }

            if (!_throwFromReset || args.Action != NotifyCollectionChangedAction.Reset || !_refreshed)
            {
                return;
            }

            throw Failure;
        }
    }
}
