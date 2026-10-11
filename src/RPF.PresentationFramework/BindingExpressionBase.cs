// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Windows.Controls;
using System.Windows.Threading;

namespace System.Windows.Data;

/// <summary>Owns a binding expression's identity, update dispatch and attachment lifetime.</summary>
public abstract class BindingExpressionBase : Expression, IWeakEventListener, IDisposable
{
    /// <summary>Identifies an untargeted expression used by a binding condition.</summary>
    internal static readonly DependencyProperty NoTargetProperty = DependencyProperty.RegisterAttached("NoTarget", typeof(object), typeof(BindingExpressionBase), new FrameworkPropertyMetadata(null));

    /// <summary>Tracks the validation errors currently published on the target.</summary>
    private List<ValidationError>? _attachedValidationErrors;

    /// <summary>Stores independently reported asynchronous validation errors.</summary>
    private List<ValidationError>? _notifyValidationErrors;

    /// <summary>Stores the expression's current validation error.</summary>
    private ValidationError? _validationError;

    /// <summary>Invalidates an outer validation publication when an application callback reenters.</summary>
    private ulong _validationRevision;

    /// <summary>Stores the transactional group currently coordinating this expression.</summary>
    private BindingGroup? _bindingGroup;

    /// <summary>Distinguishes explicit collection membership from inherited membership.</summary>
    private bool _explicitBindingGroup;

    /// <summary>Tracks whether the effective replacement has been determined.</summary>
    private bool _targetNullValueInitialized;

    /// <summary>Prevents source activation during a reentrant replacement conversion.</summary>
    private bool _initializingTargetNullValue;

    /// <summary>Debounces property-change source updates on the target's dispatcher.</summary>
    private DispatcherTimer? _sourceUpdateTimer;

    /// <summary>Stores the converted replacement for this expression.</summary>
    private object? _effectiveTargetNullValue = DependencyProperty.UnsetValue;

    /// <summary>Retires error-source handlers when this weakly observed expression becomes unreachable.</summary>
    private ExpressionErrorsCleanup? _notifyDataErrorCleanup;

    /// <summary>Initializes a new instance of the <see cref="BindingExpressionBase"/> class.</summary>
    /// <param name="target">The target element.</param>
    /// <param name="property">The target dependency property, or null for the CLR-property extension.</param>
    /// <param name="binding">The retained binding definition.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2403", Justification = "The registry stores only a weak reference and never reads the expression during construction.")]
    internal BindingExpressionBase(DependencyObject target, DependencyProperty? property, BindingBase binding)
        : base(target)
    {
        binding.SealDefinition();
        TargetProperty = property;
        ParentBindingBase = binding;
        BindingCommitRegistry.Register(this);
    }

    /// <summary>Gets the definition that created this expression.</summary>
    public BindingBase ParentBindingBase { get; }

    /// <summary>Gets the binding group currently coordinating this expression.</summary>
    public BindingGroup? BindingGroup => RootBindingExpression._bindingGroup;

    /// <summary>Gets the object receiving this expression's values.</summary>
    public DependencyObject Target => ExpressionTarget;

    /// <summary>Gets the target dependency property, or null for the CLR-property extension.</summary>
    public DependencyProperty? TargetProperty { get; }

    /// <summary>Gets the current status of this binding expression.</summary>
    public BindingStatus Status => IsDetached ? BindingStatus.Detached : StatusCore;

    /// <summary>Gets whether this expression currently has a validation error.</summary>
    public virtual bool HasError => HasValidationError;

    /// <summary>Gets whether this expression currently has a validation error.</summary>
    public virtual bool HasValidationError => _validationError is not null || NotifyErrorCount != 0;

    /// <summary>Gets whether the target contains a proposed value not yet accepted by its source.</summary>
    public bool IsDirty => IsDirtyCore;

    /// <summary>Gets the current validation error, if any.</summary>
    public virtual ValidationError? ValidationError => _validationError;

    /// <summary>Gets the current validation errors, or null when the expression is valid.</summary>
    public virtual ReadOnlyCollection<ValidationError>? ValidationErrors => CreateValidationErrors();

    /// <summary>Gets the target element supplying the source-resolution context.</summary>
    internal FrameworkElement TargetElement => (FrameworkElement)ExpressionTarget;

    /// <summary>Gets the error this expression published itself, ignoring any error of a child expression.</summary>
    internal ValidationError? OwnValidationError => _validationError;

    /// <summary>Gets the per-expression converted null replacement.</summary>
    internal object? EffectiveTargetNullValue => _effectiveTargetNullValue;

    /// <summary>Gets whether an application converter is determining the replacement.</summary>
    internal bool IsInitializingTargetNullValue => _initializingTargetNullValue;

    /// <summary>Gets the root expression that owns binding-group membership.</summary>
    internal virtual BindingExpressionBase RootBindingExpression => this;

    /// <summary>Gets the implementation-specific status before expression retirement.</summary>
    internal virtual BindingStatus StatusCore => BindingStatus.Unattached;

    /// <summary>Gets the implementation-specific pending target state.</summary>
    internal virtual bool IsDirtyCore => false;

    /// <summary>Gets whether the expression supplies the parent-template value layer.</summary>
    internal virtual bool IsTemplate => false;

    /// <summary>Gets or sets whether the compiler lowered a TemplateBinding markup extension.</summary>
    internal virtual bool IsTemplateBinding { get; set; }

    /// <summary>Gets whether a target assignment keeps this source-writing expression installed.</summary>
    internal virtual bool PreservesTargetAssignment => false;

    /// <inheritdoc/>
    internal override bool PreservesLocalIdentityUnderCurrentValue => PreservesTargetAssignment;

    /// <summary>Gets whether this expression currently publishes errors on its target.</summary>
    internal virtual bool PublishesValidationErrors => true;

    /// <summary>Gets the single-source definition that the binding trace describes, or null for an aggregate.</summary>
    internal virtual Binding? TraceDefinition => null;

    /// <summary>Gets the data item that the binding trace describes for a single-source expression, or null.</summary>
    internal virtual object? TraceDataItem => null;

    /// <summary>Gets whether collection membership must survive inherited-group reevaluation.</summary>
    internal bool HasExplicitBindingGroup => RootBindingExpression._explicitBindingGroup;

    /// <summary>Gets whether errors published by this expression raise the validation error event.</summary>
    internal bool NotifiesValidationErrors => ParentBindingBase switch
    {
        Binding binding => binding.NotifyOnValidationError,
        MultiBinding multiBinding => multiBinding.NotifyOnValidationError,
        _ => false,
    };

    /// <summary>Gets the number of independently reported errors, which are stored only when some were reported.</summary>
    private int NotifyErrorCount => _notifyValidationErrors?.Count ?? 0;

    /// <summary>Copies the current target value to a supported source-writing binding.</summary>
    public virtual void UpdateSource()
    {
        VerifyAttached();
        CancelDelayedSourceUpdate();
    }

    /// <summary>Runs target-side validation without writing the proposed value to the source.</summary>
    /// <returns>Whether every raw and converted proposed-value rule accepted the current target value.</returns>
    public bool ValidateWithoutUpdate()
    {
        return ValidateWithoutUpdateCore();
    }

    /// <summary>Refreshes the source and transfers its value to the target.</summary>
    public virtual void UpdateTarget()
    {
        VerifyAttached();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Target.VerifyAccess();
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Restarts the quiet period for an automatic property-change source update.</summary>
    /// <param name="writesSource">Whether the effective binding mode writes its source.</param>
    /// <param name="trigger">The effective source-update trigger.</param>
    /// <returns>Whether the update was deferred.</returns>
    internal bool DeferSourceUpdate(bool writesSource, UpdateSourceTrigger trigger)
    {
        if (!writesSource || trigger != UpdateSourceTrigger.PropertyChanged || ParentBindingBase.Delay <= 0)
        {
            return false;
        }

        if (_sourceUpdateTimer is null)
        {
            _sourceUpdateTimer = new(DispatcherPriority.Background, Target.Dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(ParentBindingBase.Delay),
            };
            _sourceUpdateTimer.Tick += DelayedSourceUpdate;
        }

        _sourceUpdateTimer.Stop();
        _sourceUpdateTimer.Start();
        return true;
    }

    /// <summary>Cancels an automatic update when explicit work or retirement supersedes it.</summary>
    internal void CancelDelayedSourceUpdate() => _sourceUpdateTimer?.Stop();

    /// <summary>Determines the effective replacement before activating the source.</summary>
    /// <param name="declaredValue">The declaration inherited from the binding hierarchy.</param>
    /// <returns>Whether initialization has completed.</returns>
    internal bool InitializeTargetNullValue(object? declaredValue)
    {
        if (_targetNullValueInitialized)
        {
            return true;
        }

        if (_initializingTargetNullValue)
        {
            return false;
        }

        _initializingTargetNullValue = true;
        try
        {
            InitializeTargetNullValueCore(declaredValue);
            _targetNullValueInitialized = true;
            return true;
        }
        finally
        {
            _initializingTargetNullValue = false;
        }
    }

    /// <summary>Maps a proposed target replacement to the raw null value.</summary>
    /// <param name="value">The proposed value.</param>
    /// <returns>The normalized value.</returns>
    internal object? NormalizeRawTargetNull(object? value)
    {
        try
        {
            return !ReferenceEquals(EffectiveTargetNullValue, DependencyProperty.UnsetValue) && Equals(value, EffectiveTargetNullValue) ? null : value;
        }
        catch (InvalidCastException)
        {
            return value;
        }
    }

    /// <summary>Updates target error publication after child activation changes.</summary>
    internal void RefreshValidationPublication()
    {
        _validationRevision++;
        ReconcileValidationErrors();
    }

    /// <summary>Routes a notification from this expression's retained source observer.</summary>
    /// <param name="observer">The observer forwarding an already resolved source change.</param>
    /// <returns>Whether this expression owns and handled the notification.</returns>
    internal abstract bool ReceiveSourceChange(BindingValueObserver observer);

    /// <summary>Finds the source item that supplied a collection-valued result.</summary>
    /// <param name="newValue">The published collection value.</param>
    /// <returns>The source item when the expression can identify it.</returns>
    internal virtual object? GetSourceItem(object? newValue) => null;

    /// <summary>Refreshes the complete expression after a source-context or tree change.</summary>
    internal abstract void RefreshExpression();

    /// <summary>Reevaluates inherited group membership for this expression.</summary>
    internal virtual void RefreshBindingGroupMembership()
    {
    }

    /// <summary>Refreshes the errors reported through <see cref="INotifyDataErrorInfo"/> after a source raised its change event.</summary>
    internal virtual void NotifyDataErrorsChanged()
    {
    }

    /// <summary>Associates one error-source handler with the collectible lifetime of this expression.</summary>
    /// <param name="subscription">The source handler to retire.</param>
    internal void TrackNotifyDataErrorSubscription(ExpressionErrorsSubscription subscription) =>
        (_notifyDataErrorCleanup ??= new()).Add(subscription);

    /// <summary>Changes group membership while keeping the group's public collection synchronized.</summary>
    /// <param name="group">The new group, or null to leave the current group.</param>
    /// <param name="isExplicit">Whether membership was requested through the public collection.</param>
    /// <param name="index">The requested public collection position.</param>
    internal void SetBindingGroup(BindingGroup? group, bool isExplicit, int? index = null)
    {
        Target.VerifyAccess();
        if (!ReferenceEquals(RootBindingExpression, this))
        {
            RootBindingExpression.SetBindingGroup(group, isExplicit, index);
            return;
        }

        if (ReferenceEquals(_bindingGroup, group))
        {
            _explicitBindingGroup |= isExplicit;
            if (index is { } existingIndex)
            {
                group?.MoveMember(this, existingIndex);
            }

            return;
        }

        var previous = _bindingGroup;
        _bindingGroup = null;
        _explicitBindingGroup = false;
        previous?.RemoveMember(this);
        _bindingGroup = group;
        _explicitBindingGroup = isExplicit;
        group?.AddMember(this, index);
    }

    /// <summary>Runs implementation-specific target-side validation without writing its source.</summary>
    /// <returns>Whether the pending proposed value is valid.</returns>
    internal virtual bool ValidateWithoutUpdateCore() => true;

    /// <summary>Replaces the expression's error and synchronizes its target's attached validation state.</summary>
    /// <param name="error">The new error, or null to clear the current error.</param>
    internal void UpdateValidationError(ValidationError? error)
    {
        Target.VerifyAccess();
        if (ReferenceEquals(_validationError, error))
        {
            return;
        }

        _validationError = error;
        _validationRevision++;
        ReconcileValidationErrors();
    }

    /// <summary>Replaces notification errors while preserving identities for unchanged payloads.</summary>
    /// <param name="rule">The rule associated with notification validation.</param>
    /// <param name="errorContents">The complete current notification payload set.</param>
    internal void UpdateNotifyValidationErrors(ValidationRule rule, IReadOnlyList<object?> errorContents)
    {
        Target.VerifyAccess();
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(errorContents);
        if (NotifyErrorCount == 0)
        {
            if (errorContents.Count == 0)
            {
                return;
            }

            _notifyValidationErrors = CreateNotifyValidationErrors(rule, errorContents);
            _validationRevision++;
            ReconcileValidationErrors();
            return;
        }

        var toRemove = new List<ValidationError>(_notifyValidationErrors!);
        var toAdd = new List<object?>();
        for (var index = errorContents.Count - 1; index >= 0; index--)
        {
            var content = errorContents[index];
            var match = FindErrorContent(toRemove, content);
            if (match >= 0)
            {
                toRemove.RemoveAt(match);
            }
            else
            {
                toAdd.Add(content);
            }
        }

        if (toRemove.Count == 0 && toAdd.Count == 0)
        {
            return;
        }

        foreach (var error in toRemove)
        {
            RemoveReference(_notifyValidationErrors!, error);
        }

        foreach (var content in toAdd)
        {
            _notifyValidationErrors!.Add(new(rule, this, content, null));
        }

        _validationRevision++;
        ReconcileValidationErrors();
    }

    /// <summary>Finds the error that an earlier run of one validation stage published.</summary>
    /// <param name="step">The stage about to be validated again.</param>
    /// <returns>The error that a successful run retires, or null.</returns>
    internal ValidationError? GetStageError(ValidationStep step)
    {
        var error = _validationError;
        return error?.RuleInError.ValidationStep == step &&
            !ReferenceEquals(error.RuleInError, DataErrorValidationRule.Instance) &&
            !ReferenceEquals(error.RuleInError, NotifyDataErrorValidationRule.Instance)
            ? error
            : null;
    }

    /// <summary>Turns a caught source-update exception into a validation error, consulting the exception filter first.</summary>
    /// <param name="exception">The caught exception.</param>
    /// <param name="validate">Whether an exception rule is in effect for this expression.</param>
    /// <param name="filter">The exception filter that applies to this expression, if any.</param>
    internal void ProcessSourceException(Exception exception, bool validate, UpdateSourceExceptionFilterCallback? filter)
    {
        while (exception is Reflection.TargetInvocationException { InnerException: { } inner })
        {
            exception = inner;
        }

        var filtered = filter?.Invoke(this, exception);
        if (IsDetached || (filter is not null && filtered is null))
        {
            return;
        }

        if (filtered is ValidationError validationError)
        {
            UpdateValidationError(validationError);
            return;
        }

        if (!validate)
        {
            return;
        }

        UpdateValidationError(new(ExceptionValidationRule.Instance, this, filter is null ? exception.Message : filtered, exception));
    }

    /// <summary>Clears every validation source during common expression retirement.</summary>
    internal void ClearValidationErrors()
    {
        Target.VerifyAccess();
        if (_validationError is null && NotifyErrorCount == 0 && (_attachedValidationErrors?.Count ?? 0) == 0)
        {
            return;
        }

        _validationError = null;
        _notifyValidationErrors?.Clear();
        _validationRevision++;
        ReconcileValidationErrors();
    }

    /// <summary>Retires the lifetime that every expression has, for derived expressions and roles that end it in their own order.</summary>
    internal void DisposeExpression()
    {
        CancelDelayedSourceUpdate();
        ClearValidationErrors();
        if (ReferenceEquals(RootBindingExpression, this))
        {
            SetBindingGroup(null, false);
        }

        _ = DetachExpression();
    }

    /// <summary>Retires managed subscriptions on the owning thread.</summary>
    /// <param name="disposing">Whether to retire the managed expression lifetime.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        DisposeExpression();
    }

    /// <inheritdoc/>
    bool IWeakEventListener.ReceiveWeakEvent(Type managerType, object sender, EventArgs e) =>
        managerType == typeof(BindingValueObserver) && sender is BindingValueObserver observer && !IsDetached && ReceiveSourceChange(observer);

    /// <summary>Finds the first error whose application payload equals the requested content.</summary>
    /// <param name="errors">The candidate errors.</param>
    /// <param name="content">The requested application payload.</param>
    /// <returns>The matching index or -1.</returns>
    private static int FindErrorContent(List<ValidationError> errors, object? content)
    {
        for (var index = errors.Count - 1; index >= 0; index--)
        {
            if (Equals(errors[index].ErrorContent, content))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Removes one exact validation-error instance without invoking application equality.</summary>
    /// <param name="errors">The mutable error set.</param>
    /// <param name="error">The exact error to remove.</param>
    private static void RemoveReference(List<ValidationError> errors, ValidationError error)
    {
        for (var index = 0; index < errors.Count; index++)
        {
            if (ReferenceEquals(errors[index], error))
            {
                errors.RemoveAt(index);
                return;
            }
        }
    }

    /// <summary>Checks validation-error identity without invoking application equality code.</summary>
    /// <param name="errors">The candidate errors.</param>
    /// <param name="error">The requested object.</param>
    /// <returns>Whether the exact error object is present.</returns>
    private static bool ContainsReference(List<ValidationError> errors, ValidationError error)
    {
        for (var index = 0; index < errors.Count; index++)
        {
            if (ReferenceEquals(errors[index], error))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Commits the latest dirty proposal once, on the target's dispatcher.</summary>
    /// <param name="sender">The elapsed timer.</param>
    /// <param name="args">The timer event arguments.</param>
    private void DelayedSourceUpdate(object? sender, EventArgs args)
    {
        CancelDelayedSourceUpdate();
        if (IsDetached || !IsDirtyCore)
        {
            return;
        }

        UpdateSource();
    }

    /// <summary>Synchronizes the desired validation set without allowing reentrant callbacks to publish stale errors.</summary>
    private void ReconcileValidationErrors()
    {
        var revision = _validationRevision;
        var desired = _validationError is null
            ? new List<ValidationError>(NotifyErrorCount)
            : new List<ValidationError>(NotifyErrorCount + 1) { _validationError };
        if (_notifyValidationErrors is not null)
        {
            desired.AddRange(_notifyValidationErrors);
        }

        if (!PublishesValidationErrors)
        {
            desired.Clear();
        }

        var notify = NotifiesValidationErrors;
        if (!AttachDesiredErrors(desired, notify, revision) || !RemoveObsoleteErrors(desired, notify, revision) || !IsDetached)
        {
            return;
        }

        _validationError = null;
        _notifyValidationErrors?.Clear();
    }

    /// <summary>Attaches each newly desired error while the caller retains publication authority.</summary>
    /// <param name="desired">The complete desired error set.</param>
    /// <param name="notify">Whether routed notifications should be raised.</param>
    /// <param name="revision">The caller's validation revision.</param>
    /// <returns>Whether no application callback changed the validation revision.</returns>
    private bool AttachDesiredErrors(List<ValidationError> desired, bool notify, ulong revision)
    {
        if (IsDetached)
        {
            return true;
        }

        foreach (var error in desired)
        {
            if (_attachedValidationErrors is not null && ContainsReference(_attachedValidationErrors, error))
            {
                continue;
            }

            (_attachedValidationErrors ??= []).Add(error);
            Validation.AddValidationError(error, Target, notify);
            if (_validationRevision != revision)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Detaches errors no longer present while the caller retains publication authority.</summary>
    /// <param name="desired">The complete desired error set.</param>
    /// <param name="notify">Whether routed notifications should be raised.</param>
    /// <param name="revision">The caller's validation revision.</param>
    /// <returns>Whether no application callback changed the validation revision.</returns>
    private bool RemoveObsoleteErrors(List<ValidationError> desired, bool notify, ulong revision)
    {
        for (var index = 0; _attachedValidationErrors is not null && index < _attachedValidationErrors.Count;)
        {
            var attached = _attachedValidationErrors[index];
            if (ContainsReference(desired, attached))
            {
                index++;
                continue;
            }

            _attachedValidationErrors.RemoveAt(index);
            Validation.RemoveValidationError(attached, Target, notify);
            if (_validationRevision != revision)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Creates a read-only snapshot of every current validation source.</summary>
    /// <returns>Null or a current combined snapshot.</returns>
    private ReadOnlyCollection<ValidationError>? CreateValidationErrors()
    {
        var count = NotifyErrorCount + (_validationError is null ? 0 : 1);
        if (count == 0)
        {
            return null;
        }

        if (_validationError is null)
        {
            return new(_notifyValidationErrors!);
        }

        var errors = new List<ValidationError>(count);
        if (_validationError is { } primary)
        {
            errors.Add(primary);
        }

        if (_notifyValidationErrors is not null)
        {
            errors.AddRange(_notifyValidationErrors);
        }

        return new(errors);
    }

    /// <summary>Creates an initial notification error set in provider order.</summary>
    /// <param name="rule">The notification validation rule.</param>
    /// <param name="errorContents">The provider's ordered error payloads.</param>
    /// <returns>The corresponding validation errors.</returns>
    private List<ValidationError> CreateNotifyValidationErrors(ValidationRule rule, IReadOnlyList<object?> errorContents)
    {
        var errors = new List<ValidationError>(errorContents.Count);
        foreach (var content in errorContents)
        {
            errors.Add(new(rule, this, content, null));
        }

        return errors;
    }

    /// <summary>Rejects explicit updates after retirement or from a foreign thread.</summary>
    private void VerifyAttached()
    {
        Target.VerifyAccess();
        if (!IsDetached)
        {
            return;
        }

        throw new InvalidOperationException("The binding expression has been detached from its target.");
    }

    /// <summary>Converts the declared null replacement using the target property converter.</summary>
    /// <param name="declaredValue">The replacement declaration.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "SST1429", Justification = "WPF treats all exceptions from ConvertFrom as an invalid replacement.")]
    private void InitializeTargetNullValueCore(object? declaredValue)
    {
        var property = TargetProperty;
        if (ReferenceEquals(declaredValue, DependencyProperty.UnsetValue) || property?.IsValidValue(declaredValue!) != false)
        {
            _effectiveTargetNullValue = declaredValue;
            return;
        }

        var converter = RPF.RuntimeTypeRegistry.GetConverter(property.PropertyType);
        if (!converter.CanConvertFrom(declaredValue!.GetType()))
        {
            return;
        }

        try
        {
            var converted = converter.ConvertFrom(null, Globalization.CultureInfo.InvariantCulture, declaredValue);
            if (property.IsValidValue(converted!))
            {
                _effectiveTargetNullValue = converted;
            }
        }
        catch (Exception)
        {
        }
    }
}
