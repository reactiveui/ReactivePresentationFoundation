// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks immutable publication when an admitted setter freezes during preparation.</summary>
public sealed class CurrentCoercion294FrozenPublicationTests
{
    /// <summary>Frozen readers see complete old or new entries while retained enumeration stays stable.</summary>
    /// <param name="duringValidation">Whether validation freezes the owner instead of coercion.</param>
    /// <param name="outerCurrent">Whether the admitted setter changes the current value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task AdmittedFrozenSetterPublishesCompleteEntries(bool duringValidation, bool outerCurrent)
    {
        using var fixture = new PublicationFixture();
        Action prepare = fixture.FreezeAndStartReader;
        if (duringValidation)
        {
            fixture.Requested.Validating = prepare;
        }
        else
        {
            fixture.Owner.Coercing = prepare;
        }

        fixture.Publish(outerCurrent);
        await Assert.That(fixture.Failure).IsNull();
        await Assert.That(fixture.BeforeMatches).IsTrue();
        await Assert.That(fixture.AfterMatches).IsTrue();
        await Assert.That(fixture.RetainedMatches).IsTrue();
        await Assert.That(fixture.AllSamplesMatch).IsTrue();
        await Assert.That((fixture.Owner.IsFrozen, fixture.Raw.IsFrozen, fixture.Accepted.IsFrozen, fixture.Requested.IsFrozen))
            .IsEqualTo((true, false, true, false));
    }

    /// <summary>Coordinates an owner-thread commit with immutable foreign-thread observations.</summary>
    private sealed class PublicationFixture : IDisposable
    {
        /// <summary>Bounds each coordinated foreign-thread operation.</summary>
        private const int WorkerTimeoutSeconds = 10;

        /// <summary>Signals that the reader has captured the old published entry.</summary>
        private readonly ManualResetEventSlim _ready = new();

        /// <summary>Signals that the admitted setter has returned or failed.</summary>
        private readonly ManualResetEventSlim _completed = new();

        /// <summary>Runs the immutable reader independently of the owner thread.</summary>
        private Thread? _reader;

        /// <summary>Initializes a new instance of the <see cref="PublicationFixture"/> class.</summary>
        public PublicationFixture()
        {
            Owner.SetValue(Node.ChildProperty, Raw);
            Owner.SetCurrentValue(Node.ChildProperty, Accepted);
        }

        /// <summary>Gets the initially hidden raw child.</summary>
        public Node Raw { get; } = new();

        /// <summary>Gets the previously accepted current child.</summary>
        public Node Accepted { get; } = new();

        /// <summary>Gets the mutable child accepted by the admitted setter.</summary>
        public Node Requested { get; } = new();

        /// <summary>Gets the property owner frozen during preparation.</summary>
        public Node Owner { get; } = new();

        /// <summary>Gets the foreign reader's first failure.</summary>
        public Exception? Failure { get; private set; }

        /// <summary>Gets whether both initial projections identify the accepted child.</summary>
        public bool BeforeMatches { get; private set; }

        /// <summary>Gets whether both final projections identify the requested child.</summary>
        public bool AfterMatches { get; private set; }

        /// <summary>Gets whether a retained enumerator preserves its original child.</summary>
        public bool RetainedMatches { get; private set; }

        /// <summary>Gets whether every concurrent projection contains a complete admitted identity.</summary>
        public bool AllSamplesMatch { get; private set; } = true;

        /// <summary>Freezes the previous graph and waits for a deterministic reader snapshot.</summary>
        public void FreezeAndStartReader()
        {
            Owner.Coercing = null;
            Requested.Validating = null;
            Owner.Freeze();
            _reader = new(ReadPublishedEntries) { IsBackground = true };
            _reader.Start();
            if (_ready.Wait(TimeSpan.FromSeconds(WorkerTimeoutSeconds)))
            {
                return;
            }

            throw new TimeoutException("The frozen reader did not capture its initial entry.");
        }

        /// <summary>Completes the selected admitted setter and joins its immutable observer.</summary>
        /// <param name="current">Whether to preserve the raw value with a current modifier.</param>
        public void Publish(bool current)
        {
            try
            {
                if (current)
                {
                    Owner.SetCurrentValue(Node.ChildProperty, Requested);
                }
                else
                {
                    Owner.SetValue(Node.ChildProperty, Requested);
                }
            }
            finally
            {
                _completed.Set();
                JoinReader();
            }
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            _completed.Set();
            JoinReader();
            _ready.Dispose();
            _completed.Dispose();
        }

        /// <summary>Captures ordered snapshots and checks every observation during publication.</summary>
        private void ReadPublishedEntries()
        {
            try
            {
                var retained = Owner.GetLocalValueEnumerator();
                BeforeMatches = Matches(Accepted) && retained.MoveNext();
                _ready.Set();
                while (!_completed.IsSet)
                {
                    SampleEntries();
                }

                AfterMatches = Matches(Requested);
                RetainedMatches = ReferenceEquals(retained.Current.Value, Accepted);
            }
            catch (Exception exception)
            {
                Failure = exception;
                _ready.Set();
            }
        }

        /// <summary>Checks complete entries through both direct projections and public enumeration.</summary>
        private void SampleEntries()
        {
            AllSamplesMatch &= IsAdmitted(Owner.GetValue(Node.ChildProperty));
            AllSamplesMatch &= IsAdmitted(Owner.ReadLocalValue(Node.ChildProperty));
            var values = Owner.GetLocalValueEnumerator();
            var found = false;
            while (values.MoveNext())
            {
                found = true;
                AllSamplesMatch &= values.Current.Property == Node.ChildProperty && IsAdmitted(values.Current.Value);
            }

            AllSamplesMatch &= found;
        }

        /// <summary>Checks both public projections against a deterministic child identity.</summary>
        /// <param name="expected">The expected published child.</param>
        /// <returns>Whether both projections match.</returns>
        private bool Matches(Node expected) => ReferenceEquals(Owner.GetValue(Node.ChildProperty), expected) && ReferenceEquals(Owner.ReadLocalValue(Node.ChildProperty), expected);

        /// <summary>Recognizes complete identities allowed during the admitted publication.</summary>
        /// <param name="value">The observed projection.</param>
        /// <returns>Whether the projection identifies the old or new child.</returns>
        private bool IsAdmitted(object? value) => ReferenceEquals(value, Accepted) || ReferenceEquals(value, Requested);

        /// <summary>Bounds cleanup so a broken reader cannot strand the test process.</summary>
        private void JoinReader()
        {
            if (_reader?.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds)) != false)
            {
                return;
            }

            throw new TimeoutException("The frozen reader did not finish.");
        }
    }

    /// <summary>Provides isolated validation and coercion callbacks on actual child assignments.</summary>
    private sealed class Node : Freezable
    {
        /// <summary>Identifies the child observed through immutable publications.</summary>
        public static readonly DependencyProperty ChildProperty = DependencyProperty.Register(
            "Child",
            typeof(Node),
            typeof(Node),
            new(null, null, static (owner, value) =>
            {
                var node = (Node)owner;
                var callback = node.Coercing;
                node.Coercing = null;
                callback?.Invoke();
                return value;
            }),
            static value =>
            {
                (value as Node)?.Validating?.Invoke();
                return true;
            });

        /// <summary>Gets or sets validation preparation on the requested child.</summary>
        public Action? Validating { get; set; }

        /// <summary>Gets or sets coercion preparation on the owner.</summary>
        public Action? Coercing { get; set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new Node();
    }
}
