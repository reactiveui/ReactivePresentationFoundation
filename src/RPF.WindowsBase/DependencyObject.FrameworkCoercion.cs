// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Admits framework constraints without granting application mutation rights.</summary>
public partial class DependencyObject
{
    /// <summary>Recomputes one framework-owned property under its captured structural admission.</summary>
    /// <param name="property">The exact writable identity registered for this owner.</param>
    /// <param name="isCurrent">A trusted callback-free check of the captured node, source and route revisions.</param>
    /// <returns>Whether this invocation accepted storage and still owns its result after callbacks.</returns>
    /// <remarks>
    /// Only friend framework code may call this entry. The predicate must inspect captured framework identities and
    /// monotonic revisions, without invoking application getters, enumerators, equality or callbacks. It must include
    /// every route edge and the initiating parent publication. A false result permanently rejects this invocation.
    /// Public mutation methods always run their normal virtual guard, including inside this operation's callbacks.
    /// </remarks>
    internal bool TryCoerceFrameworkValue(DependencyProperty property, Func<bool> isCurrent) =>
        TryCoerceFrameworkValue(property, isCurrent, prepareContinuation: null);

    /// <summary>Supplies trusted composition with an expiring read-only query for exact inline continuation.</summary>
    /// <param name="property">The exact registered writable property.</param>
    /// <param name="isCurrent">The captured callback-free structural/source admission.</param>
    /// <param name="prepareContinuation">Trusted framework preparation only; must not invoke application code.</param>
    /// <returns>Whether this operation accepted storage and remains current after all callbacks.</returns>
    /// <remarks>
    /// The continuation query is false before this operation accepts storage and after its private synchronous scope ends.
    /// It carries no mutation capability, phase reference, token or public privilege. It may be queried inside
    /// the native metadata callback to preserve event/descendants/input order. Later metadata/End failures
    /// cannot undo already accepted inline descendants; the final result fences subsequent caller expansion.
    /// The second query identifies only delivery of this exact accepted metadata notification, including
    /// historical delivery after invalidation. It is classification only and never authorizes expansion.
    /// </remarks>
    internal bool TryCoerceFrameworkValue(DependencyProperty property, Func<bool> isCurrent, Action<Func<bool>, Func<bool>>? prepareContinuation)
    {
        VerifyFrameworkCoercionAccess(property, isCurrent);
        using var phase = BeginValuePublication(property);
        using var admission = new FrameworkCoercionAdmission(this, property, phase, isCurrent);
        phase.FrameworkCoercion = admission;
        if (!admission.IsCurrent(this, property))
        {
            return false;
        }

        prepareContinuation?.Invoke(
            () => admission.Accepted && admission.IsCurrent(this, property) && CanContinueAdmittedPublication(property, phase),
            () => admission.Accepted && phase.IsOwnedBy(this, property) && ReferenceEquals(_deliveringFrameworkNotification, phase));
        if (!admission.IsCurrent(this, property))
        {
            return false;
        }

        SetAdmittedValue(property, null, current: true, recoerce: true, admission: (phase, null));
        return admission.Accepted && CanContinuePublication(property, phase);
    }

    /// <summary>Initializes one framework value with explicit private initialization authority.</summary>
    /// <param name="property">The exact writable identity registered for this owner.</param>
    /// <param name="isCurrent">The same callback-free structural admission required by framework recoercion.</param>
    /// <returns>Whether this invocation initialized storage and remains current after callbacks.</returns>
    /// <remarks>
    /// This is silent storage initialization, with the existing initialization semantics. An already initialized value
    /// returns false. Use recoercion to publish an effective change. Ordinary GetValue, observers, factories and reentry
    /// cannot acquire this capability merely because this frame is active.
    /// </remarks>
    internal bool TryInitializeFrameworkValue(DependencyProperty property, Func<bool> isCurrent)
    {
        VerifyFrameworkCoercionAccess(property, isCurrent);
        using var phase = BeginValuePublication(property);
        using var admission = new FrameworkCoercionAdmission(this, property, phase, isCurrent);
        phase.FrameworkCoercion = admission;
        if (!admission.IsCurrent(this, property))
        {
            return false;
        }

        InitializeFrameworkStorage(property, phase, admission);
        return admission.Accepted && CanContinuePublication(property, phase);
    }

    /// <summary>Enforces intrinsic write restrictions before creating any trusted operation.</summary>
    /// <param name="property">The framework identity.</param>
    /// <param name="isCurrent">The trusted structural check.</param>
    private void VerifyFrameworkCoercionAccess(DependencyProperty property, Func<bool> isCurrent)
    {
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(isCurrent);
        VerifyPropertyStoreAccess();
        property.EnsureWritable();
        if (IsSealed)
        {
            throw new InvalidOperationException("A sealed dependency object cannot accept framework coercion.");
        }

        if (property.IsRegisteredOwner(GetType()))
        {
            return;
        }

        throw new ArgumentException("Framework coercion requires a registered property owner.", nameof(property));
    }

    /// <summary>Initializes only through an explicitly supplied private capability.</summary>
    /// <param name="property">The exact admitted property.</param>
    /// <param name="phase">The exact synchronous publication.</param>
    /// <param name="admission">The private caller's initialization capability.</param>
    private void InitializeFrameworkStorage(DependencyProperty property, ValuePublicationPhase phase, FrameworkCoercionAdmission admission)
    {
        if (!admission.CanInitialize(this, property, phase))
        {
            return;
        }

        InitializeStorageCore(property, phase: phase);
    }

    /// <summary>Owns one exact synchronous framework operation; it is never exposed to a callback or friend caller.</summary>
    private sealed class FrameworkCoercionAdmission : IDisposable
    {
        /// <summary>Retains the admitted owner only until synchronous completion.</summary>
        private DependencyObject? _owner;

        /// <summary>Retains the admitted property only until synchronous completion.</summary>
        private DependencyProperty? _property;

        /// <summary>Retains the exact existing publication authority.</summary>
        private ValuePublicationPhase? _phase;

        /// <summary>Retains only the framework's callback-free structural check.</summary>
        private Func<bool>? _isCurrent;

        /// <summary>Records permanent rejection independently of later predicate results.</summary>
        private bool _rejected;

        /// <summary>Initializes a new instance of the <see cref="FrameworkCoercionAdmission"/> class.</summary>
        /// <param name="owner">The admitted owner.</param>
        /// <param name="property">The admitted property.</param>
        /// <param name="phase">The exact lexical publication.</param>
        /// <param name="isCurrent">The callback-free revision check.</param>
        internal FrameworkCoercionAdmission(DependencyObject owner, DependencyProperty property, ValuePublicationPhase phase, Func<bool> isCurrent)
        {
            _owner = owner;
            _property = property;
            _phase = phase;
            phase.MarkEscaped();
            _isCurrent = isCurrent;
        }

        /// <summary>Gets whether this exact operation reached Core's storage acceptance boundary.</summary>
        internal bool Accepted { get; private set; }

        /// <inheritdoc/>
        public void Dispose()
        {
            _owner = null;
            _property = null;
            _phase = null;
            _isCurrent = null;
            _rejected = true;
        }

        /// <summary>Checks exact owner, property, thread, phase, mutability and captured structural authority.</summary>
        /// <param name="owner">The actual owner.</param>
        /// <param name="property">The actual property.</param>
        /// <returns>Whether the exact synchronous operation may continue.</returns>
        internal bool IsCurrent(DependencyObject owner, DependencyProperty property)
        {
            if (_rejected || !ReferenceEquals(_owner, owner) || !ReferenceEquals(_property, property) ||
                !ReferenceEquals(owner._propertyOwner, Thread.CurrentThread) ||
                _phase?.IsCurrent(owner, property) != true || _isCurrent is not { } isCurrent)
            {
                return false;
            }

            try
            {
                if (!owner.IsSealed && isCurrent())
                {
                    return true;
                }
            }
            catch
            {
                _rejected = true;
                _phase.Invalidated = true;
                throw;
            }

            _rejected = true;
            _phase.Invalidated = true;
            return false;
        }

        /// <summary>Checks the explicit initialization argument without consulting an ambient frame for privilege.</summary>
        /// <param name="owner">The initializing owner.</param>
        /// <param name="property">The initializing property.</param>
        /// <param name="phase">The explicitly supplied initialization phase.</param>
        /// <returns>Whether this exact private caller may initialize.</returns>
        internal bool CanInitialize(DependencyObject owner, DependencyProperty property, ValuePublicationPhase? phase) =>
            ReferenceEquals(_phase, phase) && IsCurrent(owner, property);

        /// <summary>Records only Core acceptance already associated with this exact prepared phase.</summary>
        internal void RecordAcceptance() => Accepted = true;
    }
}
