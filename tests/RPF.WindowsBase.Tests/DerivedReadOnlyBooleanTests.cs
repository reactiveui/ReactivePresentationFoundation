// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Core;

namespace RPF.WindowsBase.Tests;

/// <summary>Proposes real callback and acceptance checks for the internal derived Boolean operation.</summary>
[NotInParallel]
public sealed partial class DerivedReadOnlyBooleanTests
{
    /// <summary>Bounds a foreign-thread attempt without keeping a failed test runner alive.</summary>
    private const int JoinSeconds = 5;

    /// <summary>Counts explicit mutation verification and the existing initialization verification.</summary>
    private const int NormalVerificationCount = 2;

    /// <summary>Counts the prephase read and the existing postwrite child-reconciliation getter.</summary>
    private const int NormalGetterCount = 2;

    /// <summary>Counts the failed factory attempt and its separately requested recovery.</summary>
    private const int FactoryCallsWithRecovery = 2;

    /// <summary>Computes after each demonstrated prephase callback rather than publishing its stale input.</summary>
    /// <param name="fromGetter">Whether the one-shot reentry runs in the getter rather than mutation verification.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task PrephaseReentryCompletesBeforeFactory(bool fromGetter)
    {
        var owner = WarmOwner(true);
        owner.GetterGuard = fromGetter;
        owner.ArmGuard = true;
        owner.WriteDerived();
        Check(owner.Guards == 1 && owner.Factories == 1, "The one-shot guard and derived factory must each run once.");
        Check(!owner.Flag && Equals(owner.ReadLocalValue(Owner.FlagProperty), false), "A completed nested false must precede the fresh derived computation.");
        Check(owner.Trace.IndexOf("guard-exit") < owner.Trace.IndexOf("factory"), "Both demonstrated prephase boundaries must precede the factory.");
        return Task.CompletedTask;
    }

    /// <summary>Preserves prephase and postwrite callback counts and reports actual Core previous storage.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task OrdinaryCalloutsAndActualPreviousValueRemainExact()
    {
        var owner = WarmOwner(false);
        var changes = new List<ReactivePropertyChange<object?>>();
        using var subscription = owner.ObserveChanges(Owner.FlagProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(changes.Add));
        owner.Reset();
        owner.Source = true;
        owner.ReportOpposite = true;
        owner.WriteDerived();
        Check(
            owner.Verifications == NormalVerificationCount && owner.Getters == NormalGetterCount && owner.Factories == 1,
            $"Expected two verifications, prephase/postwrite getters and one factory; actual Verify={owner.Verifications}, Get={owner.Getters}, Factory={owner.Factories}.");
        Check(changes.Count == 1 && Equals(changes[0].OldValue, false) && Equals(changes[0].NewValue, true), "The reported getter result must not replace actual Core OldValue.");
        Check(owner.Flag && Equals(owner.ReadLocalValue(Owner.FlagProperty), true), "The computed flag must use the ordinary raw/effective stores.");
        return Task.CompletedTask;
    }

    /// <summary>A factory failure retains the old raw/effective value and permits a later independent operation.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task OriginalFactoryFailureHasNoRawAdmission()
    {
        var owner = WarmOwner(false);
        var expected = new InvalidOperationException("Original derived factory failure");
        owner.FactoryAction = _ => throw expected;
        var error = Capture(owner.WriteDerived);
        Check(ReferenceEquals(error, expected) && !owner.Flag && Equals(owner.ReadLocalValue(Owner.FlagProperty), false), "The factory error must survive with no candidate raw write.");
        owner.Source = true;
        owner.WriteDerived();
        Check(owner.Flag && owner.Factories == FactoryCallsWithRecovery, "Factory failure must not prevent a fresh independent publication.");
        return Task.CompletedTask;
    }

    /// <summary>A real nested write inside a factory invalidates the already-live outer phase before raw acceptance.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task FactoryNestedAcceptanceOwnsRawAndEffectiveValue()
    {
        var owner = WarmOwner(true);
        owner.FactoryAction = static current =>
        {
            current.WriteFlag(false);
            return true;
        };
        owner.WriteDerived();
        Check(!owner.Flag && Equals(owner.ReadLocalValue(Owner.FlagProperty), false), "The stale returned true must never pass the nested false raw/effective acceptance.");
        Check(owner.Factories == 1 && owner.Begins == 1 && owner.Ends == 1, "Only the nested completed transition may enter its ordinary public scope.");
        return Task.CompletedTask;
    }

    /// <summary>The downstream coercer keeps the same phase and preserves a nested actual source.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task CoercionNestedAcceptanceUsesTheFactoryPhase()
    {
        var owner = WarmOwner(false);
        owner.Source = true;
        owner.CoerceAction = value =>
        {
            owner.WriteFlag(false);
            return value;
        };
        owner.WriteDerived();
        Check(!owner.Flag && Equals(owner.ReadLocalValue(Owner.FlagProperty), false), "Borrowed authority must prevent a stale outer effective true after nested acceptance.");
        owner.WriteDerived();
        Check(owner.Flag, "The next independently requested derived operation must still complete.");
        return Task.CompletedTask;
    }

    /// <summary>A failed public Begin preserves accepted raw value but does not certify effective storage.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task BeginFailureRetainsExistingRawVersusEffectiveBoundary()
    {
        var owner = WarmOwner(false);
        var expected = new InvalidOperationException("Original derived Begin failure");
        owner.Source = true;
        owner.BeginAction = () => throw expected;
        var error = Capture(owner.WriteDerived);
        Check(
            ReferenceEquals(error, expected) && !owner.Flag && Equals(owner.ReadLocalValue(Owner.FlagProperty), true),
            "Begin failure must preserve its original exception and the existing accepted-raw/effective-old policy.");
        Check(owner.Begins == 1 && owner.Ends == 0, "A Begin that did not return must not introduce End.");
        return Task.CompletedTask;
    }

    /// <summary>A postwrite observer error survives a later public End error with actual committed storage.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task PostwriteFirstExceptionAndCompletionRemainOrdinary()
    {
        var owner = WarmOwner(false);
        var expected = new InvalidOperationException("Original derived observer failure");
        using var subscription = owner.ObserveChanges(Owner.FlagProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(_ => throw expected));
        owner.Reset();
        owner.Source = true;
        owner.EndFailure = new InvalidOperationException("Later End failure");
        var error = Capture(owner.WriteDerived);
        Check(
            ReferenceEquals(error, expected) && owner.Flag && Equals(owner.ReadLocalValue(Owner.FlagProperty), true),
            "An accepted write and its first observer exception must survive completion failure.");
        Check(owner.Begins == 1 && owner.Ends == 1, "Ordinary completion must balance the returned Begin.");
        return Task.CompletedTask;
    }

    /// <summary>Validates the computed candidate before changing its raw source.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ComputedValidationRejectionHasNoRawAdmission()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValidatedKey, false);
        var calls = 0;
        var error = Capture(() => owner.SetDerivedReadOnlyBoolean(Owner.ValidatedKey, _ =>
        {
            calls++;
            return true;
        }));
        Check(error is ArgumentException && calls == 1, "The once-computed true must reach the existing rejecting validator.");
        Check(
            Equals(owner.ReadLocalValue(Owner.ValidatedKey.DependencyProperty), false) && Equals(owner.GetValue(Owner.ValidatedKey.DependencyProperty), false),
            "Validation rejection cannot change raw/effective storage.");
        return Task.CompletedTask;
    }

    /// <summary>Rejects a foreign physical thread before the factory and preserves owner-thread recovery.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ForeignThreadNeverInvokesFactory()
    {
        var owner = WarmOwner(false);
        Exception? error = null;
        var thread = new Thread(() => error = Capture(owner.WriteDerived)) { IsBackground = true };
        thread.Start();
        Check(thread.Join(TimeSpan.FromSeconds(JoinSeconds)), "The foreign-thread diagnostic must finish within its bound.");
        Check(error is InvalidOperationException && owner.Factories == 0, "Private owner verification must reject before any factory callback.");
        owner.Source = true;
        owner.WriteDerived();
        Check(owner.Flag && owner.Factories == 1, "A foreign rejection must not poison ordinary owner-thread publication.");
        return Task.CompletedTask;
    }

    /// <summary>A completed freeze inside the factory prevents any later raw or effective mutable continuation.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task FactoryFreezePreservesCapturedFlag()
    {
        var owner = new FreezingOwner();
        owner.SetValue(FreezingOwner.FlagKey, false);
        owner.DeriveAndFreeze();
        Check(owner.IsFrozen && owner.IsSealed && owner.Factories == 1, "The factory must complete one real immutable publication.");
        Check(Equals(owner.GetValue(FreezingOwner.FlagKey.DependencyProperty), false), "The returned true cannot replace the completed false frozen snapshot.");
        return Task.CompletedTask;
    }
}
