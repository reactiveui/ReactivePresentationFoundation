// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Distinguishes private owner verification from overridable application hooks.</summary>
public sealed partial class DerivedReadOnlyBooleanTests
{
    /// <summary>Rejects before application hooks even when the optional verifier deliberately omits its base.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ForeignOverrideCannotBypassPrivateOwnerGuard()
    {
        var owner = new BypassingOwner();
        owner.Warm();
        Exception? error = null;
        var thread = new Thread(() => error = Capture(owner.WriteDerived)) { IsBackground = true };
        thread.Start();
        Check(thread.Join(TimeSpan.FromSeconds(JoinSeconds)), "The foreign attempt must finish within its bound.");
        Check(error is InvalidOperationException, "The private owner check must reject the foreign physical thread.");
        Check(
            owner.Verifications == 0 && owner.Getters == 0 && owner.Factories == 0,
            "Rejection must precede all optional virtual verification, getter and factory callbacks.");
        owner.WriteDerived();
        Check(owner.Flag && owner.Factories == 1, "The owner must still publish after the rejected foreign attempt.");
        return Task.CompletedTask;
    }

    /// <summary>Deliberately bypasses the optional verifier to isolate the private pre-hook owner boundary.</summary>
    private sealed class BypassingOwner : DependencyObject
    {
        /// <summary>Authorizes only this test owner's Boolean value.</summary>
        private static readonly DependencyPropertyKey FlagKey = DependencyProperty.RegisterReadOnly(
            "DerivedReadOnlyBypassFlag",
            typeof(bool),
            typeof(BypassingOwner),
            new(false));

        /// <summary>Gets the number of optional virtual verification entries.</summary>
        internal int Verifications { get; private set; }

        /// <summary>Gets the number of optional virtual getter entries.</summary>
        internal int Getters { get; private set; }

        /// <summary>Gets the number of actual factory entries.</summary>
        internal int Factories { get; private set; }

        /// <summary>Gets actual storage without entering the observed virtual getter.</summary>
        internal bool Flag => (bool)base.GetValueCore(FlagKey.DependencyProperty)!;

        /// <summary>Initializes owner storage and resets diagnostic counters before crossing threads.</summary>
        internal void Warm()
        {
            SetValue(FlagKey, false);
            Verifications = 0;
            Getters = 0;
            Factories = 0;
        }

        /// <summary>Computes through a capture-free factory with an independently counted entry.</summary>
        internal void WriteDerived() => SetDerivedReadOnlyBoolean(FlagKey, static owner =>
        {
            var current = (BypassingOwner)owner;
            current.Factories++;
            return true;
        });

        /// <summary>Intentionally omits base verification so the test can detect a missing private owner check.</summary>
        protected override void VerifyMutationAccess() => Verifications++;

        /// <inheritdoc/>
#nullable disable annotations
        protected override object GetValueCore(DependencyProperty dp)
#nullable restore annotations
        {
            Getters++;
            return base.GetValueCore(dp);
        }
    }
}
